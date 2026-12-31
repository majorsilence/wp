using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Automation;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Majorsilence.WP.Layout;
using Color = System.Drawing.Color;
using Font = Majorsilence.Forms.Drawing.Font;
using Timer = Majorsilence.Forms.Timer;

namespace Majorsilence.WP.Controls;

/// <summary>How the document is shown.</summary>
public enum ViewMode
{
    /// <summary>Pages with margins and page edges, as they will print.</summary>
    Page,
    /// <summary>Text only, filling the width, without page edges (WordPerfect's Draft view).</summary>
    Draft,
    /// <summary>Pages side by side in pairs, as they will print (WordPerfect's Two Pages view).</summary>
    TwoPages,
}

/// <summary>The colours a document is shown in. They are only for the screen: printing and PDF are always on white.</summary>
/// <param name="Page">The page.</param>
/// <param name="Ink">Text that has no colour of its own.</param>
/// <param name="Selection">Behind selected text.</param>
/// <param name="Desk">Around the pages.</param>
public sealed record ViewColors(Color Page, Color Ink, Color Selection, Color Desk)
{
    /// <summary>Gets the colour of the frame of a selected object.</summary>
    public Color Frame { get; init; } = Palette.Light.Accent;

    /// <summary>Black on white.</summary>
    public static ViewColors Paper { get; } = new(Palette.Light.Page, Palette.Light.Ink, Palette.Light.Selection, Palette.Light.Desk);

    /// <summary>White on blue.</summary>
    public static ViewColors BlueScreen { get; } = new(Palette.Blue.Page, Palette.Blue.Ink, Palette.Blue.Selection, Palette.Blue.Desk) { Frame = Palette.Blue.Accent };

    internal bool Dark => Brightness(Page) < 0.5;

    /// <summary>Gets a colour as shown on the page: on a dark page, the darker it is the nearer it goes to the ink.</summary>
    internal Color Show(Color c)
    {
        if (!Dark) return c;
        var b = Brightness(c);
        int Mix(int from, int to) => (int)Math.Round(from * b + to * (1 - b));
        return Color.FromArgb(Mix(c.R, Ink.R), Mix(c.G, Ink.G), Mix(c.B, Ink.B));
    }

    private static double Brightness(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255;
}

/// <summary>
/// Shows and edits a <see cref="WpDocument"/>: pages, the text on them, a caret and a selection. The caret is an index into
/// the document's element list, so it can sit between codes as well as between characters.
/// </summary>
public partial class DocumentView : Control, IAutomationStateProvider
#if FORMS_TEXT_INPUT
    , ITextInputControl
#endif
{
    private const double PointsToPixels = 96.0 / 72.0;
    private const int Gap = 14;

    private readonly FormsTextMeasurer measurer = new();
    private readonly VScrollBar vscroll = new() { Dock = DockStyle.Right, SmallChange = 24, Width = 17 };
    private readonly Timer blink = new() { Interval = 530 };
    private readonly Dictionary<(string, int, FontStyle), Font> fontCache = [];
    private WpDocument document = null!;
    private DocumentLayout layout = null!;
    private double zoom = 1.0;
    private int caret;
    private int anchor;
    private double? wantX;
    private bool caretOn = true;
    private bool dragging;
    private int scrollY;
    private ViewMode mode = ViewMode.Page;
    private string? lastFindText;
    private ViewColors colors = ViewColors.Paper;

    /// <summary>Gets or sets the colours on screen.</summary>
    public ViewColors Colors
    {
        get => colors;
        set
        {
            colors = value;
            BackColor = value.Desk;
            Invalidate();
        }
    }

    /// <summary>Gets or sets whether moving the caret selects, without holding Shift, until the text changes or a click.</summary>
    public bool Block { get; set; }

    /// <summary>Gets or sets whether the view handles Ctrl+C, Ctrl+B and the like itself. Turn it off when the window has its own table of keys.</summary>
    public bool EditingShortcuts { get; set; } = true;

    /// <summary>Raised when the caret or selection moved, or the text under it changed.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Raised when the zoom changed.</summary>
    public event EventHandler? ZoomChanged;

    /// <summary>Creates a view of an empty document.</summary>
    public DocumentView() : this(new WpDocument()) { }

    /// <summary>What a screen reader is given to read: the paragraph the caret is in.</summary>
    string? IAutomationStateProvider.AutomationValue
    {
        get
        {
            var start = document.ParagraphStart(CaretIndex);
            return document.GetText(start, document.ParagraphEnd(CaretIndex) - start);
        }
    }

    IReadOnlyDictionary<string, string> IAutomationStateProvider.AutomationState
        => new Dictionary<string, string> { ["selected"] = SelectedText };

    /// <summary>Creates a view of a document.</summary>
    public DocumentView(WpDocument doc)
    {
        Cursor = Cursors.IBeam;
        AccessibleName = "Document";
        AccessibleRole = AccessibleRole.Document;
        BackColor = colors.Desk;
        TabStop = true;
        Controls.Add(vscroll);
        vscroll.ValueChanged += (_, _) =>
        {
            scrollY = vscroll.Value;
            Invalidate();
        };
        blink.Tick += (_, _) =>
        {
            caretOn = !caretOn;
            Invalidate();
        };
        blink.Start();
        Document = doc;
    }

    /// <summary>Gets or sets the document shown. Setting it resets the caret and scroll.</summary>
    public WpDocument Document
    {
        get => document;
        set
        {
            if (document is not null) document.Changed -= OnDocumentChanged;
            if (layout is not null) layout.LayoutChanged -= OnLayoutChanged;
            document = value;
            layout = new DocumentLayout(document, measurer);
            document.Changed += OnDocumentChanged;
            layout.LayoutChanged += OnLayoutChanged;
            caret = anchor = 0;
            scrollY = 0;
            spellDirty = true;
            UpdateScrollRange();
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Gets the layout of the document.</summary>
    public DocumentLayout TextLayout => layout;

    /// <summary>Gets or sets the view mode.</summary>
    public ViewMode Mode
    {
        get => mode;
        set
        {
            mode = value;
            UpdateScrollRange();
            Invalidate();
        }
    }

    /// <summary>Gets or sets the zoom, 0.25 to 4 (1 is 100%).</summary>
    public double Zoom
    {
        get => zoom;
        set
        {
            value = Math.Clamp(value, 0.25, 4);
            if (Math.Abs(value - zoom) < 0.0001) return;
            var keep = layout.Locate(caret);
            var ratio = value / zoom;
            zoom = value;
            UpdateScrollRange();
            scrollY = Math.Clamp((int)(scrollY * ratio), 0, MaxScroll);
            SyncScrollBar();
            _ = keep;
            Invalidate();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Gets or sets the caret position (an element index). Setting it clears the selection.</summary>
    public int CaretIndex
    {
        get => caret;
        set => MoveCaret(value, false);
    }

    /// <summary>Gets the selection as (start, end) with start at or before end; equal when nothing is selected.</summary>
    public (int Start, int End) Selection => caret <= anchor ? (caret, anchor) : (anchor, caret);

    /// <summary>Gets whether text is selected.</summary>
    public bool HasSelection => caret != anchor;

    /// <summary>Gets or sets whether typing replaces the character after the caret (Typeover) instead of inserting.</summary>
    public bool Typeover { get; set; }

    /// <summary>Gets or sets whether a click past the end of a line lets you type there (tabs fill the gap). On by default.</summary>
    public bool ShadowCursor { get; set; } = true;

    private double? shadowX;
    private int shadowIndex;

    /// <summary>Gets or sets whether guidelines show the text area's edges and the gaps between columns.</summary>
    public bool ShowGuidelines { get => showGuidelines; set { showGuidelines = value; Invalidate(); } }

    private bool showGuidelines;

    /// <summary>Gets the formatting at the caret.</summary>
    public TextState StateAtCaret => document.StateAt(caret);

    private double PxPerPoint => zoom * PointsToPixels;

    // ---- geometry --------------------------------------------------------------------------------------------------

    private double PageWidthPx => document.Page.Width * 72 * PxPerPoint;

    private double PageHeightPx => document.Page.Height * 72 * PxPerPoint;

    private int ViewWidth => Math.Max(10, ClientSize.Width - (vscroll.Visible ? vscroll.Width : 0));

    private double PageLeft(int page)
    {
        if (Mode == ViewMode.Draft) return 12;
        if (Mode != ViewMode.TwoPages) return Math.Max(12, (ViewWidth - PageWidthPx) / 2);
        var start = Math.Max(12, (ViewWidth - (2 * PageWidthPx + Gap)) / 2);
        return start + (page % 2) * (PageWidthPx + Gap);
    }

    private double PageTop(int page)
        => Mode == ViewMode.TwoPages
            ? Gap + (page / 2) * (PageHeightPx + Gap) - scrollY
            : Gap + page * ((Mode == ViewMode.Draft ? DraftPageHeightPx(page) : PageHeightPx) + Gap) - scrollY;

    private double DraftPageHeightPx(int page)
    {
        var lines = layout.Pages[page].Lines;
        return lines.Count == 0 ? 20 : lines.Max(l => l.Top + l.Height) * PxPerPoint + 4;
    }

    private double TextLeft(int page) => PageLeft(page) + (Mode == ViewMode.Draft ? 0 : document.Page.Left * 72 * PxPerPoint);

    private double TextTop(int page) => PageTop(page) + (Mode == ViewMode.Draft ? 2 : document.Page.Top * 72 * PxPerPoint);

    private int ContentHeight()
    {
        var pages = layout.Pages;
        var total = Gap;
        if (Mode == ViewMode.TwoPages) return total + (pages.Count + 1) / 2 * ((int)PageHeightPx + Gap);
        for (var i = 0; i < pages.Count; i++) total += (int)(Mode == ViewMode.Draft ? DraftPageHeightPx(i) : PageHeightPx) + Gap;
        return total;
    }

    private int MaxScroll => Math.Max(0, ContentHeight() - ClientSize.Height);

    private void UpdateScrollRange()
    {
        if (layout is null) return;
        var h = ContentHeight();
        var view = Math.Max(1, ClientSize.Height);
        vscroll.Visible = h > view;
        vscroll.Minimum = 0;
        vscroll.Maximum = Math.Max(0, h);
        vscroll.LargeChange = Math.Max(1, view);
        scrollY = Math.Clamp(scrollY, 0, MaxScroll);
        SyncScrollBar();
    }

    private void SyncScrollBar()
    {
        var v = Math.Clamp(scrollY, vscroll.Minimum, Math.Max(vscroll.Minimum, vscroll.Maximum - vscroll.LargeChange + 1));
        if (vscroll.Value != v) vscroll.Value = v;
    }

    /// <summary>Gets where the page holding the caret starts, and how many pixels an inch is: what the ruler draws from.</summary>
    public (double PageLeft, double PixelsPerInch, double TextLeftInches, double TextRightInches) RulerMetrics()
    {
        var page = layout.Locate(caret).Page;
        var ppi = 72 * PxPerPoint;
        return (PageLeft(page), ppi, document.Page.Left, document.Page.Width - document.Page.Right);
    }

    /// <summary>Lays the document out again after the page setup (margins, paper size) changed.</summary>
    public void ApplyPageSetup()
    {
        EditVersion++;
        document.Page.Edited = true;
        document.Modified = true;
        layout.Rebuild();
        UpdateScrollRange();
        Invalidate();
    }

    private readonly Majorsilence.Forms.SpellCheck.SpellChecker spellChecker = new();
    private readonly HashSet<string> ignoredWords = [];
    private List<MisspelledWord> misspelled = [];
    private bool spellDirty = true;
    private bool spellAsYouGo = true;

    /// <summary>Gets or sets whether misspelled words get a red wavy underline as you type.</summary>
    public bool SpellCheckAsYouGo
    {
        get => spellAsYouGo;
        set { spellAsYouGo = value; spellDirty = true; Invalidate(); }
    }

    /// <summary>Gets the misspelled words in the document (empty while spell checking is off).</summary>
    public IReadOnlyList<MisspelledWord> MisspelledWords
    {
        get
        {
            if (spellDirty)
            {
                misspelled = spellAsYouGo ? SpellingScan.Find(document, spellChecker, ignoredWords) : [];
                spellDirty = false;
            }

            return misspelled;
        }
    }

    /// <summary>Looks for misspelled words, also while they are not marked as you type.</summary>
    public IReadOnlyList<MisspelledWord> CheckSpelling() => spellAsYouGo ? MisspelledWords : SpellingScan.Find(document, spellChecker, ignoredWords);

    /// <summary>Gets suggestions for a misspelled word.</summary>
    public IReadOnlyList<string> Suggestions(string word) => spellChecker.GetSuggestions(word);

    /// <summary>Adds a word to the dictionary for this session.</summary>
    public void AddToDictionary(string word)
    {
        spellChecker.AddToDictionary(word);
        spellDirty = true;
        Invalidate();
    }

    /// <summary>Stops flagging a word in this document until the program closes.</summary>
    public void IgnoreWord(string word)
    {
        ignoredWords.Add(word);
        spellDirty = true;
        Invalidate();
    }

    /// <summary>Replaces the letters of a misspelled word with new text (the word's attribute codes inside it are replaced too).</summary>
    public void ReplaceWord(MisspelledWord word, string replacement)
    {
        document.Replace(word.Start, word.End - word.Start, WpDocument.ToElements(replacement).ToArray(), "Spelling");
        CaretIndex = word.Start + replacement.Length;
    }

    /// <summary>Marks the selection for redaction, or with nothing selected the word at the caret; a selection already marked is unmarked.</summary>
    /// <returns>Whether there was something to mark.</returns>
    public bool MarkForRedaction()
    {
        var (s, e) = Selection;
        if (e == s)
        {
            if (WordFinder.At(document, caret) is not { } word) return false;
            (s, e) = (word.Start, word.End);
        }

        var r = Formatting.ToggleAttribute(document, s, e, Attr.Redact);
        Select(r.Start, r.End);
        return true;
    }

    /// <summary>Gets the selected word or phrase, or with nothing selected the word at the caret; null when there is none.</summary>
    public WordSpan? CurrentWord()
    {
        var (s, e) = Selection;
        return e > s ? WordFinder.In(document, s, e) : WordFinder.At(document, caret);
    }

    /// <summary>
    /// Replaces the letters of a word and keeps every code inside it. The new text takes the formatting of the word's first letter.
    /// The new word is left selected.
    /// </summary>
    public WordSpan ReplaceKeepingCodes(WordSpan word, string replacement, string label)
    {
        // The span starts at a letter, so its codes all follow the first letter.
        var letters = WpDocument.ToElements(replacement).ToArray();
        var codes = document.Slice(word.Start, word.End - word.Start).Where(x => !x.IsChar);
        document.Replace(word.Start, word.End - word.Start, [.. letters, .. codes], label);
        var result = new WordSpan(word.Start, word.Start + letters.Length, replacement);
        Select(result.Start, result.End);
        return result;
    }

    /// <summary>
    /// Changes a stretch of text into another by replacing only the characters that differ, so the rest keeps its formatting
    /// and every code stays. The new text is left selected.
    /// </summary>
    public void ReplaceDifference(int start, int end, string replacement, string label)
    {
        var old = Enumerable.Range(start, end - start).Where(i => document[i].IsChar).ToList();
        var now = WpDocument.ToElements(replacement).ToList();
        var same = 0;
        while (same < old.Count && same < now.Count && document[old[same]] == now[same]) same++;
        var tail = 0;
        while (tail < old.Count - same && tail < now.Count - same && document[old[^(tail + 1)]] == now[^(tail + 1)]) tail++;
        // Text that is only added goes straight after the character before it, and so takes that one's formatting.
        var gone = old.GetRange(same, old.Count - same - tail);
        var from = gone.Count > 0 ? gone[0] : same > 0 ? old[same - 1] + 1 : start;
        var to = gone.Count > 0 ? gone[^1] + 1 : from;
        var added = now.GetRange(same, now.Count - same - tail);
        var before = document.Count;
        var codes = document.Slice(from, to - from).Where(x => !x.IsChar);
        document.Replace(from, to - from, [.. added, .. codes], label);
        Select(start, end + document.Count - before);
    }

    /// <summary>Puts a mark in front of the selected text, which stays selected.</summary>
    public void InsertMark(MarkData mark)
    {
        var (s, e) = Selection;
        document.Insert(s, new Element(CodeKind.Mark, 0, mark));
        Select(s + 1, e + 1);
    }

    /// <summary>
    /// Writes or updates a table of contents or authorities (see <see cref="GeneratedTables"/>). Returns the number of entries, or
    /// null when a new one would land inside a table's cell.
    /// </summary>
    public int? GenerateTable(int table)
    {
        if (Marks.Table(document, table) is null && layout.CellAt(caret) is not null) return null;
        var count = GeneratedTables.Generate(document, layout, table, caret);
        if (count > 0 && Marks.Table(document, table) is var (start, _)) MoveCaret(start, false);
        return count;
    }

    /// <summary>Redraws the pages after a header or footer changed.</summary>
    public void ApplyHeaderFooter()
    {
        EditVersion++;
        document.Modified = true;
        Invalidate();
    }

    /// <summary>Gets the position of the caret in this control's coordinates, and the line height in pixels.</summary>
    public (double X, double Y, double Height) CaretPoint()
    {
        var c = layout.Locate(caret);
        return (TextLeft(c.Page) + c.X * PxPerPoint, TextTop(c.Page) + c.Top * PxPerPoint, c.Height * PxPerPoint);
    }

    /// <summary>Scrolls so the caret is visible.</summary>
    public void ScrollToCaret()
    {
        if (ClientSize.Height < 60) return;   // not laid out yet: do not scroll to fit a window that has no room
        var (_, y, h) = CaretPoint();
        var view = ClientSize.Height;
        var absolute = y + scrollY;
        if (y < 0) scrollY = Math.Clamp((int)absolute - 20, 0, MaxScroll);
        else if (y + h > view) scrollY = Math.Clamp((int)(absolute + h - view + 20), 0, MaxScroll);
        else return;
        SyncScrollBar();
        Invalidate();
    }

    // ---- painting --------------------------------------------------------------------------------------------------

    private Font GetFont(string name, double sizePx, FontStyle style)
    {
        var key = (name, (int)Math.Round(sizePx * 4), style);
        if (!fontCache.TryGetValue(key, out var f))
        {
            if (fontCache.Count > 200)
            {
                foreach (var v in fontCache.Values) v.Dispose();
                fontCache.Clear();
            }

            var (family, bold, italic) = FontSubstitutes.Resolve(name, (style & FontStyle.Bold) != 0, (style & FontStyle.Italic) != 0);
            var resolved = style | (bold ? FontStyle.Bold : FontStyle.Regular) | (italic ? FontStyle.Italic : FontStyle.Regular);
            fontCache[key] = f = new Font(family, (float)sizePx, resolved, GraphicsUnit.Pixel);
        }

        return f;
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(BackColor);
        var pages = layout.Pages;
        var viewH = ClientSize.Height;
        var sel = Selection;
        selectedObject = sel.End == sel.Start + 1 ? document[sel.Start].Data as IFloating : null;
        using var white = new SolidBrush(colors.Page);
        using var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
        using var selBrush = new SolidBrush(colors.Selection);
        using var edge = new Pen(Color.FromArgb(0x55, 0x55, 0x55));
        using var marginPen = new Pen(colors.Dark ? Color.FromArgb(0x5D, 0x6A, 0x6F) : Color.FromArgb(0xD8, 0xD8, 0xD8));

        for (var pi = 0; pi < pages.Count; pi++)
        {
            var top = PageTop(pi);
            var height = Mode == ViewMode.Draft ? DraftPageHeightPx(pi) : PageHeightPx;
            if (top > viewH) break;
            if (top + height < 0) continue;
            var left = PageLeft(pi);
            var width = Mode == ViewMode.Draft ? Math.Max(0, ViewWidth - 24) : PageWidthPx;
            if (Mode != ViewMode.Draft) g.FillRectangle(shadow, (float)left + 4, (float)top + 4, (float)width, (float)height);
            g.FillRectangle(white, (float)left, (float)top, (float)width, (float)height);
            if (Mode != ViewMode.Draft)
            {
                g.DrawRectangle(edge, (float)left, (float)top, (float)width, (float)height);
                if (ShowGuidelines)
                {
                    // Guidelines: the text area's edges and the gaps between columns, in blue.
                    using var guide = new Pen(Color.FromArgb(0x30, 0x80, 0xE0), 1);
                    var gl = (float)(left + document.Page.Left * 72 * PxPerPoint);
                    var gt = (float)(top + document.Page.Top * 72 * PxPerPoint);
                    var gw = (float)(document.Page.TextWidth * 72 * PxPerPoint);
                    var gh = (float)(document.Page.TextHeight * 72 * PxPerPoint);
                    g.DrawRectangle(guide, gl, gt, gw, gh);
                    for (var c = 1; !layout.ColumnsChange && c < Math.Clamp(document.Page.Columns, 1, 6); c++)
                    {
                        var x = (float)(gl + (c * layout.ColumnWidth + (c - 0.5) * Math.Clamp(document.Page.ColumnGap, 0, 2) * 72) * PxPerPoint);
                        g.DrawLine(guide, x, gt, x, gt + gh);
                    }
                }

                // Faint corner marks show the text area.
                DrawCornerMarks(g, marginPen, left + document.Page.Left * 72 * PxPerPoint, top + document.Page.Top * 72 * PxPerPoint,
                    left + width - document.Page.Right * 72 * PxPerPoint, top + height - document.Page.Bottom * 72 * PxPerPoint);
            }

            if (Mode != ViewMode.Draft) PageExtras.DrawPleading(g, layout, left, top, PxPerPoint, colors.Ink);
            if (Mode != ViewMode.Draft) { PaintHeaderFooters(g, left, top, pi + 1); PaintFootnotes(g, pages[pi], left, top); PaintEndnotes(g, pages[pi], left, top); }
            var tl = TextLeft(pi);
            var tt = TextTop(pi);
            PaintTableRows(g, pages[pi], tl, tt, PxPerPoint);
            foreach (var line in pages[pi].RepeatedLines) PaintLine(g, line, tl, tt + line.Top * PxPerPoint);
            foreach (var line in pages[pi].Lines)
            {
                var ly = tt + line.Top * PxPerPoint;
                if (ly + line.Floats.Select(f => f.Drop).Append(0).Min() * PxPerPoint > viewH) continue;
                if (ly + line.Floats.Select(f => f.Drop + f.Height).Append(line.Height).Max() * PxPerPoint < 0) continue;
                if (sel.End > sel.Start && sel.End > line.Start && sel.Start < line.End) PaintSelection(g, selBrush, line, sel, tl, ly);
                PaintLine(g, line, tl, ly);
            }
        }

        if (caretOn && Focused) PaintCaret(g);
    }

    private void PaintEndnotes(Graphics g, PageLayout page, double pageLeft, double pageTop)
    {
        if (page.EndnoteLines.Count == 0) return;
        var font = GetFont("Times New Roman", DocumentLayout.NoteFont.Size * PxPerPoint, FontStyle.Regular);
        using var brush = new SolidBrush(colors.Ink);
        var x = pageLeft + document.Page.Left * 72 * PxPerPoint;
        foreach (var l in page.EndnoteLines)
        {
            if (l.Block is { } block) PaintNoteBlock(g, block, x, pageTop + (document.Page.Top * 72 + l.Top) * PxPerPoint);
            else g.DrawRun(l.Text, font, brush, (float)x, (float)(pageTop + (document.Page.Top * 72 + l.Top + 9) * PxPerPoint));
        }
    }

    private void PaintFootnotes(Graphics g, PageLayout page, double pageLeft, double pageTop)
    {
        if (page.FootnoteLines.Count == 0) return;
        var font = GetFont("Times New Roman", DocumentLayout.NoteFont.Size * PxPerPoint, FontStyle.Regular);
        using var brush = new SolidBrush(colors.Ink);
        using var pen = new Pen(colors.Ink, 1);
        var (rule, baselines) = FootnotePlacement.Place(page, document.Page);
        var x = pageLeft + document.Page.Left * 72 * PxPerPoint;
        g.DrawLine(pen, (float)x, (float)(pageTop + rule * PxPerPoint), (float)(x + 144 * PxPerPoint), (float)(pageTop + rule * PxPerPoint));
        for (var i = 0; i < baselines.Count; i++)
        {
            if (page.FootnoteBlocks.TryGetValue(i, out var block)) PaintNoteBlock(g, block, x, pageTop + (baselines[i] + 3 - block.ContentHeight) * PxPerPoint);
            else g.DrawRun(page.FootnoteLines[i], font, brush, (float)x, (float)(pageTop + baselines[i] * PxPerPoint));
        }
    }

    private void PaintNoteBlock(Graphics g, PageLayout block, double x, double y)
    {
        PaintTableRows(g, block, x, y, PxPerPoint);
        foreach (var line in block.Lines) PaintLine(g, line, x, y + line.Top * PxPerPoint, inBody: false);
    }

    /// <summary>Returns the length of a list marker ("• " or "12. ", then an [-&gt;Indent]) at the start of a paragraph, or 0 when there is none.</summary>
    private int MarkerLength(int paragraphStart)
    {
        var i = paragraphStart;
        if (i < document.Count && document[i].IsChar && document[i].Value == '\u2022') i++;
        else
        {
            var digits = 0;
            while (i < document.Count && document[i].IsChar && document[i].Value is >= '0' and <= '9') { i++; digits++; }
            if (digits == 0 || i >= document.Count || !document[i].IsChar || document[i].Value != '.') return 0;
            i++;
        }

        return i < document.Count && document[i].Kind == CodeKind.Indent ? i + 1 - paragraphStart : 0;
    }

    /// <summary>
    /// Turns the paragraphs of the selection into a bulleted or numbered list: a marker and an [-&gt;Indent] at the start of each, so wrapped
    /// lines hang. Applied to a list of the same kind it takes the markers off again; a bulleted list becomes numbered and back.
    /// </summary>
    public void ToggleList(bool numbered)
    {
        var (s, e) = Selection;
        var starts = new List<int>();
        for (var ps = document.ParagraphStart(s); ps <= Math.Max(s, e > s ? e - 1 : s); ps = document.ParagraphEnd(ps) + 1)
        {
            starts.Add(ps);
            if (document.ParagraphEnd(ps) >= document.Count) break;
        }

        bool Is(int ps, bool wantNumbered)
        {
            var len = MarkerLength(ps);
            return len > 0 && (document[ps].Value == '\u2022') != wantNumbered;
        }

        var remove = starts.All(ps => Is(ps, numbered));
        var above = starts[0] > 0 && document[starts[0] - 1].Kind == CodeKind.HardReturn ? ListNumber(document.ParagraphStart(starts[0] - 1)) : null;
        var first = (above ?? 0) + 1;
        document.BeginGroup(numbered ? "Numbering" : "Bullets");
        try
        {
            for (var k = starts.Count - 1; k >= 0; k--)
            {
                var ps = starts[k];
                var old = MarkerLength(ps);
                if (old > 0) document.Delete(ps, old);
                if (!remove)
                {
                    var marker = WpDocument.ToElements(numbered ? (first + k).ToString(System.Globalization.CultureInfo.InvariantCulture) + "." : "\u2022").Append(new Element(CodeKind.Indent)).ToArray();
                    document.Insert(ps, marker);
                }
            }
        }
        finally { document.EndGroup(); }
        if (e > s)
        {
            var last = starts[0];
            for (var k = 1; k < starts.Count; k++) last = document.ParagraphEnd(last) + 1;
            Select(starts[0], Math.Min(document.Count, document.ParagraphEnd(last)));
        }
        else MoveCaret(Math.Clamp(document.ParagraphStart(caret) + MarkerLength(document.ParagraphStart(caret)), 0, document.Count), false);
    }

    // True when the caret is at the start of the text of an outline-numbered paragraph (just after its number).
    private bool AtOutlineStart()
    {
        var ps = document.ParagraphStart(caret);
        return ps < document.Count && document[ps].Kind == CodeKind.ParaNumber && caret <= ps + 1 && !HasSelection;
    }

    /// <summary>The Enter key: ends the paragraph; in an outline it starts the next numbered paragraph, and on an empty numbered paragraph it ends the outline.</summary>
    private void EnterKey()
    {
        var (s, e) = Selection;
        var ps = document.ParagraphStart(s);
        if (e == s && ps < document.Count && document[ps].Kind == CodeKind.ParaNumber)
        {
            var level = document[ps].Value;
            if (s == ps + 1 && document.ParagraphEnd(ps) == s)
            {
                document.Delete(ps, 1);
                MoveCaret(ps, false);
                return;
            }

            document.BeginGroup("Enter");
            try
            {
                document.Insert(s, [Element.HRt, new Element(CodeKind.ParaNumber, level)]);
                MoveCaret(s + 2, false);
            }
            finally { document.EndGroup(); }
            return;
        }

        if (!EnterInList()) TypeElements([Element.HRt]);
    }

    private List<int> SelectedParagraphStarts()
    {
        var (s, e) = Selection;
        var starts = new List<int>();
        for (var ps = document.ParagraphStart(s); ps <= Math.Max(s, e > s ? e - 1 : s); ps = document.ParagraphEnd(ps) + 1)
        {
            starts.Add(ps);
            if (document.ParagraphEnd(ps) >= document.Count) break;
        }

        return starts;
    }

    /// <summary>Numbers the paragraphs of the selection as an outline (I. A. 1. a. (1) by level), or takes the numbers off if they all have one.</summary>
    public void ToggleOutline()
    {
        var (s, e) = Selection;
        var starts = SelectedParagraphStarts();
        var remove = starts.All(ps => ps < document.Count && document[ps].Kind == CodeKind.ParaNumber);
        document.BeginGroup("Outline");
        try
        {
            for (var k = starts.Count - 1; k >= 0; k--)
            {
                if (remove) document.Delete(starts[k], 1);
                else if (starts[k] >= document.Count || document[starts[k]].Kind != CodeKind.ParaNumber) document.Insert(starts[k], new Element(CodeKind.ParaNumber, 1));
            }
        }
        finally { document.EndGroup(); }
        if (e > s)
        {
            var last = starts[0];
            for (var k = 1; k < starts.Count; k++) last = document.ParagraphEnd(last) + 1;
            Select(starts[0], Math.Min(document.Count, document.ParagraphEnd(last)));
        }
        else MoveCaret(Math.Clamp(caret, 0, document.Count), false);
    }

    /// <summary>Moves the numbered paragraphs of the selection (or the caret's paragraph) down (+1) or up (-1) a level.</summary>
    public bool ChangeOutlineLevel(int delta)
    {
        var changed = false;
        var keep = caret;
        document.BeginGroup("Outline level");
        try
        {
            foreach (var ps in SelectedParagraphStarts())
            {
                if (ps >= document.Count || document[ps].Kind != CodeKind.ParaNumber) continue;
                var level = Math.Clamp(document[ps].Value + Math.Sign(delta), 1, Outline.MaxLevel);
                if (level == document[ps].Value) continue;
                document.Replace(ps, 1, [new Element(CodeKind.ParaNumber, level)], "Outline level", false);
                changed = true;
            }
        }
        finally { document.EndGroup(); }
        MoveCaret(Math.Clamp(keep, 0, document.Count), false);
        return changed;
    }

    // Deletes the elements in [s, e) except the codes that make up a table's structure, so cells cannot be merged by accident.
    private void DeleteSpan(int s, int e)
    {
        for (var i = s; i < e; i++)
            if (document[i].Kind == CodeKind.HardReturn) { KeepingNumbers("Delete", s, e, () => DeleteElements(s, e)); return; }
        DeleteElements(s, e);
    }

    private void DeleteElements(int s, int e)
    {
        document.BeginGroup("Delete");
        try
        {
            var runEnd = e;
            for (var i = e - 1; i >= s - 1; i--)
            {
                var structural = i >= s && document[i].Kind is CodeKind.Cell or CodeKind.TableStart;
                if (i < s || structural)
                {
                    if (runEnd > i + 1) document.Delete(i + 1, runEnd - (i + 1));
                    runEnd = i;
                }
            }
        }
        finally { document.EndGroup(); }
    }

    /// <summary>Inserts a table of the given size at the caret (on a paragraph of its own). The caret goes in the first cell.</summary>
    public void InsertTable(int rows, int columns) => Perform(() => InsertTableCore(rows, columns), "InsertTable", (double)rows, (double)columns);

    private void InsertTableCore(int rows, int columns)
    {
        rows = Math.Clamp(rows, 1, 200);
        columns = Math.Clamp(columns, 1, 12);
        if (layout.CellAt(caret) is not null) return;   // tables do not nest
        var (s, e) = Selection;
        document.BeginGroup("Table");
        try
        {
            if (e > s) DeleteSpan(s, e);
            var at = s;
            var items = new List<Element>();
            var paragraphStart = document.ParagraphStart(at);
            if (at != paragraphStart) items.Add(Element.HRt);
            items.Add(new Element(CodeKind.TableStart, columns, rows));
            for (var i = 0; i < rows * columns; i++) items.Add(new Element(CodeKind.Cell));
            document.Insert(at, items);
            MoveCaret(at + (at != paragraphStart ? 2 : 1), false);
        }
        finally { document.EndGroup(); }
    }

    /// <summary>Adds a row under the row the caret is in.</summary>
    public bool InsertTableRow()
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var def = document[c.Start].TableDef;
        // Below the row, or below the whole of a joined cell at the caret.
        var row = c.Row;
        var lead = def.LeadOf(c.Cell, c.Cols);
        row = Math.Max(row, (lead / c.Cols) + def.RowSpanOf(lead) - 1);
        var end = layout.CellEnd(c.Start, row * c.Cols + c.Cols - 1);
        if (end < 0) return false;
        document.BeginGroup("Insert row");
        try
        {
            document.Insert(end, Enumerable.Range(0, c.Cols).Select(_ => new Element(CodeKind.Cell)).ToArray());
            document.Replace(c.Start, 1, [document[c.Start].WithTable(t => WithRow(t, c.Cols, row + 1))], "Table", false);
        }
        finally { document.EndGroup(); }
        return true;
    }

    /// <summary>Moves the caret to the start of the next (or previous) cell. Past the last cell of a table it adds a row, as WordPerfect does.</summary>
    public void MoveToCell(int direction)
    {
        if (layout.CellAt(caret) is not { } c) return;
        var target = c.Cell + Math.Sign(direction);
        var table = document[c.Start].TableDef;
        while (target > 0 && target < c.Cols * c.Rows && table.IsCovered(target)) target += Math.Sign(direction);
        if (target >= c.Cols * c.Rows)
        {
            if (!InsertTableRow()) return;
            c = layout.CellAt(caret) ?? c;
        }

        var start = layout.CellStart(c.Start, Math.Max(0, target));
        if (start >= 0)
        {
            var skip = start < document.Count && document[start].Kind == CodeKind.TableStart ? 1 : 0;
            MoveCaret(start + skip, false);
        }
    }

    /// <summary>Gets the column widths in inches (equal shares of the text width when the table has none of its own) and borders of the table the caret is in; null outside tables.</summary>
    public (double[] Widths, TableBorders Borders)? TableFormat()
    {
        if (layout.CellAt(caret) is not { } c) return null;
        var start = document[c.Start];
        return (start.TableWidths ?? Enumerable.Repeat(document.Page.TextWidth / c.Cols, c.Cols).ToArray(), start.TableBorderStyle);
    }

    /// <summary>Sets the column widths (inches; null for equal) and borders of the table the caret is in.</summary>
    public bool SetTableFormat(double[]? widths, TableBorders borders)
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var start = document[c.Start];
        if (widths is not null && (widths.Length != c.Cols || widths.Any(w => w < 0.2 || w > 20))) return false;
        document.Replace(c.Start, 1, [start.WithTable(t => t with { Widths = widths, Borders = borders })], "Table format", false);
        return true;
    }

    /// <summary>Removes the row the caret is in; the only row takes the table with it.</summary>
    public bool DeleteTableRow() => EditTable("Delete row", (c, cells) => c.Rows < 2 ? [] : TableEdit.DeleteRow(cells, c.Row), c => (c.Row, c.Column));

    /// <summary>Removes the column the caret is in; the only column takes the table with it.</summary>
    public bool DeleteTableColumn() => EditTable("Delete column", (c, cells) => c.Cols < 2 ? [] : TableEdit.DeleteColumn(cells, c.Column), c => (c.Row, c.Column));

    /// <summary>Adds an empty column to the right of the cell the caret is in.</summary>
    public bool InsertTableColumn()
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var def = document[c.Start].TableDef;
        var lead = def.LeadOf(c.Cell, c.Cols);
        var right = (lead % c.Cols) + Math.Max(1, def.SpanOf(lead));
        return EditTable("Insert column", (_, cells) => TableEdit.InsertColumn(cells, right, document.Page.TextWidth), _ => (c.Row, right));
    }

    /// <summary>Joins the cell at the caret with the one under it. False when there is none as wide.</summary>
    public bool JoinCellDown() => EditTable("Join cells", (c, cells) => TableEdit.JoinDown(cells, c.Row, c.Column), c => (c.Row, c.Column));

    // Puts a changed table in the place of the one at the caret (an empty one removes it) and the caret in one of its cells.
    private bool EditTable(string name, Func<TableCell, IReadOnlyList<Element>, List<Element>?> change, Func<TableCell, (int Row, int Column)> then)
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var end = layout.CellEnd(c.Start, c.Cols * c.Rows - 1);
        if (end < 0) return false;
        if (change(c, document.Slice(c.Start, end - c.Start).ToList()) is not { } table) return false;
        if (table.Count == 0) return DeleteTable();
        var (row, column) = then(c);
        document.Replace(c.Start, end - c.Start, [.. table], name, false);
        var cols = table[0].Value;
        var rows = table[0].TableRows;
        var def = table[0].TableDef;
        var cell = def.LeadOf((Math.Min(row, rows - 1) * cols) + Math.Min(column, cols - 1), cols);
        var at = layout.CellStart(c.Start, cell);
        if (at >= 0) MoveCaret(at + (cell == 0 ? 1 : 0), false);
        return true;
    }

    // A new plain row at a row number; a cell joined across that place grows by one row instead.
    private static TableData WithRow(TableData t, int cols, int at)
    {
        var cells = cols * t.Rows;
        int[]? Insert(int[]? values, int fill) => values is null || values.Length != cells ? null : [.. values[..(at * cols)], .. Enumerable.Repeat(fill, cols), .. values[(at * cols)..]];
        var spans = Insert(t.Spans, 1);
        var rowSpans = Insert(t.RowSpans, 1);
        if (rowSpans is not null && spans is not null && at < t.Rows)
            for (var col = 0; col < cols; col++)
            {
                var cell = (at * cols) + col;
                if (t.RowSpanOf(cell) != 0) continue;
                var lead = t.LeadOf(cell, cols);
                if (col == lead % cols) rowSpans[lead]++;
                spans[cell] = t.SpanOf(cell);
                rowSpans[cell] = 0;
            }

        return t with { Rows = t.Rows + 1, Spans = spans, Fill = Insert(t.Fill, -1), RowSpans = rowSpans };
    }

    private void ChangeTable(TableCell c, string name, Func<TableData, TableData> change)
        => document.Replace(c.Start, 1, [document[c.Start].WithTable(change)], name, false);

    /// <summary>Gets the number of header rows (repeated at the top of each page) of the table at the caret, or -1 outside tables.</summary>
    public int TableHeaderRows => layout.CellAt(caret) is { } c ? document[c.Start].TableDef.HeaderRows : -1;

    /// <summary>Makes the first rows of the table at the caret its header rows; they repeat on each page the table carries on to.</summary>
    public bool SetHeaderRows(int rows)
    {
        if (layout.CellAt(caret) is not { } c) return false;
        ChangeTable(c, "Header rows", t => t with { HeaderRows = Math.Clamp(rows, 0, Math.Max(0, c.Rows - 1)) });
        return true;
    }

    /// <summary>Fills the cell, row, column or whole table at the caret with a colour (0xRRGGBB), or clears the fill with -1.</summary>
    public bool SetTableFill(TableScope scope, int color)
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var row = c.Cell / c.Cols;
        var col = c.Cell % c.Cols;
        ChangeTable(c, "Cell fill", t =>
        {
            var fill = t.Fill is { } f && f.Length == c.Cols * c.Rows ? [.. f] : Enumerable.Repeat(-1, c.Cols * c.Rows).ToArray();
            for (var k = 0; k < fill.Length; k++)
            {
                var inScope = scope switch { TableScope.Cell => k == c.Cell, TableScope.Row => k / c.Cols == row, TableScope.Column => k % c.Cols == col, _ => true };
                if (inScope) fill[k] = color;
            }

            return t with { Fill = fill.All(x => x < 0) ? null : fill };
        });
        return true;
    }

    /// <summary>Joins the cell at the caret with the cell to its right; the covered cell's text moves into it. False in the last column.</summary>
    public bool JoinCellRight()
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var def = document[c.Start].TableDef;
        var col = c.Cell % c.Cols;
        var lead = c.Cell;
        while (lead > c.Cell - col && def.SpanOf(lead) == 0) lead--;
        var next = lead + Math.Max(1, def.SpanOf(lead));
        if (next / c.Cols != lead / c.Cols || next >= c.Cols * c.Rows) return false;
        // Cells joined down the rows stay as they are.
        if (def.RowSpanOf(lead) != 1 || def.RowSpanOf(next) != 1) return false;
        var leadEnd = layout.CellEnd(c.Start, lead);
        var nextStart = layout.CellStart(c.Start, next);
        var nextEnd = layout.CellEnd(c.Start, next);
        if (leadEnd < 0 || nextStart < 0 || nextEnd < 0) return false;
        document.BeginGroup("Join cells");
        try
        {
            var moved = Enumerable.Range(nextStart, Math.Max(0, nextEnd - 1 - nextStart)).Select(i => document[i]).ToArray();
            if (moved.Length > 0) document.Delete(nextStart, moved.Length);
            if (moved.Length > 0 && !(moved.Length == 1 && moved[0].Kind == CodeKind.HardReturn)) document.Insert(leadEnd - 1, moved);
            var covered = Math.Max(1, def.SpanOf(next));
            ChangeTable(c, "Join cells", t =>
            {
                var spans = t.Spans is { } s && s.Length == c.Cols * c.Rows ? [.. s] : Enumerable.Repeat(1, c.Cols * c.Rows).ToArray();
                spans[lead] += covered;
                for (var k = 0; k < covered; k++) spans[next + k] = 0;
                return t with { Spans = spans };
            });
        }
        finally { document.EndGroup(); }
        return true;
    }

    /// <summary>Splits a joined cell at the caret back into plain cells (the text stays in the first).</summary>
    public bool SplitCell()
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var def = document[c.Start].TableDef;
        var lead = def.LeadOf(c.Cell, c.Cols);
        var span = Math.Max(1, def.SpanOf(lead));
        var rows = Math.Max(1, def.RowSpanOf(lead));
        if (span < 2 && rows < 2) return false;
        ChangeTable(c, "Split cell", t =>
        {
            var spans = t.Spans is { } s && s.Length == c.Cols * c.Rows ? [.. s] : Enumerable.Repeat(1, c.Cols * c.Rows).ToArray();
            var rowSpans = t.RowSpans is { } r && r.Length == c.Cols * c.Rows ? [.. r] : Enumerable.Repeat(1, c.Cols * c.Rows).ToArray();
            for (var down = 0; down < rows && (lead / c.Cols) + down < c.Rows; down++)
                for (var k = 0; k < span; k++) spans[lead + (down * c.Cols) + k] = rowSpans[lead + (down * c.Cols) + k] = 1;
            return t with { Spans = spans.All(x => x == 1) ? null : spans, RowSpans = rowSpans.All(x => x == 1) ? null : rowSpans };
        });
        return true;
    }

    private string CellText(TableCell c, int cell)
    {
        var start = layout.CellStart(c.Start, cell);
        var end = layout.CellEnd(c.Start, cell);
        if (start < 0 || end < 0) return "";
        var sb = new System.Text.StringBuilder();
        for (var i = start; i < end - 1; i++) if (document[i].Kind == CodeKind.Char) sb.Append(char.ConvertFromUtf32(document[i].Value));
        return sb.ToString();
    }

    private static bool TryNumber(string text, out double value)
        => double.TryParse(text.Replace(",", "", StringComparison.Ordinal).Replace("$", "", StringComparison.Ordinal).Replace("%", "", StringComparison.Ordinal).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);

    /// <summary>
    /// Works out a formula for the cell at the caret and types the result in as its text (it is not kept up to date).
    /// A formula is SUM, AVG, MIN, MAX or COUNT of ABOVE, LEFT or a range such as A1:B3 (columns A, B, ... and rows from 1).
    /// </summary>
    public bool CalculateCell(string formula, out string result)
    {
        result = "";
        if (layout.CellAt(caret) is not { } c) return false;
        var f = formula.Trim().TrimStart('=').ToUpperInvariant().Replace(" ", "", StringComparison.Ordinal);
        var open = f.IndexOf('(', StringComparison.Ordinal);
        if (open < 1 || !f.EndsWith(')')) return false;
        var func = f[..open];
        var arg = f[(open + 1)..^1];
        var row = c.Cell / c.Cols;
        var col = c.Cell % c.Cols;
        var cells = new List<int>();
        if (arg == "ABOVE") for (var r = row - 1; r >= 0; r--) cells.Add(r * c.Cols + col);
        else if (arg == "LEFT") for (var k = col - 1; k >= 0; k--) cells.Add(row * c.Cols + k);
        else
        {
            var ends = arg.Split(':');
            if (ends.Length != 2 || !Reference(ends[0], c, out var a) || !Reference(ends[1], c, out var b)) return false;
            for (var r = Math.Min(a / c.Cols, b / c.Cols); r <= Math.Max(a / c.Cols, b / c.Cols); r++)
                for (var k = Math.Min(a % c.Cols, b % c.Cols); k <= Math.Max(a % c.Cols, b % c.Cols); k++) cells.Add(r * c.Cols + k);
        }

        var numbers = new List<double>();
        foreach (var cell in cells)
        {
            if (cell == c.Cell || document[c.Start].TableDef.IsCovered(cell)) continue;
            if (TryNumber(CellText(c, cell), out var n)) numbers.Add(n);
            else if (arg is "ABOVE" or "LEFT") break;   // a run of numbers stops at the first cell that is not one
        }

        double value;
        switch (func)
        {
            case "SUM": value = numbers.Sum(); break;
            case "AVG" or "AVERAGE": if (numbers.Count == 0) return false; value = numbers.Average(); break;
            case "MIN": if (numbers.Count == 0) return false; value = numbers.Min(); break;
            case "MAX": if (numbers.Count == 0) return false; value = numbers.Max(); break;
            case "COUNT": value = numbers.Count; break;
            default: return false;
        }

        result = Math.Round(value, 4).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        var start = layout.CellStart(c.Start, c.Cell);
        var end = layout.CellEnd(c.Start, c.Cell);
        if (start < 0 || end < 0) return false;
        if (c.Cell == 0) start++;   // past the table's own code
        document.BeginGroup("Formula");
        try
        {
            if (end - 1 > start) document.Delete(start, end - 1 - start);
            document.Insert(start, WpDocument.ToElements(result).ToArray());
        }
        finally { document.EndGroup(); }
        return true;
    }

    // A cell reference like B2: the column letter and the row number.
    private static bool Reference(string text, TableCell c, out int cell)
    {
        cell = 0;
        if (text.Length < 2 || text[0] is < 'A' or > 'Z' || !int.TryParse(text.AsSpan(1), out var r)) return false;
        var col = text[0] - 'A';
        if (col >= c.Cols || r < 1 || r > c.Rows) return false;
        cell = (r - 1) * c.Cols + col;
        return true;
    }

    /// <summary>Removes the table the caret is in, with all its text.</summary>
    public bool DeleteTable()
    {
        if (layout.CellAt(caret) is not { } c) return false;
        var end = layout.CellEnd(c.Start, c.Cols * c.Rows - 1);
        if (end < 0) return false;
        document.BeginGroup("Delete table");
        try { document.Delete(c.Start, end - c.Start); }
        finally { document.EndGroup(); }
        MoveCaret(Math.Min(c.Start, document.Count), false);
        return true;
    }

    private void PaintTableRows(Graphics g, PageLayout page, double tl, double tt, double scale)
    {
        if (page.TableRows.Count == 0) return;
        using var pen = new Pen(colors.Show(Color.FromArgb(0x40, 0x40, 0x40)), 1);
        foreach (var r in page.TableRows)
        {
            if (!colors.Dark && r.Fill is { } fills)   // a fill is made for dark text
                for (var c = 0; c < r.Cols; c++)
                    if (fills[c] >= 0)
                    {
                        var span = Math.Max(1, r.Spans?[c] ?? 1);
                        using var fillBrush = new SolidBrush(Color.FromArgb(fills[c] | unchecked((int)0xFF000000)));
                        g.FillRectangle(fillBrush, (float)(tl + r.ColumnX(c) * scale), (float)(tt + r.Top * scale), (float)((r.ColumnX(Math.Min(r.Cols, c + span)) - r.ColumnX(c)) * scale), (float)(r.Height * scale));
                    }

            if (r.Borders == TableBorders.None) continue;
            var y0 = (float)(tt + r.Top * scale);
            var y1 = (float)(tt + (r.Top + r.Height) * scale);
            if (r.HasLineAbove)
                foreach (var (left, right) in r.LineSegments(above: true)) g.DrawLine(pen, (float)(tl + left * scale), y0, (float)(tl + right * scale), y0);
            if (r.HasLineBelow)
                foreach (var (left, right) in r.LineSegments(above: false)) g.DrawLine(pen, (float)(tl + left * scale), y1, (float)(tl + right * scale), y1);
            for (var c = 0; c <= r.Cols; c++)
            {
                if (c != 0 && c != r.Cols && !r.HasLineBefore(c)) continue;
                var x = (float)(tl + r.ColumnX(c) * scale);
                g.DrawLine(pen, x, y0, x, y1);
            }
        }
    }

    private readonly Dictionary<byte[], Majorsilence.Forms.Drawing.Image?> pictureImages = new(ReferenceEqualityComparer.Instance as IEqualityComparer<byte[]>);

    private Majorsilence.Forms.Drawing.Image? PictureImage(PictureData pic)
    {
        if (pictureImages.TryGetValue(pic.Bytes, out var cached)) return cached;
        Majorsilence.Forms.Drawing.Image? image;
        try { image = Majorsilence.Forms.Drawing.Image.FromStream(new MemoryStream(pic.Bytes)); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or NotSupportedException or IOException) { image = null; }
        pictureImages[pic.Bytes] = image;
        return image;
    }

    /// <summary>Inserts a picture from image file bytes at the caret, sized at 96 dpi and shrunk to fit the column. Returns false when the bytes are not a PNG, JPEG, GIF or BMP.</summary>
    public bool InsertPicture(byte[] bytes)
    {
        var pic = PictureData.FromBytes(bytes, layout.ColumnWidth);
        if (pic is null) return false;
        TypeElements([new Element(CodeKind.Picture, 0, pic)]);
        return true;
    }

    /// <summary>Raised when an equation is double-clicked; it is the selection then.</summary>
    public event EventHandler? EquationActivated;

    /// <summary>Gets the equation that is selected, when nothing else is.</summary>
    public EquationData? SelectedEquation => Selection is var (s, e) && e == s + 1 ? document[s].Data as EquationData : null;

    /// <summary>Inserts an equation at the caret, or in place of the selection.</summary>
    public void InsertEquation(EquationData equation) => TypeElements([new Element(CodeKind.Equation, 0, equation)]);

    /// <summary>Raised when a form field is double-clicked; it is the selection then.</summary>
    public event EventHandler? FormFieldActivated;

    /// <summary>Gets the form field that is selected, when nothing else is.</summary>
    public FormFieldData? SelectedFormField => Selection is var (s, e) && e == s + 1 ? document[s].Data as FormFieldData : null;

    /// <summary>Inserts a form field at the caret, or in place of the selection.</summary>
    public void InsertFormField(FormFieldData field) => TypeElements([new Element(CodeKind.FormField, 0, field)]);

    /// <summary>Selects the equation or form field at a point of a page, if there is one there.</summary>
    private bool SelectObject(CodeKind kind, int page, double x, int index)
    {
        for (var i = Math.Max(0, index - 1); i <= index && i < document.Count; i++)
        {
            if (document[i].Kind != kind) continue;
            var left = layout.Locate(i);
            if (left.Page != page) continue;
            var line = layout.Pages[page].Lines.FirstOrDefault(l => i >= l.Start && i < l.End);
            if (line?.Atoms.FirstOrDefault(a => a.Start == i) is not { } atom || x < line.Left + atom.X || x > line.Left + atom.X + atom.Width) continue;
            Select(i, i + 1);
            return true;
        }

        return false;
    }

    /// <summary>Inserts a horizontal rule at the caret.</summary>
    public void InsertHorizontalLine() => TypeElements([new Element(CodeKind.HorizontalLine)]);

    /// <summary>Raised when a text box is double-clicked; it is the selection then.</summary>
    public event EventHandler? TextBoxActivated;

    /// <summary>Inserts a text box at the caret: bordered text of the given width in inches, on a line of its own or with the paragraph's text beside it.</summary>
    public void InsertTextBox(string text, double widthInches, Justification alignment, bool floating = false)
        => TypeElements([MakeTextBox(new TextBoxData("", 1), text, widthInches, alignment, floating)]);

    // Keeps the place of a box that goes on floating at the same side.
    private static Element MakeTextBox(TextBoxData old, string text, double widthInches, Justification alignment, bool floating)
        => new(CodeKind.TextBox, alignment == Justification.Center ? 1 : alignment == Justification.Right ? 2 : 0, new TextBoxData(text.Replace("\r", "", StringComparison.Ordinal), Math.Clamp(widthInches, 0.5, 12))
        {
            Floating = floating, FloatOffset = old.FloatOffset, FloatDrop = old.FloatDrop, PageTop = old.PageTop,
        });

    /// <summary>Returns the index of the text box just before or after the caret, or -1.</summary>
    public int TextBoxNearCaret()
    {
        var (s, e) = Selection;
        foreach (var i in new[] { s, s - 1, e - 1 })
            if (i >= 0 && i < document.Count && document[i].Kind == CodeKind.TextBox) return i;
        return -1;
    }

    /// <summary>Changes the text, width, alignment and floating of the text box at an element index.</summary>
    public void EditTextBox(int index, string text, double widthInches, Justification alignment, bool floating = false)
    {
        if (index < 0 || index >= document.Count || document[index].Kind != CodeKind.TextBox) return;
        var old = document[index].Data as TextBoxData ?? new TextBoxData("", 1);
        var box = MakeTextBox(old, text, widthInches, alignment, floating);
        if (!floating || !old.Floating || box.Value != document[index].Value) box = MakeTextBox(new TextBoxData("", 1), text, widthInches, alignment, floating);
        document.Replace(index, 1, [box], "Text box", false);
    }

    /// <summary>Raised when the number of a footnote or endnote is double-clicked; the note is then selected.</summary>
    public event EventHandler? NoteActivated;

    /// <summary>Gets the index of the footnote or endnote code selected or beside the caret, or -1.</summary>
    public int NoteNearCaret()
    {
        var (s, e) = Selection;
        foreach (var i in new[] { s, s - 1, e - 1 })
            if (i >= 0 && i < document.Count && document[i].Kind == CodeKind.Footnote) return i;
        return -1;
    }

    /// <summary>Changes the text of the footnote or endnote at an element index. Empty text leaves the note as it is.</summary>
    public void EditNote(int index, string text)
    {
        if (index < 0 || index >= document.Count || document[index].Kind != CodeKind.Footnote) return;
        if (string.IsNullOrWhiteSpace(text) || text.Trim() == document[index].NoteText) return;
        // A note read from a file is written afresh, as its text.
        document.Replace(index, 1, [new Element(CodeKind.Footnote, document[index].Value, text.Trim())], "Edit note", false);
    }

    /// <summary>Inserts a footnote reference at the caret.</summary>
    public void InsertFootnote(string text, bool endnote = false)
    {
        if (!string.IsNullOrWhiteSpace(text)) Perform(() => InsertFootnoteCore(text, endnote), endnote ? "InsertEndnote" : "InsertFootnote", text);
    }

    private void InsertFootnoteCore(string text, bool endnote)
    {
        var (s, e) = Selection;
        document.BeginGroup(endnote ? "Endnote" : "Footnote");
        try
        {
            if (e > s) document.Delete(s, e - s);
            document.Insert(s, new Element(CodeKind.Footnote, endnote ? 1 : 0, text.Trim()));
            MoveCaret(s + 1, false);
        }
        finally { document.EndGroup(); }
    }

    private void PaintHeaderFooters(Graphics g, double pageLeft, double pageTop, int pageNumber)
    {
        var font = GetFont("Times New Roman", HeaderFooterPlacement.FontSize * PxPerPoint, FontStyle.Regular);
        using var brush = new SolidBrush(colors.Show(Color.FromArgb(0x30, 0x30, 0x30)));
        double Width(string t) => g.MeasureRunWidth(t, font) / PxPerPoint;
        foreach (var (hf, isHeader) in new[] { (layout.Pages[pageNumber - 1].HeaderFor(pageNumber, document.Page), true), (layout.Pages[pageNumber - 1].FooterFor(pageNumber, document.Page), false) })
        {
            if (hf is null) continue;
            if (hf.Picture is { } picture)
            {
                var at = HeaderFooterPlacement.Picture(hf, isHeader, document.Page, layout.Pages[pageNumber - 1]);
                PaintPicture(g, picture, new RectangleF((float)(pageLeft + at.X * PxPerPoint), (float)(pageTop + at.Y * PxPerPoint), (float)(at.Width * PxPerPoint), (float)(at.Height * PxPerPoint)));
            }

            foreach (var l in HeaderFooterPlacement.Place(hf, isHeader, document.Page, pageNumber, Width))
                g.DrawRun(l.Text, font, brush, (float)(pageLeft + l.X * PxPerPoint), (float)(pageTop + l.Baseline * PxPerPoint));
        }
    }

    private static void DrawCornerMarks(Graphics g, Pen pen, double l, double t, double r, double b)
    {
        const float m = 8;
        g.DrawLine(pen, (float)l - m, (float)t, (float)l, (float)t);
        g.DrawLine(pen, (float)l, (float)t - m, (float)l, (float)t);
        g.DrawLine(pen, (float)r, (float)t, (float)r + m, (float)t);
        g.DrawLine(pen, (float)r, (float)t - m, (float)r, (float)t);
        g.DrawLine(pen, (float)l - m, (float)b, (float)l, (float)b);
        g.DrawLine(pen, (float)l, (float)b, (float)l, (float)b + m);
        g.DrawLine(pen, (float)r, (float)b, (float)r + m, (float)b);
        g.DrawLine(pen, (float)r, (float)b, (float)r, (float)b + m);
    }

    private void PaintSelection(Graphics g, Brush brush, Line line, (int Start, int End) sel, double tl, double ly)
    {
        var from = Math.Max(sel.Start, line.Start);
        var to = Math.Min(sel.End, line.EndsParagraph ? line.End : line.End);
        var a = layout.Locate(from);
        var b = to >= line.End && !line.EndsParagraph ? EndOfLineX(line) : layout.Locate(to).X;
        if (to >= line.End && line.EndsParagraph) b = EndOfLineX(line) + 4 * PxPerPoint / PointsToPixels;   // show the paragraph mark selected
        if (a.Line != line) return;
        var x1 = tl + a.X * PxPerPoint;
        var x2 = tl + b * PxPerPoint;
        if (x2 > x1) g.FillRectangle(brush, (float)x1, (float)ly, (float)(x2 - x1), (float)(line.Height * PxPerPoint));
    }

    private static double EndOfLineX(Line line)
    {
        if (line.Atoms.Count == 0) return line.Left;
        var last = line.Atoms[^1];
        return line.Left + last.X + last.Width;
    }

    // The picture or text box that is selected by itself, which gets a frame.
    private IFloating? selectedObject;

    private void PaintSelected(Graphics g, object? item, RectangleF at)
    {
        if (item is null || !ReferenceEquals(selectedObject, item)) return;
        using var frame = new Pen(colors.Frame, 2);
        g.DrawRectangle(frame, at.X, at.Y, at.Width, at.Height);
    }

    private void PaintTextBox(Graphics g, Atom box, double x, double y)
    {
        TextBoxPainter.Draw(g, box, x, y, PxPerPoint, colors.Ink);
        PaintSelected(g, box.Start < document.Count ? document[box.Start].Data : null, new RectangleF((float)x, (float)y, (float)(box.BoxWidth * PxPerPoint), (float)(box.PictureHeight * PxPerPoint)));
    }

    private void PaintPicture(Graphics g, PictureData picture, RectangleF at)
    {
        // A picture may have no background of its own, being made for paper.
        if (colors.Dark)
            using (var paper = new SolidBrush(Color.White)) g.FillRectangle(paper, at.X, at.Y, at.Width, at.Height);
        if (picture.Drawing is { } shapes) DrawingRenderer.Draw(g, shapes, at);
        else if (PictureImage(picture) is { } img) g.DrawImage(img, at);
        else
            using (var missing = new Pen(Color.Gray, 1)) g.DrawRectangle(missing, at.X, at.Y, at.Width, at.Height);
        PaintSelected(g, picture, at);
    }

    private void PaintLine(Graphics g, Line line, double tl, double ly, bool inBody = true)
    {
        foreach (var f in line.Floats)
        {
            var at = new RectangleF((float)(tl + (line.BlockX + f.X) * PxPerPoint), (float)(ly + f.Drop * PxPerPoint), (float)(f.Width * PxPerPoint), (float)(f.Height * PxPerPoint));
            if (f.Item is PictureData picture) PaintPicture(g, picture, at);
            else if (f.Box is { } text)
            {
                TextBoxPainter.Draw(g, text, at.X, at.Y, PxPerPoint, colors.Ink);
                PaintSelected(g, f.Item, at);
            }
        }

        foreach (var a in line.Atoms)
        {
            if (a.Kind == AtomKind.Gap) continue;
            var x = tl + (line.Left + a.X) * PxPerPoint;
            var baseline = ly + (line.Baseline + a.BaselineShift) * PxPerPoint;
            if (a.State.Has(Attr.Redact))
                using (var marked = new SolidBrush(colors.Dark ? Color.FromArgb(0xA0, 0x20, 0x20) : Color.FromArgb(0xFF, 0xC0, 0xC0))) g.FillRectangle(marked, (float)x, (float)ly, (float)(a.Width * PxPerPoint), (float)(line.Height * PxPerPoint));
            if (a.Kind == AtomKind.Rule)
            {
                using var rulePen = new Pen(colors.Ink, 1);
                var ry = (float)(baseline - a.PictureHeight / 2 * PxPerPoint);
                g.DrawLine(rulePen, (float)x, ry, (float)(x + a.Width * PxPerPoint), ry);
                continue;
            }

            if (a.Kind == AtomKind.Box)
            {
                PaintTextBox(g, a, x + a.BoxOffset * PxPerPoint, baseline - a.PictureHeight * PxPerPoint);
                continue;
            }

            if (a.Kind == AtomKind.Picture)
            {
                if (a.Picture is not null) PaintPicture(g, a.Picture, new RectangleF((float)x, (float)(baseline - a.PictureHeight * PxPerPoint), (float)(a.Width * PxPerPoint), (float)(a.PictureHeight * PxPerPoint)));
                continue;
            }

            var style = (a.Font.Bold ? FontStyle.Bold : FontStyle.Regular) | (a.Font.Italic ? FontStyle.Italic : FontStyle.Regular);
            var color = a.State.Has(Attr.Redline) ? Color.FromArgb(0xC0, 0, 0) : a.State.Color != 0 ? Color.FromArgb(a.State.Color | unchecked((int)0xFF000000)) : Color.Black;
            color = colors.Show(color);
            if (a.Equation is { } equation) EquationPainter.Draw(g, equation, x, baseline, PxPerPoint, color);
            if (a.Field is { } field) FormFieldPainter.Draw(g, field, x, baseline, PxPerPoint, color);
            using var brush = new SolidBrush(color);
            if (a.Kind == AtomKind.Word)
            {
                ExactText.Draw(g, a.Text, a.Font.Name, style, a.Font.Size * PxPerPoint, brush, x, baseline);
            }

            var w = (float)(a.Width * PxPerPoint);
            if (inBody && a.Kind == AtomKind.Word && IsMisspelled(a.Start, a.Start + a.Count)) PaintSquiggle(g, (float)x, w, (float)(baseline + a.Font.Size * PxPerPoint * 0.18));
            using var pen = new Pen(color, 1);
            if (a.State.Has(Attr.Underline) || a.State.Has(Attr.DoubleUnderline))
            {
                var uy = (float)(baseline + a.Font.Size * PxPerPoint * 0.12);
                g.DrawLine(pen, (float)x, uy, (float)x + w, uy);
                if (a.State.Has(Attr.DoubleUnderline)) g.DrawLine(pen, (float)x, uy + 2, (float)x + w, uy + 2);
            }

            if (a.State.Has(Attr.Strikeout))
            {
                var sy = (float)(baseline - a.Font.Size * PxPerPoint * 0.3);
                g.DrawLine(pen, (float)x, sy, (float)x + w, sy);
            }
        }
    }

    // True when a word the checker flagged overlaps the elements [from, to) and the caret is not at the end of it (still being typed).
    private bool IsMisspelled(int from, int to)
    {
        var words = MisspelledWords;
        var lo = 0;
        var hi = words.Count;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (words[mid].End <= from) lo = mid + 1;
            else hi = mid;
        }

        for (var i = lo; i < words.Count && words[i].Start < to; i++)
            if (!(caret >= words[i].Start && caret <= words[i].End && Focused)) return true;
        return false;
    }

    private void PaintSquiggle(Graphics g, float x, float width, float y)
    {
        using var pen = new Pen(colors.Dark ? Color.FromArgb(0xFF, 0x90, 0x90) : Color.FromArgb(0xD0, 0, 0), 1);
        const float step = 2;
        var up = false;
        var px = x;
        for (var cx = x + step; cx <= x + width + step; cx += step)
        {
            var nx = Math.Min(cx, x + width);
            g.DrawLine(pen, px, y + (up ? 0 : 2), nx, y + (up ? 2 : 0));
            px = nx;
            up = !up;
        }
    }

#if FORMS_TEXT_INPUT
    /// <summary>Gets whether typed text goes into the document: always, so an input method is offered while this has the focus.</summary>
    public bool AcceptsTextInput => true;

    /// <summary>Gets the caret's place in this control, where an input method shows what it is composing.</summary>
    public System.Drawing.Rectangle CaretBounds
    {
        get
        {
            var (x, y, h) = CaretPoint();
            return new System.Drawing.Rectangle((int)Math.Round(x), (int)Math.Round(y), 1, (int)Math.Ceiling(h));
        }
    }
#endif

    private void PaintCaret(Graphics g)
    {
        var (x, y, h) = CaretPoint();
        if (y + h < 0 || y > ClientSize.Height) return;
        using var pen = new Pen(Typeover && !colors.Dark ? Color.FromArgb(0xC0, 0, 0) : colors.Ink, Typeover ? 3 : 1);
        g.DrawLine(pen, (float)x, (float)y, (float)x, (float)(y + h));
    }

    // ---- caret and selection ---------------------------------------------------------------------------------------

    private void OnDocumentChanged(DocumentChange c)
    {
        EditVersion++;
        spellDirty = true;
        Block = false;
        // Keep the caret on the same text when something changes before it.
        var end = c.Index + c.Removed;
        int Fix(int p) => p >= end ? p + c.Inserted - c.Removed : p > c.Index ? c.Index + Math.Min(c.Inserted, p - c.Index) : p;
        caret = Math.Min(Fix(caret), document.Count);
        anchor = Math.Min(Fix(anchor), document.Count);
    }

    private void OnLayoutChanged()
    {
        UpdateScrollRange();
        Invalidate();
    }

    private void MoveCaret(int index, bool extend, bool keepX = false)
    {
        shadowX = null;
        index = Math.Clamp(index, 0, document.Count);
        caret = index;
        if (!extend) anchor = index;
        if (!keepX) wantX = null;
        caretOn = true;
        ScrollToCaret();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Selects a range.</summary>
    public void Select(int start, int end)
    {
        anchor = Math.Clamp(start, 0, document.Count);
        caret = Math.Clamp(end, 0, document.Count);
        ScrollToCaret();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Selects everything.</summary>
    public void SelectAll() => Select(0, document.Count);

    /// <summary>Gets the selected text.</summary>
    public string SelectedText => document.GetText(Selection.Start, Selection.End - Selection.Start);

    // ---- editing ---------------------------------------------------------------------------------------------------

    private int performing;

    /// <summary>
    /// Raised after something was typed, moved or edited that a macro can say, with the name of the statement, its values, and
    /// whether it is one that takes how often to do it (see <see cref="KeyActions"/>).
    /// </summary>
    public event Action<string, object[], bool>? Performed;

    /// <summary>Gets a number that goes up whenever the document or its page setup changes.</summary>
    public int EditVersion { get; private set; }

    /// <summary>Gets or sets whether the mouse leaves the caret alone, as while a macro is recorded.</summary>
    public bool KeyboardOnly { get; set; }

    // Only the outermost of nested steps is reported.
    private T Perform<T>(Func<T> action, Func<T, bool> report, string? name, bool counts, params object[] values)
    {
        T result;
        performing++;
        try { result = action(); }
        finally { performing--; }
        if (performing == 0 && name is not null && report(result)) Performed?.Invoke(name, values, counts);
        return result;
    }

    private void Perform(Action action, string name, params object[] values) => Perform(() => { action(); return true; }, static _ => true, name, false, values);

    /// <summary>Types text at the caret, replacing the selection.</summary>
    public void TypeText(string text)
    {
        if (!string.IsNullOrEmpty(text)) Perform(() => TypeTextCore(text), "Type", text);
    }

    private void TypeTextCore(string text)
    {
        var single = text.Length == 1 && Selection.End == Selection.Start && !Typeover;
        if (single && QuickCorrectEnabled && text[0] is '"' or '\'')
        {
            var at = Selection.Start;
            text = QuickCorrect.Quote(text[0], at > 0 && document[at - 1].IsChar ? (char)Math.Min(document[at - 1].Value, 0xFFFF) : null);
        }

        var elements = WpDocument.ToElements(text).ToArray();
        if (elements.Length == 0) return;
        document.BeginGroup("Typing");
        try
        {
            var (s, e) = Selection;
            if (e > s) DeleteSpan(s, e);
            else if (Typeover)
            {
                var n = 0;
                while (n < elements.Length && s + n < document.Count && document[s + n].IsChar) n++;
                if (n > 0) document.Delete(s, n);
            }
            if (e == s) elements = [.. ShadowTabs(s, true), .. elements];
            document.Insert(s, elements, typing: elements.Length == 1 && e == s);
            MoveCaret(s + elements.Length, false);
            if (single && QuickCorrectEnabled && (text[0] is ' ' or '.' or ',' or ';' or ':' or '!' or '?' or ')' || text[0] == '\n') && QuickCorrect.Correct(document, s) is var (ws, wl, repl))
            {
                document.Replace(ws, wl, WpDocument.ToElements(repl).ToArray(), "QuickCorrect");
                MoveCaret(s + 1 + repl.Length - wl, false);
            }
        }
        finally { document.EndGroup(); }
    }

    /// <summary>
    /// Shrinks the margins (never below half an inch, a tenth at a time), then single-spaces the text, until the document fits in
    /// <paramref name="targetPages"/> pages, as WordPerfect's Make It Fit does. Nothing changes if it cannot be made to fit.
    /// </summary>
    /// <returns>Whether the document now fits.</returns>
    public bool MakeItFit(int targetPages)
    {
        if (targetPages < 1) return false;
        if (layout.Pages.Count <= targetPages) return true;
        var page = document.Page;
        var (l, r, t, b) = (page.Left, page.Right, page.Top, page.Bottom);
        const double Floor = 0.5;
        for (var step = 0; step < 100 && layout.Pages.Count > targetPages; step++)
        {
            var moved = false;
            foreach (var margin in new[] { 0, 1, 2, 3 })
            {
                var v = margin switch { 0 => page.Left, 1 => page.Right, 2 => page.Top, _ => page.Bottom };
                if (v <= Floor + 1e-9) continue;
                v = Math.Max(Floor, v - 0.1);
                switch (margin) { case 0: page.Left = v; break; case 1: page.Right = v; break; case 2: page.Top = v; break; default: page.Bottom = v; break; }
                moved = true;
            }

            layout.Rebuild();
            if (!moved) break;
        }

        if (layout.Pages.Count > targetPages)
        {
            document.BeginGroup("Make It Fit");
            try { Formatting.SetLineSpacing(document, 0, document.Count, 1.0); }
            finally { document.EndGroup(); }
            layout.Rebuild();
        }

        var fits = layout.Pages.Count <= targetPages;
        if (!fits) (page.Left, page.Right, page.Top, page.Bottom) = (l, r, t, b);
        ApplyPageSetup();
        return fits;
    }

    /// <summary>Gets or sets whether typing is corrected as it goes (typos, sentence capitals, curly quotes).</summary>
    public bool QuickCorrectEnabled { get; set; } = true;

    // An empty cell that a joined one covers has nowhere of its own on the page: the caret goes on to the next one.
    private int PastCovered(int index, int step)
    {
        index = Math.Clamp(index, 0, document.Count);
        while (index > 0 && index < document.Count && document[index].Kind == CodeKind.Cell
            && layout.CellAt(index) is { } c && document[c.Start].TableDef.IsCovered(c.Cell))
            index += step;
        return index;
    }

    /// <summary>Deletes the selection, or the character before the caret.</summary>
    public void Backspace()
    {
        var (s, e) = Selection;
        if (e > s) { DeleteSpan(s, e); MoveCaret(s, false); return; }
        if (s == 0) return;
        if (document[s - 1].Kind is CodeKind.Cell or CodeKind.TableStart) { MoveCaret(PastCovered(s - 1, -1), false); return; }
        // A deleted code takes its partner with it, as in WordPerfect.
        if (document[s - 1].Kind is CodeKind.AttrOn or CodeKind.AttrOff) { document.DeleteCode(s - 1); MoveCaret(Math.Min(s - 1, document.Count), false); return; }
        var ps = document.ParagraphStart(s);
        if (MarkerLength(ps) is > 0 and var marker && s == ps + marker) { LeaveList(ps); return; }
        if (document[s - 1].Kind == CodeKind.HardReturn) { KeepingNumbers("Delete", s - 1, s, () => { document.Delete(s - 1, 1); MoveCaret(s - 1, false); }); return; }
        document.Delete(s - 1, 1);
        MoveCaret(s - 1, false);
    }

    /// <summary>Deletes the selection, or the character after the caret.</summary>
    public void DeleteForward()
    {
        var (s, e) = Selection;
        if (e > s) { DeleteSpan(s, e); MoveCaret(s, false); return; }
        if (s >= document.Count) return;
        if (document[s].Kind is CodeKind.Cell or CodeKind.TableStart) { MoveCaret(PastCovered(s + 1, 1), false); return; }
        if (document[s].Kind is CodeKind.AttrOn or CodeKind.AttrOff) { document.DeleteCode(s); MoveCaret(Math.Min(s, document.Count), false); return; }
        if (document[s].Kind == CodeKind.HardReturn)
        {
            var join = 1 + (MarkerLength(document.ParagraphStart(s)) > 0 ? MarkerLength(s + 1) : 0);
            KeepingNumbers("Delete", s, s + join, () => { document.Delete(s, join); MoveCaret(s, false); });
            return;
        }

        document.Delete(s, 1);
        MoveCaret(s, false);
    }

    /// <summary>Toggles an attribute (see <see cref="Attr"/>) on the selection, or for the text typed next.</summary>
    public void ToggleAttribute(int attribute)
    {
        var (s, e) = Selection;
        var r = Formatting.ToggleAttribute(document, s, e, attribute);
        if (s == e) MoveCaret(r.Start, false);
        else Select(r.Start, r.End);
    }

    /// <summary>Sets the justification of the paragraphs the selection touches.</summary>
    public void SetJustification(Justification j)
    {
        var (s, e) = Selection;
        var before = document.Count;
        Formatting.SetJustification(document, s, e, j);
        var delta = document.Count - before;
        if (HasSelection) Select(Selection.Start, Selection.End); else MoveCaret(caret, false);
        _ = delta;
    }

    private TextState? copiedFormat;

    /// <summary>Gets whether a format has been copied with <see cref="CopyFormat"/>.</summary>
    public bool HasCopiedFormat => copiedFormat is not null;

    /// <summary>Remembers the formatting at the start of the selection (or the caret): font, size, colour, attributes, justification and spacing.</summary>
    public void CopyFormat()
    {
        // Codes at the very start of a selection (a bold-on just before the text) are not yet in force: read the state at the first character.
        var (s, e) = Selection;
        var at = s;
        while (at < e && at < document.Count && !document[at].IsChar) at++;
        copiedFormat = document.StateAt(at < e ? at : s).Clone();
    }

    /// <summary>Applies the formatting remembered by <see cref="CopyFormat"/> to the selection (QuickFormat). Does nothing without a selection or copied format.</summary>
    public void ApplyFormat()
    {
        if (copiedFormat is { } f && HasSelection) ApplyState(f, "QuickFormat");
    }

    /// <summary>Applies the named style from the document's style list to the paragraphs the selection (or caret) touches. Returns false for an unknown name.</summary>
    public bool ApplyStyle(string name) => Perform(() => ApplyStyleCore(name), static known => known, "Style", false, name);

    private bool ApplyStyleCore(string name)
    {
        if (!document.Styles.TryGetValue(name, out var style)) return false;
        var (s, e) = Selection;
        var hadSelection = e > s;
        var from = document.ParagraphStart(s);
        var to = document.ParagraphEnd(hadSelection ? e - 1 : e);
        var oldCaret = caret;
        document.BeginGroup("Style: " + name);
        try
        {
            Select(from, to);
            if (to > from) ApplyState(style, "Style: " + name);
            else
            {
                // An empty paragraph has no text to format: put the style's codes at the caret for what is typed next.
                MoveCaret(from, false);
            }
        }
        finally { document.EndGroup(); }
        if (hadSelection) Select(Math.Min(from, document.Count), Math.Min(document.ParagraphEnd(Math.Min(from, document.Count)), document.Count)); else MoveCaret(Math.Min(oldCaret, document.Count), false);
        return true;
    }

    /// <summary>Saves the formatting at the start of the selection (or caret) as a style with this name, replacing one of the same name.</summary>
    public void SaveStyle(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var (s, e) = Selection;
        var at = s;
        while (at < e && at < document.Count && !document[at].IsChar) at++;
        document.SetStyle(name.Trim(), document.StateAt(at < e ? at : s));
    }

    private void ApplyState(TextState f, string label)
    {
        document.BeginGroup(label);
        try
        {
            bool Uniform(Func<TextState, bool> matches)
            {
                var (s0, e0) = Selection;
                for (var i = s0; i < e0; i++)
                    if (document[i].IsChar && !matches(document.StateAt(i))) return false;
                return true;
            }

            var (s, e) = Selection;
            if (!Uniform(x => x.FontName == f.FontName)) Formatting.SetFont(document, s, e, f.FontName);
            (s, e) = Selection;
            if (!Uniform(x => Math.Abs(x.FontSize - f.FontSize) < 0.01)) Formatting.SetFontSize(document, s, e, f.FontSize);
            (s, e) = Selection;
            if (!Uniform(x => x.Color == f.Color)) Formatting.SetColor(document, s, e, f.Color);
            (s, e) = Selection;
            if (!Uniform(x => x.Justification == f.Justification)) Formatting.SetJustification(document, s, e, f.Justification);
            (s, e) = Selection;
            if (!Uniform(x => Math.Abs(x.LineSpacing - f.LineSpacing) < 0.001)) Formatting.SetLineSpacing(document, s, e, f.LineSpacing);
            for (var attr = 0; attr <= Attr.Blink; attr++)
            {
                (s, e) = Selection;
                var all = true;
                var any = false;
                for (var i = s; i < e; i++)
                {
                    if (!document[i].IsChar) continue;
                    var on = document.StateAt(i).Has(attr);
                    all &= on;
                    any |= on;
                }

                // A toggle turns the attribute on throughout unless it is already on throughout, when it turns it off.
                var toggles = f.Has(attr) ? (all ? 0 : 1) : (all ? 1 : any ? 2 : 0);
                for (var t = 0; t < toggles; t++)
                {
                    (s, e) = Selection;
                    var r = Formatting.ToggleAttribute(document, s, e, attr);
                    Select(r.Start, r.End);
                }
            }
        }
        finally { document.EndGroup(); }
    }

    /// <summary>Undoes the last step.</summary>
    public void Undo()
    {
        var at = document.Undo();
        if (at >= 0) MoveCaret(at, false);
    }

    /// <summary>Redoes the last undone step.</summary>
    public void Redo()
    {
        var at = document.Redo();
        if (at >= 0) MoveCaret(at, false);
    }

    // What this program last copied: pasting it back puts the codes themselves back, whatever the other formats keep.
    private static (string Plain, Element[] Items, TextState Start, TextState End)? lastCopy;

    /// <summary>Copies the selection to the clipboard as text, with its Rich Text Format and HTML forms.</summary>
    public void Copy()
    {
        if (!HasSelection) return;
        var (s, e) = Selection;
        var plain = SelectedText;
        Clipboard.SetText(plain);
        Clipboard.SetData(DataFormats.Rtf.Name, ClipboardFormats.ToRtf(document, s, e));
        Clipboard.SetData(DataFormats.Html.Name, ClipboardFormats.ToHtml(document, s, e));
        lastCopy = (plain, document.Slice(s, e - s), document.StateAt(s), document.StateAt(e));
    }

    /// <summary>Cuts the selection to the clipboard.</summary>
    public void Cut()
    {
        if (!HasSelection) return;
        Copy();
        Backspace();
    }

    /// <summary>
    /// Puts the paragraphs of the selection (or of the whole document when nothing is selected) in order, by their text or by the number
    /// each starts with. Each paragraph keeps its codes. Returns how many paragraphs were sorted; paragraphs inside tables are left alone.
    /// </summary>
    public int SortParagraphs(bool descending, bool numeric)
    {
        var (s, e) = HasSelection ? Selection : (0, document.Count);
        var from = document.ParagraphStart(s);
        var to = e;
        while (to < document.Count && (to == s || !document[to - 1].EndsParagraph)) to++;
        if (to <= from) return 0;
        var parts = new List<Element[]>();
        var begin = from;
        for (var i = from; i < to; i++)
        {
            if (document[i].Kind is CodeKind.TableStart or CodeKind.Cell) return 0;
            if (document[i].EndsParagraph) { parts.Add(document.Slice(begin, i + 1 - begin)); begin = i + 1; }
        }

        var lastHasReturn = begin >= to;
        if (!lastHasReturn) parts.Add([.. document.Slice(begin, to - begin), Element.HRt]);
        if (parts.Count < 2) return 0;
        static string Key(Element[] p) => string.Concat(p.Where(x => x.Kind == CodeKind.Char && x.Value < 0x10000).Select(x => (char)x.Value)).Trim();
        static double Number(string key)
        {
            var end = 0;
            while (end < key.Length && (char.IsDigit(key[end]) || key[end] is '.' or ',' or '-' && end == 0)) end++;
            return double.TryParse(key[..end].Replace(",", "", StringComparison.Ordinal), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : double.NegativeInfinity;
        }

        var ordered = numeric
            ? parts.OrderBy(p => Number(Key(p))).ThenBy(p => Key(p), StringComparer.CurrentCultureIgnoreCase)
            : parts.OrderBy(p => Key(p), StringComparer.CurrentCultureIgnoreCase);
        var sorted = (descending ? ordered.Reverse() : ordered).SelectMany(p => p).ToList();
        if (!lastHasReturn) sorted.RemoveAt(sorted.Count - 1);   // the end of the document had no return of its own
        KeepingNumbers("Sort", from, to, () =>
        {
            document.BeginGroup("Sort");
            try
            {
                document.Delete(from, to - from);
                document.Insert(from, [.. sorted]);
                MoveCaret(from, false);
            }
            finally { document.EndGroup(); }
        });
        return parts.Count;
    }

    /// <summary>Pastes from the clipboard at the caret: what this program copied, else HTML or Rich Text Format with their formatting, else plain text.</summary>
    public void Paste()
    {
        var text = Clipboard.GetText();
        var (from, to) = Selection;
        if (text.Contains('\n', StringComparison.Ordinal)) KeepingNumbers("Paste", from, to, () => PasteText(text));
        else PasteText(text);
    }

    private void PasteText(string text)
    {
        var at = Selection.Start;
        var here = document.StateAt(at);
        List<Element>? items = null;
        if (lastCopy is { } copy && copy.Plain == text)
        {
            items = ClipboardFormats.Transition(here, copy.Start);
            items.AddRange(copy.Items);
            items.AddRange(ClipboardFormats.Transition(copy.End, here));
        }
        else if (Clipboard.ContainsText(TextDataFormat.Html))
            items = ClipboardFormats.FromHtml(Clipboard.GetText(TextDataFormat.Html), here);
        else if (Clipboard.ContainsText(TextDataFormat.Rtf))
            items = ClipboardFormats.FromRtf(Clipboard.GetText(TextDataFormat.Rtf), here);

        if (items is { Count: > 0 } && items.Any(i => i.Kind is not (CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.Font or CodeKind.FontSize or CodeKind.Color or CodeKind.Justification or CodeKind.LineSpacing)))
        {
            TypeElements([.. items]);
            return;
        }

        if (!string.IsNullOrEmpty(text)) TypeText(text);
    }

    /// <summary>Finds text from the caret on (wrapping once) and selects it. Returns whether it was found.</summary>
    public bool Find(string text, bool backwards = false, bool matchCase = false)
        => !string.IsNullOrEmpty(text) && Perform(() => FindCore(text, backwards, matchCase), static _ => true, backwards ? "FindPrevious" : "Find", false, matchCase ? [text, true] : [text]);

    private bool FindCore(string text, bool backwards, bool matchCase)
    {
        lastFindText = text;
        var all = document.GetText();
        // GetText maps elements 1:1 to chars only when every element is a BMP char or whitespace; map by element instead.
        var map = new List<int>(all.Length);
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < document.Count; i++)
        {
            var t = document.GetText(i, 1);
            foreach (var ch in t) { sb.Append(ch); map.Add(i); }
        }

        var hay = sb.ToString();
        var cmp = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var startChar = map.FindIndex(i => i >= (backwards ? Selection.Start : Selection.End));
        if (startChar < 0) startChar = hay.Length;
        var hit = backwards
            ? (startChar > 0 ? hay.LastIndexOf(text, Math.Max(0, startChar - 1), cmp) : -1)
            : hay.IndexOf(text, Math.Min(startChar, hay.Length), cmp);
        if (hit < 0) hit = backwards ? hay.LastIndexOf(text, cmp) : hay.IndexOf(text, cmp);
        if (hit < 0) return false;
        Select(map[hit], map[hit + text.Length - 1] + 1);
        return true;
    }

    /// <summary>Finds the text last searched for again.</summary>
    public bool FindNext(bool backwards = false) => lastFindText is not null && Find(lastFindText, backwards);

    /// <summary>Replaces the selection if it equals the text to find, then finds the next one.</summary>
    public int ReplaceAll(string find, string replacement, bool matchCase = false)
        => Perform(() => ReplaceAllCore(find, replacement, matchCase), static _ => true, "ReplaceAll", false, matchCase ? [find, replacement, true] : [find, replacement]);

    private int ReplaceAllCore(string find, string replacement, bool matchCase)
    {
        var count = 0;
        document.BeginGroup("Replace all");
        try
        {
            Select(0, 0);
            for (var from = 0; Find(find, false, matchCase); from = caret)
            {
                var (s, e) = Selection;
                // The search has gone round to the top, where it would find its own replacements.
                if (s < from) { MoveCaret(from, false); break; }
                document.Replace(s, e - s, WpDocument.ToElements(replacement).ToArray(), "Replace");
                MoveCaret(s + WpDocument.ToElements(replacement).Count(), false);
                count++;
            }
        }
        finally { document.EndGroup(); }

        return count;
    }

    // ---- input -----------------------------------------------------------------------------------------------------

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => true;

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (HandleKey(e.KeyCode, e.Control, e.Shift, e.Alt))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    /// <summary>Handles a navigation or editing key. Returns whether it was used. (Also the entry point for tests and the shell.)</summary>
    public bool HandleKey(Keys key, bool ctrl, bool shift, bool alt)
    {
        if (alt) return false;
        if (key is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End) shift |= Block;
        return Perform(() => HandleKeyCore(key == Keys.Tab && shift ? key | Keys.Shift : key, ctrl, shift), static used => used, KeyActions.NameOf(key, ctrl, shift), true);
    }

    private bool HandleKeyCore(Keys key, bool ctrl, bool shift)
    {
        if (key is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End) { }
        else if (ctrl && !EditingShortcuts && key is >= Keys.A and <= Keys.Z) return false;
        switch (key)
        {
            case Keys.Left: MoveCaret(PastCovered(ctrl ? WordLeft(caret) : caret - 1, -1), shift); return true;
            case Keys.Right: MoveCaret(PastCovered(ctrl ? WordRight(caret) : caret + 1, 1), shift); return true;
            case Keys.Up when ctrl: MoveCaret(document.ParagraphStart(caret > 0 && document.ParagraphStart(caret) == caret ? caret - 1 : caret), shift); return true;
            case Keys.Down when ctrl: MoveCaret(Math.Min(document.Count, document.ParagraphEnd(caret) + 1), shift); return true;
            case Keys.Up: MoveVertical(-1, shift); return true;
            case Keys.Down: MoveVertical(1, shift); return true;
            case Keys.PageUp: MoveVertical(-Math.Max(1, (int)(ClientSize.Height / (14 * PxPerPoint))), shift); return true;
            case Keys.PageDown: MoveVertical(Math.Max(1, (int)(ClientSize.Height / (14 * PxPerPoint))), shift); return true;
            case Keys.Home when ctrl: MoveCaret(0, shift); return true;
            case Keys.End when ctrl: MoveCaret(document.Count, shift); return true;
            case Keys.Home: MoveCaret(layout.LineBounds(caret).Start, shift); return true;
            case Keys.End: MoveCaret(layout.LineBounds(caret).End, shift); return true;
            case Keys.Back: Backspace(); return true;
            case Keys.Delete: DeleteForward(); return true;
            case Keys.Enter: EnterKey(); return true;
            case Keys.Tab when AtOutlineStart(): ChangeOutlineLevel(1); return true;
            case Keys.Tab | Keys.Shift when AtOutlineStart(): ChangeOutlineLevel(-1); return true;
            case Keys.Tab when layout.CellAt(caret) is not null: MoveToCell(1); return true;
            case Keys.Tab | Keys.Shift when layout.CellAt(caret) is not null: MoveToCell(-1); return true;
            case Keys.Tab: TypeElements([Element.Tab]); return true;
            case Keys.Insert: Typeover = !Typeover; Invalidate(); SelectionChanged?.Invoke(this, EventArgs.Empty); return true;
            case Keys.A when ctrl: SelectAll(); return true;
            case Keys.Z when ctrl && shift: Redo(); return true;
            case Keys.Z when ctrl: Undo(); return true;
            case Keys.Y when ctrl: Redo(); return true;
            case Keys.C when ctrl: Copy(); return true;
            case Keys.X when ctrl: Cut(); return true;
            case Keys.V when ctrl: Paste(); return true;
            case Keys.B when ctrl: ToggleAttribute(Attr.Bold); return true;
            case Keys.I when ctrl: ToggleAttribute(Attr.Italic); return true;
            case Keys.U when ctrl: ToggleAttribute(Attr.Underline); return true;
            case Keys.L when ctrl: SetJustification(Justification.Left); return true;
            case Keys.E when ctrl: SetJustification(Justification.Center); return true;
            case Keys.R when ctrl: SetJustification(Justification.Right); return true;
            case Keys.J when ctrl: SetJustification(Justification.Full); return true;
        }

        return false;
    }

    // The shadow cursor: text typed where the click was, past the end of the line, gets tabs to reach it.
    private Element[] ShadowTabs(int at, bool applies)
    {
        var x = shadowX;
        shadowX = null;
        if (x is not { } sx || at != shadowIndex || !ShadowCursor || !applies) return [];
        // One tab per stop between the end of the line and the click.
        var from = layout.Locate(at).X;
        var tabs = new List<Element>();
        for (var stop = document.Page.NextTabStop(from); stop <= sx && tabs.Count < 40; stop = document.Page.NextTabStop(stop + 0.01)) tabs.Add(Element.Tab);
        return [.. tabs];
    }

    private void TypeElements(Element[] items)
    {
        document.BeginGroup("Typing");
        try
        {
            var (s, e) = Selection;
            if (e > s) DeleteSpan(s, e);
            if (e == s) items = [.. ShadowTabs(s, items.Length > 0 && items[0].Kind != CodeKind.HardReturn), .. items];
            document.Insert(s, items);
            MoveCaret(s + items.Length, false);
        }
        finally { document.EndGroup(); }
    }

    private void MoveVertical(int lines, bool extend)
    {
        wantX ??= layout.Locate(caret).X;
        MoveCaret(layout.MoveVertical(caret, lines, wantX), extend, keepX: true);
    }

    private int WordLeft(int i)
    {
        while (i > 0 && !IsWordChar(i - 1)) i--;
        while (i > 0 && IsWordChar(i - 1)) i--;
        return i;
    }

    private int WordRight(int i)
    {
        while (i < document.Count && IsWordChar(i)) i++;
        while (i < document.Count && !IsWordChar(i)) i++;
        return i;
    }

    private bool IsWordChar(int i) => document[i].IsChar && document[i].Value != ' ' && document[i].Value != 0xA0;

    /// <inheritdoc />
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled) return;
        var text = e.Text;
        if (string.IsNullOrEmpty(text)) text = e.KeyChar.ToString();
        if (text.Length == 1 && text[0] < ' ') return;
        TypeText(text.Replace("\r", "\n"));
        e.Handled = true;
    }

    private (int Page, double X, double Y) ToPage(int px, int py)
    {
        var pages = layout.Pages;
        var page = 0;
        for (var i = 0; i < pages.Count; i++)
        {
            var h = Mode == ViewMode.Draft ? DraftPageHeightPx(i) : PageHeightPx;
            if (py >= PageTop(i) - Gap / 2.0) page = i;
            if (py < PageTop(i) + h + Gap / 2.0) { page = i; break; }
        }

        if (Mode == ViewMode.TwoPages && page + 1 < pages.Count && px >= PageLeft(page + 1) - Gap / 2.0) page++;
        return (page, (px - TextLeft(page)) / PxPerPoint, (py - TextTop(page)) / PxPerPoint);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        shadowX = null;
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left || KeyboardOnly) return;
        var (page, x, y) = ToPage(e.X, e.Y);
        if ((ModifierKeys & Keys.Shift) == 0 && layout.ObjectAt(page, x, y) is >= 0 and var at)
        {
            Block = false;
            Select(at, at + 1);
            if (e.Clicks == 2 && document[at].Kind == CodeKind.TextBox) TextBoxActivated?.Invoke(this, EventArgs.Empty);
            return;
        }

        var index = layout.HitTest(page, x, y);
        if (e.Clicks >= 3) Select(document.ParagraphStart(index), Math.Min(document.Count, document.ParagraphEnd(index) + 1));
        else if (e.Clicks == 2 && SelectObject(CodeKind.Equation, page, x, index)) EquationActivated?.Invoke(this, EventArgs.Empty);
        else if (e.Clicks == 2 && SelectObject(CodeKind.FormField, page, x, index)) FormFieldActivated?.Invoke(this, EventArgs.Empty);
        else if (e.Clicks == 2 && SelectObject(CodeKind.Footnote, page, x, index)) NoteActivated?.Invoke(this, EventArgs.Empty);
        else if (e.Clicks == 2) Select(WordLeftOrSelf(index), WordEnd(index));
        else
        {
            Block = false;
            MoveCaret(index, (ModifierKeys & Keys.Shift) != 0);
            dragging = true;
            if (ShadowCursor && (ModifierKeys & Keys.Shift) == 0 && (index >= document.Count || document[index].Kind == CodeKind.HardReturn) && layout.CellAt(index) is null
                && x > layout.Locate(index).X + 14)
            {
                shadowX = x;
                shadowIndex = index;
            }
        }
    }

    private int WordLeftOrSelf(int i)
    {
        while (i > 0 && IsWordChar(i - 1)) i--;
        return i;
    }

    private int WordEnd(int i)
    {
        while (i < document.Count && IsWordChar(i)) i++;
        return i;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging) return;
        var (page, x, y) = ToPage(e.X, e.Y);
        MoveCaret(layout.HitTest(page, x, y), true);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        dragging = false;
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if ((ModifierKeys & Keys.Control) != 0)
        {
            Zoom *= e.Delta > 0 ? 1.1 : 1 / 1.1;
            return;
        }

        scrollY = Math.Clamp(scrollY - e.Delta / 2, 0, MaxScroll);
        SyncScrollBar();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollRange();
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            blink.Stop();
            blink.Dispose();
            measurer.Dispose();
            foreach (var f in fontCache.Values) f.Dispose();
        }

        base.Dispose(disposing);
    }
}
