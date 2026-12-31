using Majorsilence.WP.Document;

namespace Majorsilence.WP.Layout;

/// <summary>A position on a page: the element index, the page, and where the caret goes, in points from the page's text area.</summary>
public readonly record struct Caret(int Index, int Page, double X, double Top, double Height, Line? Line);

/// <summary>
/// Lays a document out in lines and pages. Paragraphs are laid out one at a time and kept, so an edit re-lays out only the
/// paragraphs it touched (plus any after them whose starting format changed), then pages are filled again.
/// </summary>
public sealed class DocumentLayout
{
    private readonly WpDocument doc;
    private readonly ITextMeasurer measurer;
    private readonly List<ParagraphLayout> paragraphs = [];
    private readonly List<PageLayout> pages = [];
    private bool dirtyPages = true;

    /// <summary>Raised after layout changed (the view should repaint and fix its scroll size).</summary>
    public event Action? LayoutChanged;

    /// <summary>Creates a layout for a document and lays it out.</summary>
    public DocumentLayout(WpDocument document, ITextMeasurer textMeasurer)
    {
        doc = document;
        measurer = textMeasurer;
        doc.Changed += OnChanged;
        Rebuild();
    }

    /// <summary>Gets the paragraphs.</summary>
    public IReadOnlyList<ParagraphLayout> Paragraphs => paragraphs;

    /// <summary>Gets the pages. Never empty.</summary>
    public IReadOnlyList<PageLayout> Pages
    {
        get
        {
            if (!dirtyPages) return pages;
            // Where a line lands decides how far from it a picture placed on the page is, which may move other lines.
            Paginate();
            for (var n = 0; n < 4 && PlaceOnPages(); n++) Paginate();
            return pages;
        }
    }

    /// <summary>Gets the width of one newspaper column (the whole text width when there is one column), in points.</summary>
    public double ColumnWidth => WidthOfColumn(doc.Page.Columns);

    /// <summary>Gets whether the number of columns changes within the document.</summary>
    public bool ColumnsChange => paragraphs.Any(p => p.Columns != Math.Clamp(doc.Page.Columns, 1, 6));

    // The width of the newspaper column a table starting here is in.
    private double TableColumnWidth(ParagraphLayout? previous, int start)
    {
        var (count, own) = ColumnsAfter(previous?.EndColumns ?? doc.Page.Columns, previous?.EndColumnSettings, start, doc.Count, true);
        return WidthOfColumn(count, own, previous?.EndColumn ?? 0);
    }

    // The paragraph's floating picture or text box, when it leaves at least an inch beside it; text takes the wider side.
    private FloatArea? FloatFor(int start, double width, TextState startState, List<FloatingObject> floats)
    {
        const double gap = 9, narrowest = 72;
        if (FootBand(start, width, floats)) return null;
        for (var j = start; j < doc.Count; j++)
        {
            var e = doc[j];
            if (e.EndsParagraph || e.Kind == CodeKind.HardPage) break;
            var (side, w, h) = (e.Value, 0.0, 0.0);
            Atom? box = null;
            if (e.Kind == CodeKind.TextBox && e.Data is TextBoxData { Floating: true } text)
            {
                var state = startState.Clone();
                for (var k = start; k < j; k++) state.Apply(doc[k]);
                box = BoxAtom(j, text, width, 0, state);
                (side, w, h) = (1 + Math.Clamp(e.Value, 0, 2), box.BoxWidth, box.PictureHeight);
            }
            else if (e.Kind == CodeKind.Picture && e.Data is PictureData picture) (w, h) = (picture.Width, picture.Height);
            if (side is < 1 or > 3 || w <= 0 || h <= 0 || e.Data is not IFloating item) continue;
            var x = (side == 1 ? 0 : side == 3 ? width - w : (width - w) / 2) + item.FloatOffset;
            x = Math.Clamp(x, 0, Math.Max(0, width - w));
            var before = x - gap;
            var after = width - (x + w) - gap;
            if (w > width || Math.Max(before, after) < narrowest) return null;
            var (drop, takesRoom) = item.PageTop is null ? (Math.Max(0, item.FloatDrop), true) : placed.TryGetValue(item, out var known) ? known : (0, false);
            floats.Add(new FloatingObject(item, x, w, h, drop, takesRoom, box));
            if (h + drop <= 0.5) return null;   // wholly above
            return before >= after ? new FloatArea(0, before, h + drop, Math.Max(0, drop)) : new FloatArea(width - after, width, h + drop, Math.Max(0, drop));
        }

        return null;
    }

    // Pictures placed low on the page that together leave no room for text beside them, such as a map next to a list:
    // the text of their page ends above them.
    private bool FootBand(int start, double width, List<FloatingObject> floats)
    {
        var found = new List<FloatingObject>();
        for (var j = start; j < doc.Count; j++)
        {
            var e = doc[j];
            if (e.EndsParagraph || e.Kind == CodeKind.HardPage) break;
            if (e.Kind != CodeKind.Picture || e.Value is < 1 or > 3 || e.Data is not PictureData { PageTop: { } top, Width: > 0, Height: > 0 } picture) continue;
            if (top < doc.Page.TextHeight * 36) return false;
            var x = (e.Value == 1 ? 0 : e.Value == 3 ? width - picture.Width : (width - picture.Width) / 2) + picture.FloatOffset;
            found.Add(new FloatingObject(picture, Math.Clamp(x, 0, Math.Max(0, width - picture.Width)), picture.Width, picture.Height, 0, false) { Band = top });
        }

        if (found.Count < 2 || found.Sum(f => f.Width) < width - 72) return false;
        floats.AddRange(found);
        return true;
    }

    // A text box as wide as asked for, or as there is room.
    private Atom BoxAtom(int at, TextBoxData data, double room, int alignment, TextState state)
    {
        var width = Math.Clamp(data.Width * 72, 36, Math.Max(36, room));
        var font = FontOf(state);
        var lines = WrapText(data.Text, width - 2 * Atom.BoxPad, font);
        return new Atom
        {
            Start = at, Count = 1, Kind = AtomKind.Box, Font = font, State = state.Clone(), Width = room, BoxWidth = width, BoxOffset = alignment == 2 ? room - width : alignment == 1 ? (room - width) / 2 : 0,
            BoxLines = lines, PictureHeight = lines.Count * font.Size * 1.2 + 2 * Atom.BoxPad,
        };
    }

    // How far from their lines objects placed on the page are, and whether they need room below the line.
    private readonly Dictionary<IFloating, (double Drop, bool TakesRoom)> placed = new(ReferenceEqualityComparer.Instance);

    // Moves the objects that have a place on the page to it. Returns whether any moved.
    private bool PlaceOnPages()
    {
        var moved = new List<int>();
        var room = doc.Page.TextHeight * 72;
        foreach (var page in pages)
            foreach (var line in page.Lines)
                foreach (var f in line.Floats)
                {
                    if (f.Band is not null || f.Item.PageTop is not { } top || (placed.TryGetValue(f.Item, out var known) && known.TakesRoom)) continue;
                    top = Math.Max(0, Math.Min(top, room - f.Height));
                    var drop = top - line.Top;
                    // Text above has been set at full width: the picture may only reach up over empty lines.
                    var covers = drop < 0 && page.Lines.Any(l => l.BlockX == line.BlockX && l.Top < line.Top && l.Top + l.Height > top + 1 && (l.Floats.Count > 0 || l.Atoms.Any(a => a.Kind is not (AtomKind.Gap or AtomKind.Space))));
                    if (covers) drop = 0;
                    if (Math.Abs(drop - f.Drop) < 0.5 && !covers) continue;
                    placed[f.Item] = (drop, covers);
                    moved.Add(ParagraphAt(0, line.Start));
                }

        foreach (var at in moved)
            for (var k = at; k < paragraphs.Count; k++)
            {
                paragraphs[k] = LayoutParagraph(paragraphs[k].Start, paragraphs[k].StartState, k > 0 ? paragraphs[k - 1] : null);
                if (k + 1 < paragraphs.Count && paragraphs[k + 1].StartFloat == paragraphs[k].EndFloat) break;
            }

        return moved.Count > 0;
    }

    /// <summary>Gets the index of the picture or text box at a point of a page's text area (in points), or -1.</summary>
    public int ObjectAt(int page, double x, double y)
    {
        if (page < 0 || page >= Pages.Count) return -1;
        foreach (var line in Pages[page].Lines)
        {
            foreach (var f in line.Floats)
                if (x >= line.BlockX + f.X && x <= line.BlockX + f.X + f.Width && y >= line.Top + f.Drop && y <= line.Top + f.Drop + f.Height)
                    for (var i = line.Start; i < doc.Count; i++)
                        if (ReferenceEquals(doc[i].Data, f.Item)) return i;
            foreach (var a in line.Atoms)
                if (a.Kind == AtomKind.Picture && x >= line.Left + a.X && x <= line.Left + a.X + a.Width && y <= line.Top + line.Baseline && y >= line.Top + line.Baseline - a.PictureHeight) return a.Start;
                else if (a.Kind == AtomKind.Box && x >= line.Left + a.X + a.BoxOffset && x <= line.Left + a.X + a.BoxOffset + a.BoxWidth && y <= line.Top + line.Baseline && y >= line.Top + line.Baseline - a.PictureHeight) return a.Start;
        }

        return -1;
    }

    private static bool IsFloating(Element e, List<FloatingObject> floats, ParagraphLayout p)
        => e.Data is IFloating item && (floats.Any(f => ReferenceEquals(f.Item, item)) || p.Lines.Any(l => l.Floats.Any(f => ReferenceEquals(f.Item, item))));

    // Where each column starts and how wide it is, in points from the left margin.
    private (double X, double Width)[] ColumnBoxes(int columns, ColumnSettings? own)
    {
        var n = Math.Clamp(columns, 1, 6);
        var boxes = new (double X, double Width)[n];
        if (own is not null && own.Widths.Count == n && own.Gaps.Count == n - 1)
        {
            var x = 0.0;
            for (var c = 0; c < n; c++)
            {
                boxes[c] = (x, Math.Max(36, own.Widths[c] * 72));
                x += boxes[c].Width + (c < n - 1 ? own.Gaps[c] * 72 : 0);
            }

            return boxes;
        }

        var gap = Math.Clamp(doc.Page.ColumnGap, 0, 2) * 72;
        var width = Math.Max(36, (doc.Page.TextWidth * 72 - gap * (n - 1)) / n);
        for (var c = 0; c < n; c++) boxes[c] = (c * (width + gap), width);
        return boxes;
    }

    private double WidthOfColumn(int columns, ColumnSettings? own = null, int column = 0)
        => ColumnBoxes(columns, own)[Math.Clamp(column, 0, Math.Clamp(columns, 1, 6) - 1)].Width;

    // The columns after the [Columns] codes from one index up to another; "leading" stops at the first thing seen.
    private (int Count, ColumnSettings? Own) ColumnsAfter(int columns, ColumnSettings? own, int from, int to, bool leading)
    {
        for (var j = from; j < to && j < doc.Count; j++)
        {
            var e = doc[j];
            if (e.Kind == CodeKind.Columns) (columns, own) = (Math.Clamp(e.Value, 1, 6), e.Data as ColumnSettings);
            else if (leading && (e.IsChar || e.EndsParagraph || e.Kind is CodeKind.HardPage or CodeKind.TableStart or CodeKind.Picture or CodeKind.Equation or CodeKind.FormField or CodeKind.TextBox)) break;
        }

        return (columns, own);
    }

    /// <summary>Lays everything out again (after a page setup or font change).</summary>
    public void Rebuild()
    {
        paragraphs.Clear();
        placed.Clear();
        var state = new TextState(doc.InitialFontName, doc.InitialFontSize);
        var at = 0;
        ParagraphLayout? prev = null;
        do
        {
            var p = LayoutParagraph(at, state, prev);
            paragraphs.Add(p);
            prev = p;
            state = p.EndState;
            at += p.Count;
        }
        while (at < doc.Count);
        if (doc.Count > 0 && ParagraphEndsWithBreak(paragraphs[^1])) paragraphs.Add(LayoutParagraph(doc.Count, state, paragraphs[^1]));
        dirtyPages = true;
        LayoutChanged?.Invoke();
    }

    private bool ParagraphEndsWithBreak(ParagraphLayout p) => p.Count > 0 && doc[p.Start + p.Count - 1].Kind is CodeKind.HardReturn or CodeKind.HardPage or CodeKind.ColumnBreak or CodeKind.Cell;

    private void OnChanged(DocumentChange c)
    {
        // Find the first paragraph touched, drop it and every paragraph the change reached, then lay them out again.
        var first = ParagraphAt(Math.Min(c.Index, Math.Max(0, doc.Count - 1)), c.Index);
        if (first < 0) { Rebuild(); return; }
        var delta = c.Inserted - c.Removed;
        var oldEnd = c.Index + c.Removed;                 // end of the change in old coordinates
        var last = first;
        while (last < paragraphs.Count - 1 && paragraphs[last].Start + paragraphs[last].Count <= oldEnd) last++;
        // The paragraph that held the old end of the change may also be the last one.
        var oldStartOfNext = last + 1 < paragraphs.Count ? paragraphs[last + 1].Start : -1;
        paragraphs.RemoveRange(first, last - first + 1);

        // Everything after the removed paragraphs just moved.
        for (var i = first; i < paragraphs.Count; i++) ShiftParagraph(paragraphs[i], delta);

        var state = first > 0 ? paragraphs[first - 1].EndState : new TextState(doc.InitialFontName, doc.InitialFontSize);
        var at = first > 0 ? paragraphs[first - 1].Start + paragraphs[first - 1].Count : 0;
        var insertAt = first;
        var stop = oldStartOfNext >= 0 ? oldStartOfNext + delta : doc.Count;
        while (at < doc.Count)
        {
            var p = LayoutParagraph(at, state, insertAt > 0 ? paragraphs[insertAt - 1] : null);
            paragraphs.Insert(insertAt++, p);
            at += p.Count;
            state = p.EndState;
            // Old paragraphs this one swallowed (a removed [HRt] joins two) are stale.
            while (insertAt < paragraphs.Count && paragraphs[insertAt].Start < at) paragraphs.RemoveAt(insertAt);
            if (at >= stop)
            {
                // Resynchronised with the old layout once we land on an old paragraph start with the same starting format.
                if (insertAt < paragraphs.Count && paragraphs[insertAt].Start == at)
                {
                    if (SameState(paragraphs[insertAt].StartState, state) && paragraphs[insertAt].StartColumns == p.EndColumns && ReferenceEquals(paragraphs[insertAt].StartColumnSettings, p.EndColumnSettings) && paragraphs[insertAt].StartColumn == p.EndColumn && Equals(paragraphs[insertAt].StartFloat, p.EndFloat) && ReferenceEquals(paragraphs[insertAt].StartTabs, p.EndTabs) && paragraphs[insertAt].StartMargins == p.EndMargins && SameTable(paragraphs[insertAt], ContextFor(at, p))) break;
                    paragraphs.RemoveAt(insertAt);   // the format changed under it: lay it out again too
                    continue;
                }
            }
        }

        if (paragraphs.Count == 0 || (doc.Count > 0 && ParagraphEndsWithBreak(paragraphs[^1]) && paragraphs[^1].Start + paragraphs[^1].Count == doc.Count))
        {
            paragraphs.Add(LayoutParagraph(doc.Count, paragraphs.Count > 0 ? paragraphs[^1].EndState : new TextState(doc.InitialFontName, doc.InitialFontSize), paragraphs.Count > 0 ? paragraphs[^1] : null));
        }

        dirtyPages = true;
        LayoutChanged?.Invoke();
    }

    private static void ShiftParagraph(ParagraphLayout p, int delta)
    {
        if (delta == 0) return;
        if (p.TableStart >= 0) p.TableStart += delta;
        p.Start += delta;
        foreach (var l in p.Lines)
        {
            l.Start += delta;
            l.End += delta;
            foreach (var a in l.Atoms) ShiftAtom(a, delta);
        }
    }

    private static void ShiftAtom(Atom a, int delta) => AtomStart(a, delta);

    // Atom.Start is init-only for tidy construction; shifting goes through reflection-free replacement of the field.
    private static void AtomStart(Atom a, int delta) => a.Shift += delta;

    private static bool SameState(TextState a, TextState b)
        => a.Attributes == b.Attributes && a.FontName == b.FontName && a.FontSize == b.FontSize && a.Color == b.Color
           && a.Justification == b.Justification && a.LineSpacing == b.LineSpacing;

    // The paragraph holding element index i; for an index at the very end, the last paragraph.
    private int ParagraphAt(int i, int exact)
    {
        if (paragraphs.Count == 0) return -1;
        var lo = 0;
        var hi = paragraphs.Count - 1;
        while (lo < hi)
        {
            var mid = (lo + hi + 1) / 2;
            if (paragraphs[mid].Start <= exact) lo = mid; else hi = mid - 1;
        }

        return lo;
    }

    // ---- laying out one paragraph ----------------------------------------------------------------------------------

    /// <summary>The horizontal room kept between a table cell's edge and its text, each side, in points.</summary>
    public const double CellPad = 4;

    // Above and below a row's text. Small: WordPerfect's tables are tight, and forms made to fill one page rely on it.
    private const double RowPad = 0.25;

    private static bool SameTable(ParagraphLayout old, ParagraphLayout ctx)
        => old.TableStart == ctx.TableStart && old.TableCols == ctx.TableCols && old.TableRows == ctx.TableRows && old.Cell == ctx.Cell
           // Its widths, borders, joins and fill reach every cell.
           && ReferenceEquals(old.TableDef, ctx.TableDef) && old.TableBorders == ctx.TableBorders;

    // Works out which table cell a paragraph starting at `start` is in, from the paragraph before it. Returned as an empty ParagraphLayout carrying the context.
    // A table's column widths in points, shrunk to fit the text width; null when the table has none of its own.
    private static double[]? ColumnWidthsOf(Element start, int cols, double room)
    {
        if (start.TableWidths is not { } inches || inches.Length != cols || inches.Any(w => w <= 0)) return null;
        var points = inches.Select(w => w * 72).ToArray();
        var total = points.Sum();
        if (total > room) points = [.. points.Select(w => w * room / total)];
        return points;
    }

    // The width in points of a table cell, counting the columns a joined cell spans.
    // A cell joined down the rows whose lines are still being placed: where it starts, its last row and where the next line goes.
    private sealed class JoinedCell(int column0, int cell, int lastRow, Queue<Line> lines)
    {
        public int Column0 { get; } = column0;
        public int Cell { get; } = cell;
        public int LastRow { get; } = lastRow;
        public Queue<Line> Lines { get; } = lines;
        public List<Line> Placed { get; } = [];
        public PageLayout? Page { get; set; }
        public int Column { get; set; }
        public double Y { get; set; }
    }

    private static double SpanWidth(ParagraphLayout p, int cell, double textWidth)
    {
        var col = cell % p.TableCols;
        var span = Math.Max(1, p.TableDef?.SpanOf(cell) ?? 1);
        var total = 0.0;
        for (var k = col; k < Math.Min(p.TableCols, col + span); k++) total += p.TableWidths?[k] ?? textWidth / p.TableCols;
        return total;
    }

    private ParagraphLayout ContextFor(int start, ParagraphLayout? prev)
    {
        var ctx = new ParagraphLayout();
        // A table starts with its start code; codes that are not text may stand in front of it in the same paragraph (a file's own codes).
        var at = start;
        while (at < doc.Count && doc[at].Kind != CodeKind.TableStart && !doc[at].IsChar && !doc[at].EndsParagraph) at++;
        if (at < doc.Count && doc[at].Kind == CodeKind.TableStart)
        {
            ctx.TableStart = at;
            ctx.TableCols = Math.Max(1, doc[at].Value);
            ctx.TableRows = Math.Max(1, doc[at].TableRows);
            ctx.TableWidths = ColumnWidthsOf(doc[at], ctx.TableCols, TableColumnWidth(prev, start));
            ctx.TableBorders = doc[at].TableBorderStyle;
            ctx.TableDef = doc[at].Data as TableData;
            ctx.Cell = 0;
        }
        else if (prev is { TableStart: >= 0 })
        {
            var next = prev.EndsCell ? prev.Cell + 1 : prev.Cell;
            if (next < prev.TableCols * prev.TableRows)
            {
                ctx.TableStart = prev.TableStart;
                ctx.TableCols = prev.TableCols;
                ctx.TableRows = prev.TableRows;
                ctx.TableWidths = prev.TableWidths;
                ctx.TableBorders = prev.TableBorders;
                ctx.TableDef = prev.TableDef;
                ctx.Cell = next;
            }
        }

        return ctx;
    }

    private ParagraphLayout LayoutParagraph(int start, TextState startState, ParagraphLayout? previous)
    {
        var p = new ParagraphLayout { Start = start, StartState = startState.Clone() };
        var context = ContextFor(start, previous);
        p.TableStart = context.TableStart;
        p.TableCols = context.TableCols;
        p.TableRows = context.TableRows;
        p.TableWidths = context.TableWidths;
        p.TableBorders = context.TableBorders;
        p.TableDef = context.TableDef;
        p.Cell = context.Cell;
        var state = startState.Clone();
        p.StartColumns = previous?.EndColumns ?? Math.Clamp(doc.Page.Columns, 1, 6);
        p.StartColumnSettings = previous?.EndColumnSettings;
        p.StartColumn = previous?.EndColumn ?? 0;
        (p.Columns, p.ColumnSettings) = ColumnsAfter(p.StartColumns, p.StartColumnSettings, start, doc.Count, true);
        // A new definition starts again at the first column.
        var columnAt = p.Columns == p.StartColumns && ReferenceEquals(p.ColumnSettings, p.StartColumnSettings) ? p.StartColumn : 0;
        var width = WidthOfColumn(p.Columns, p.ColumnSettings, columnAt);
        var avail = p.TableStart >= 0 ? Math.Max(18, SpanWidth(p, p.Cell, width) - 2 * CellPad) : width;

        // A floating picture narrows the lines beside it, here and in the paragraphs after until its height has passed.
        var fullWidth = avail;
        var floats = new List<FloatingObject>();
        p.StartFloat = previous?.EndFloat;
        // A picture at the left stays beside the text when the columns change; room measured at the right does not.
        var area = p.TableStart < 0 && previous is not null && !previous.PageBreakAfter && (previous.Columns == p.Columns || p.StartFloat is { Left: > 0 }) ? p.StartFloat : null;
        if (p.TableStart < 0 && area is null) area = FloatFor(start, fullWidth, startState, floats);
        // A line keeps clear of the picture as soon as it would reach down to it.
        bool Beside()
        {
            if (area is not { } next) return false;
            if (next.Skip <= 0) return true;
            var (ascent, descent) = measurer.Metrics(FontOf(state));
            return next.Skip < (ascent + descent) * state.LineSpacing - 0.5;
        }

        var beside = Beside();
        if (beside && area is { Left: <= 0 }) avail = area.Width;
        var cleared = 0.0;   // how far the line's text was moved right to clear a picture at the left
        p.StartTabs = previous?.EndTabs;
        var tabSet = p.StartTabs;
        var tabs = Math.Clamp(tabSet?.Interval ?? doc.Page.TabInterval, 0.1, 4) * 72;
        (double At, TabKind Kind) NextTab(double at) => tabSet is { } own ? PageSetup.NextTab(at, own.Interval, own.Stops) : PageSetup.NextTab(at, doc.Page.TabInterval, doc.Page.TabStops);
        double NextStop(double at) => NextTab(at).At;
        // A tab to a centre, right or decimal stop: the text after it is moved into place once all of it is on the line.
        (int Gap, double Stop, TabKind Kind)? openTab = null;
        var i = start;
        // Margins changed partway through the document indent everything from there; a table keeps its own place.
        p.StartMargins = previous?.EndMargins ?? default;
        var margins = p.StartMargins;
        var indent = p.TableStart >= 0 ? 0 : margins.Left;
        var rightIndent = p.TableStart >= 0 ? 0 : margins.Right;

        var line = NewLine(start, state, p);
        var x = indent;                               // current x on the line, from the line's left edge
        var pending = new List<Atom>();               // atoms of the word being built (no break allowed inside)
        var pendingWidth = 0.0;
        var lineWidth = 0.0;
        var firstLineLayout = true;

        void CloseTab()
        {
            if (openTab is not { } tab) return;
            openTab = null;
            var gap = line.Atoms[tab.Gap];
            var last = line.Atoms.Count - 1;
            while (last > tab.Gap && line.Atoms[last].Kind == AtomKind.Space) last--;
            var before = line.Atoms[last].X + line.Atoms[last].Width - gap.X;   // nothing when nothing follows the tab
            if (tab.Kind == TabKind.Center) before /= 2;
            else if (tab.Kind == TabKind.DecimalPoint)
                for (var k = tab.Gap + 1; k <= last; k++)
                {
                    var a = line.Atoms[k];
                    if (a.Kind != AtomKind.Word || a.Text.IndexOf('.', StringComparison.Ordinal) is not (>= 0 and var dot)) continue;
                    before = a.X + measurer.Width(a.Text[..dot], a.Font) - gap.X;
                    break;
                }

            var shift = Math.Max(0, tab.Stop - before - gap.X);
            for (var k = tab.Gap + 1; k < line.Atoms.Count; k++) line.Atoms[k].X += shift;
            gap.Width = shift;
            x += shift;
            lineWidth = x - indent;
        }

        void Flush(bool force, bool endsParagraph, int endIndex, bool lastLine = false)
        {
            CloseTab();
            line.End = endIndex;
            line.EndsParagraph = endsParagraph;
            var pushed = line.Atoms.Any(a => a.Pushes is not null);
            Finish(line, avail - indent - rightIndent - cleared, endsParagraph || lastLine || pushed, state);
            if (pushed) Push(line, indent, avail - rightIndent);
            if (floats.Count > 0) { line.Floats = [.. floats]; floats.Clear(); }
            p.Lines.Add(line);
            if (area is null) return;
            cleared = 0;
            area = area with { Remaining = area.Remaining - line.Height, Skip = Math.Max(0, area.Skip - line.Height) };
            if (area.Remaining <= 0.5) area = null;
            beside = Beside();
            avail = beside && area is { Left: <= 0 } ? area.Width : fullWidth;
        }

        void StartNext(int at)
        {
            line = NewLine(at, state, p);
            firstLineLayout = false;
            x = indent;
            lineWidth = 0;
            line.Offset = 0;
        }

        // Indents and tab stops are measured from the margin beside a picture at the left too: text only moves over as
        // far as it must to clear the picture.
        void ClearPicture()
        {
            if (beside && area is { Left: > 0 } && x < area.Left && pending.Any(a => a.Kind != AtomKind.Gap) && line.Atoms.All(a => a.Kind is AtomKind.Gap or AtomKind.Space))
            {
                cleared = area.Left - x;
                x = area.Left;
            }
        }

        // Places the word being built, on a new line when it does not fit on this one.
        void CommitPending()
        {
            ClearPicture();
            if (pending.Count > 0 && x + pendingWidth - indent > avail - indent - rightIndent + 0.001 && line.Atoms.Count > 0)
            {
                Flush(false, false, pending[0].Start);
                StartNext(pending[0].Start);
                ClearPicture();
            }

            foreach (var a in pending)
            {
                a.X = x;
                x += a.Width;
                line.Atoms.Add(a);
            }

            lineWidth = x - indent;
            pending.Clear();
            pendingWidth = 0;
        }

        x = 0;
        var wordStart = -1;
        var wordText = new System.Text.StringBuilder();
        var wordState = state.Clone();
        var spaceStart = -1;
        var spaceCount = 0;
        var spaceState = state.Clone();

        void EndWord(int endIndex)
        {
            if (wordStart < 0) return;
            var font = FontOf(wordState);
            var text = wordText.ToString();
            var a = new Atom
            {
                Start = wordStart, Count = endIndex - wordStart, Kind = AtomKind.Word, Text = text, Font = font, State = wordState,
                Width = measurer.Width(text, font), BaselineShift = ShiftOf(wordState),
            };
            pending.Add(a);
            pendingWidth += a.Width;
            wordStart = -1;
            wordText.Clear();
        }

        void EndSpace(int endIndex)
        {
            if (spaceStart < 0) return;
            // A word ends at a space: it wraps if it does not fit, then the spaces hang after it.
            var font = FontOf(spaceState);
            var text = new string(' ', spaceCount);
            var width = measurer.Width(text, font);
            CommitPending();
            line.Atoms.Add(new Atom
            {
                Start = spaceStart, Count = endIndex - spaceStart, Kind = AtomKind.Space, Text = text, Font = font, State = spaceState,
                X = x, Width = width,
            });
            x += width;
            lineWidth = x - indent;
            spaceStart = -1;
            spaceCount = 0;
        }

        void CloseTokens(int at) { EndWord(at); EndSpace(at); }

        // A hyphen or dash between two letters is a place to break the line.
        bool BreaksAfterHyphen(int from, int next)
            => from >= 0 && wordText.Length >= 2 && wordText[^1] is '-' or '\u2010' or '\u2013' or '\u2014'
                && char.IsLetter(wordText[^2]) && next is > 0 and < 0xD800 && char.IsLetter((char)next);

        var ended = false;
        while (i < doc.Count && !ended)
        {
            var e = doc[i];
            switch (e.Kind)
            {
                case CodeKind.Char when e.Value == ' ':
                    EndWord(i);
                    if (spaceStart < 0) { spaceStart = i; spaceState = state.Clone(); }
                    spaceCount++;
                    break;
                case CodeKind.Char:
                    if (spaceStart >= 0) EndSpace(i);
                    if (BreaksAfterHyphen(wordStart, e.Value))
                    {
                        EndWord(i);
                        CommitPending();
                    }

                    if (wordStart >= 0 && !SameDrawState(wordState, state)) EndWord(i);
                    if (wordStart < 0) { wordStart = i; wordState = state.Clone(); }
                    wordText.Append(char.ConvertFromUtf32(e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? e.Value : 0xFFFD));
                    break;
                case CodeKind.ParaNumber:
                {
                    // The number sits at its level's indent; the text and wrapped lines start at the next stop after it.
                    CloseTokens(i);
                    CommitPending();
                    var level = Math.Clamp(e.Value, 1, Outline.MaxLevel);
                    var startX = Math.Max(x, (level - 1) * tabs);
                    var font = FontOf(state);
                    if (startX > x) line.Atoms.Add(new Atom { Start = i, Count = 0, Kind = AtomKind.Gap, Font = font, State = state.Clone(), X = x, Width = startX - x });
                    var labelWidth = measurer.Width("VIII.", font);
                    line.Atoms.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.Word, Text = Outline.Label(level, 1), Font = font, State = state.Clone(), X = startX, Width = labelWidth });
                    var after = (Math.Floor((startX + labelWidth - 0.001) / tabs) + 1) * tabs;
                    if (after > avail - rightIndent) after = Math.Max(startX + labelWidth, avail - rightIndent);
                    line.Atoms.Add(new Atom { Start = i + 1, Count = 0, Kind = AtomKind.Gap, Font = font, State = state.Clone(), X = startX + labelWidth, Width = after - startX - labelWidth });
                    indent = after;
                    x = after;
                    lineWidth = x - indent;
                    i++;
                    continue;
                }
                case CodeKind.Picture or CodeKind.TextBox when IsFloating(e, floats, p):
                {
                    // Drawn beside the text from the paragraph's first line; here it only keeps its place for the caret.
                    CloseTokens(i);
                    CommitPending();
                    line.Atoms.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.Gap, Font = FontOf(state), State = state.Clone(), X = x, Width = 0 });
                    break;
                }
                case CodeKind.TextBox:
                {
                    // A text box has a line to itself: bordered, with its text wrapped to the box's width.
                    EndWord(i);
                    if (spaceStart >= 0) EndSpace(i);
                    CloseTokens(i);
                    CommitPending();
                    if (line.Atoms.Count > 0) { Flush(false, false, i); StartNext(i); }
                    var room = Math.Max(36, avail - indent - rightIndent);
                    var box = BoxAtom(i, e.Data as TextBoxData ?? new TextBoxData("", 2), room, e.Value, state);
                    pending.Add(box);
                    pendingWidth += box.Width;
                    CommitPending();
                    i++;
                    Flush(false, false, i);
                    StartNext(i);
                    continue;
                }
                case CodeKind.Picture or CodeKind.HorizontalLine:
                {
                    EndWord(i);
                    if (spaceStart >= 0) EndSpace(i);
                    var room = Math.Max(18, avail - indent - rightIndent);
                    Atom a;
                    if (e.Kind == CodeKind.HorizontalLine)
                        a = new Atom { Start = i, Count = 1, Kind = AtomKind.Rule, Font = FontOf(state), State = state.Clone(), Width = room, PictureHeight = 6 };
                    else
                    {
                        var pic = e.Data as PictureData;
                        var w = pic?.Width ?? 0;
                        var h = pic?.Height ?? 0;
                        if (w > room && w > 0) { h *= room / w; w = room; }
                        a = new Atom { Start = i, Count = 1, Kind = AtomKind.Picture, Font = FontOf(state), State = state.Clone(), Width = w, PictureHeight = h, Picture = pic };
                    }

                    if (e.Kind == CodeKind.HorizontalLine)
                    {
                        // A rule has a line to itself.
                        CloseTokens(i);
                        CommitPending();
                        if (line.Atoms.Count > 0) { Flush(false, false, i); StartNext(i); }
                        pending.Add(a);
                        pendingWidth += a.Width;
                        CommitPending();
                        i++;
                        Flush(false, false, i);
                        StartNext(i);
                        continue;
                    }

                    pending.Add(a);
                    pendingWidth += a.Width;
                    i++;
                    continue;
                }
                case CodeKind.Equation when e.Data is EquationData data:
                {
                    EndWord(i);
                    if (spaceStart >= 0) EndSpace(i);
                    var room = Math.Max(18, avail - indent - rightIndent);
                    var font = FontOf(state);
                    var box = EquationLayout.Create(data, font with { Italic = false }, measurer);
                    if (box.Width > room) box = EquationLayout.Create(data, font with { Italic = false, Size = font.Size * room / box.Width * 0.99 }, measurer);
                    pending.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.Equation, Font = font, State = state.Clone(), Width = box.Width, PictureHeight = box.Ascent + (data.Display ? EquationRoom * font.Size : 0), Equation = box });
                    pendingWidth += box.Width;
                    i++;
                    continue;
                }
                case CodeKind.FormField when e.Data is FormFieldData data:
                {
                    EndWord(i);
                    if (spaceStart >= 0) EndSpace(i);
                    var font = FontOf(state);
                    var box = FormFieldBox.Create(data, font.Size, avail - indent - rightIndent, measurer);
                    pending.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.FormField, Font = font, State = state.Clone(), Width = box.Width, PictureHeight = box.Ascent + 1, Field = box });
                    pendingWidth += box.Width;
                    i++;
                    continue;
                }
                case CodeKind.Footnote:
                {
                    // The reference is a superscript number, a word of its own. Pagination renumbers it.
                    EndWord(i);
                    if (spaceStart >= 0) EndSpace(i);
                    var refState = state.Clone();
                    refState.Apply(new Element(CodeKind.AttrOn, Attr.Superscript));
                    wordStart = i;
                    wordState = refState;
                    wordText.Append('1');
                    EndWord(i + 1);
                    i++;
                    continue;
                }
                case CodeKind.SoftReturn:
                    // A soft return was a space the formatter turned into a line break: treat it as a space.
                    EndWord(i);
                    if (spaceStart < 0) { spaceStart = i; spaceState = state.Clone(); }
                    spaceCount++;
                    break;
                case CodeKind.Tab:
                case CodeKind.Indent:
                case CodeKind.IndentBoth:
                {
                    CloseTokens(i);
                    CommitPending();
                    CloseTab();
                    // Tab stops are counted from the margin in force.
                    var from = p.TableStart >= 0 ? 0 : margins.Left;
                    var (next, kind) = NextTab(x - from);
                    next += from;
                    if (e.Kind == CodeKind.Tab && kind != TabKind.Left)
                    {
                        line.Atoms.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.Gap, Font = FontOf(state), State = state.Clone(), X = x, Width = 0 });
                        openTab = (line.Atoms.Count - 1, Math.Min(next, avail - rightIndent), kind);
                        lineWidth = x - indent;
                        break;
                    }

                    if (e.Kind != CodeKind.Tab)
                    {
                        indent = next;
                        if (e.Kind == CodeKind.IndentBoth) rightIndent = tabs;
                    }

                    if (next > avail - rightIndent) next = Math.Max(x, avail - rightIndent);
                    line.Atoms.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.Gap, Font = FontOf(state), State = state.Clone(), X = x, Width = next - x });
                    x = next;
                    lineWidth = x - indent;
                    break;
                }
                case CodeKind.Center:
                case CodeKind.FlushRight:
                    CloseTokens(i);
                    CommitPending();
                    CloseTab();
                    line.Atoms.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.Gap, Font = FontOf(state), State = state.Clone(), X = x, Width = 0, Pushes = e.Kind });
                    break;
                case CodeKind.BackTab:
                {
                    CloseTokens(i);
                    CommitPending();
                    CloseTab();
                    // Back to the stop before this one; from the margin, out into it.
                    var back = 0.0;
                    if (x <= 0.001) back = Math.Max(x - tabs, -doc.Page.Left * 72);
                    else for (var stop = NextStop(0); stop < x - 0.001; stop = NextStop(stop)) back = stop;
                    x = back;
                    line.Atoms.Add(new Atom { Start = i, Count = 1, Kind = AtomKind.Gap, Font = FontOf(state), State = state.Clone(), X = x, Width = 0 });
                    lineWidth = x - indent;
                    break;
                }
                case CodeKind.Margins when e.Data is MarginChange change && p.TableStart < 0:
                {
                    var now = (Left: change.Left is { } l ? (l - doc.Page.Left) * 72 : margins.Left, Right: change.Right is { } r ? (r - doc.Page.Right) * 72 : margins.Right);
                    var atStart = line.Atoms.Count == 0 && pending.Count == 0 && wordStart < 0 && spaceStart < 0;
                    indent += now.Left - margins.Left;
                    rightIndent += now.Right - margins.Right;
                    if (atStart) x = indent;
                    margins = now;
                    break;
                }
                case CodeKind.TabSet when e.Data is TabSettings changed:
                    tabSet = changed;
                    tabs = Math.Clamp(changed.Interval, 0.1, 4) * 72;
                    break;
                case CodeKind.HardReturn:
                case CodeKind.HardPage:
                case CodeKind.ColumnBreak:
                case CodeKind.Cell:
                    CloseTokens(i);
                    CommitPending();
                    i++;
                    p.PageBreakAfter = e.Kind == CodeKind.HardPage;
                    p.ColumnBreakAfter = e.Kind == CodeKind.ColumnBreak;
                    p.EndsCell = e.Kind == CodeKind.Cell;
                    Flush(true, true, i);
                    ended = true;
                    continue;
            }

            if (e.Kind is not (CodeKind.Char or CodeKind.SoftReturn or CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth
                or CodeKind.Center or CodeKind.FlushRight or CodeKind.BackTab))
            {
                // A code: it ends nothing visible, but a style change splits atoms, and spaces keep their own style.
                if (e.Kind is CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.Font or CodeKind.FontSize or CodeKind.Color)
                {
                    EndWord(i);
                    if (spaceStart >= 0) EndSpace(i);
                }

                state.Apply(e);
            }

            i++;
            // Wrap a word that is wider than the line by itself.
            if (wordStart >= 0 && lineWidthWithWord() > avail - indent - rightIndent + 0.001 && line.Atoms.Count == 0 && pending.Count == 0 && wordText.Length > 1)
                BreakLongWord();
        }

        if (!ended)
        {
            CloseTokens(i);
            CommitPending();
            Flush(true, false, i, lastLine: true);
        }

        p.Count = i - start;
        p.EndState = state;
        p.EndTabs = tabSet;
        p.EndMargins = margins;
        p.EndFloat = area;
        (p.EndColumns, p.EndColumnSettings) = ColumnsAfter(p.StartColumns, p.StartColumnSettings, start, i, false);
        // Only unequal columns care which one the text is in.
        p.EndColumn = p.EndColumnSettings is null ? 0 : p.ColumnBreakAfter ? (columnAt + 1) % p.EndColumns : ReferenceEquals(p.EndColumnSettings, p.ColumnSettings) ? columnAt : 0;
        if (p.Lines.Count == 0) { }
        _ = firstLineLayout;
        return p;

        double lineWidthWithWord() => x - indent + measurer.Width(wordText.ToString(), FontOf(wordState));

        void BreakLongWord()
        {
            // Split the word at the character where it stops fitting.
            var text = wordText.ToString();
            var font = FontOf(wordState);
            var room = avail - indent - rightIndent - (x - indent);
            var n = 1;
            while (n < text.Length && measurer.Width(text[..(n + 1)], font) <= room) n++;
            if (n >= text.Length) return;
            var head = text[..n];
            var count = CountElements(wordStart, head.Length);
            var a = new Atom
            {
                Start = wordStart, Count = count, Kind = AtomKind.Word, Text = head, Font = font, State = wordState,
                Width = measurer.Width(head, font), BaselineShift = ShiftOf(wordState), X = x,
            };
            line.Atoms.Add(a);
            x += a.Width;
            Flush(false, false, wordStart + count);
            StartNext(wordStart + count);
            wordStart += count;
            wordText.Remove(0, head.Length);
        }
    }

    private int CountElements(int from, int utf16Length)
    {
        var n = 0;
        var len = 0;
        while (len < utf16Length && from + n < doc.Count)
        {
            var v = doc[from + n].Value;
            len += v > 0xFFFF ? 2 : 1;
            n++;
        }

        return n;
    }

    private Line NewLine(int start, TextState state, ParagraphLayout p) => new() { Start = start, StartState = state.Clone(), Paragraph = paragraphs.Count };

    private static bool SameDrawState(TextState a, TextState b)
        => a.Attributes == b.Attributes && a.FontName == b.FontName && a.FontSize == b.FontSize && a.Color == b.Color;

    private static FontSpec FontOf(TextState s) => new(s.FontName, s.EffectiveSize, s.Has(Attr.Bold), s.Has(Attr.Italic));

    private static double ShiftOf(TextState s) => s.Has(Attr.Superscript) ? -s.FontSize * 0.35 : s.Has(Attr.Subscript) ? s.FontSize * 0.15 : 0;

    // Sets the height, baseline and justification offset of a finished line.
    private void Finish(Line line, double avail, bool endsParagraph, TextState endState)
    {
        double asc = 0, desc = 0;
        void Take(FontSpec f)
        {
            var (a, d) = measurer.Metrics(f);
            asc = Math.Max(asc, a);
            desc = Math.Max(desc, d);
        }

        foreach (var a in line.Atoms) Take(a.Font);
        if (line.Atoms.Count == 0) Take(FontOf(endState));
        var spacing = Math.Max(0.5, endState.LineSpacing);
        // Single spacing is the font's own line height, as word processors have it.
        line.Height = (asc + desc) * spacing;
        line.Baseline = asc * spacing;
        line.Baseline = Math.Min(line.Baseline, line.Height - desc);
        if (doc.Page.PleadingLines > 0 && Math.Abs(spacing - PleadingSpacing) < PleadingSpacing * 0.02)
        {
            // Text spaced for pleading paper stands beside the numbers whatever its size, and rounding does not add up down the page.
            var pitch = PleadingPitch;
            line.Height = Math.Max(1, Math.Ceiling((asc + desc) / pitch - 0.001)) * pitch;
            line.Baseline = Math.Max(asc, line.Height - pitch + PleadingBaseline);
        }

        var tallest = 0.0;
        foreach (var a in line.Atoms) tallest = Math.Max(tallest, a.PictureHeight);
        if (tallest > 0)
        {
            // A picture stands on the baseline: the line grows to hold it and the text's descent below.
            line.Baseline = Math.Max(line.Baseline, tallest + 1);
            line.Height = Math.Max(line.Height, line.Baseline + desc * spacing);
            line.Height = Math.Max(line.Height, line.Baseline + line.Atoms.Max(a => a.Equation is { } q ? q.Descent + Math.Max(0, a.PictureHeight - q.Ascent) : a.Field?.Descent ?? 0) + 1);
        }

        // Trailing spaces hang: they do not count when aligning.
        var last = line.Atoms.Count - 1;
        while (last >= 0 && line.Atoms[last].Kind == AtomKind.Space) last--;
        var visibleEnd = last >= 0 ? line.Atoms[last].X + line.Atoms[last].Width : 0;
        var indent = line.Atoms.Count > 0 ? line.Atoms[0].X : 0;
        var startX = 0.0;
        var just = endState.Justification;
        var room = avail - (visibleEnd - indent);
        switch (just)
        {
            case Justification.Center: startX = Math.Max(0, room / 2); break;
            case Justification.Right: startX = Math.Max(0, room); break;
            case Justification.Full when !endsParagraph && room > 0:
            case Justification.FullAllLines when room > 0:
                Stretch(line, last, room);
                break;
        }

        line.Offset = startX;
    }

    // Moves the text after each [Center] or [Flsh Rgt] on a line, up to the next of them, to the middle or the right.
    private static void Push(Line line, double left, double right)
    {
        for (var m = 0; m < line.Atoms.Count; m++)
        {
            var marker = line.Atoms[m];
            if (marker.Pushes is not { } kind) continue;
            var end = m + 1;
            while (end < line.Atoms.Count && line.Atoms[end].Pushes is null) end++;
            var last = end - 1;
            while (last > m && line.Atoms[last].Kind == AtomKind.Space) last--;
            var width = last > m ? line.Atoms[last].X + line.Atoms[last].Width - marker.X : 0;
            var target = kind == CodeKind.FlushRight ? right - width : (left + right - width) / 2;
            var shift = Math.Max(0, target - marker.X);
            for (var k = m + 1; k < line.Atoms.Count; k++) line.Atoms[k].X += shift;
            marker.Width = shift;
        }

        line.Offset = 0;
    }

    private static void Stretch(Line line, int last, double room)
    {
        var gaps = 0;
        for (var i = 0; i < last; i++) if (line.Atoms[i].Kind == AtomKind.Space) gaps++;
        if (gaps == 0) return;
        var extra = room / gaps;
        var shift = 0.0;
        for (var i = 0; i <= last; i++)
        {
            var a = line.Atoms[i];
            a.X += shift;
            if (a.Kind == AtomKind.Space && i < last) { a.Width += extra; shift += extra; }
        }
    }

    // The space above and below a large equation, in ems.
    private const double EquationRoom = 0.2;

    private double PleadingPitch => doc.Page.TextHeight * 72 / Math.Clamp(doc.Page.PleadingLines, 1, 60);

    /// <summary>Gets the line spacing at which lines in the document's initial font stand beside the numbers of pleading paper.</summary>
    public double PleadingSpacing
    {
        get
        {
            var (asc, desc) = measurer.Metrics(new FontSpec(doc.InitialFontName, doc.InitialFontSize, false, false));
            return PleadingPitch / (asc + desc);
        }
    }

    // Where the baseline of the document's initial font is in a line of pleading paper.
    private double PleadingBaseline
    {
        get
        {
            var (asc, desc) = measurer.Metrics(new FontSpec(doc.InitialFontName, doc.InitialFontSize, false, false));
            return Math.Min(asc * PleadingPitch / (asc + desc), PleadingPitch - desc);
        }
    }

    /// <summary>Gets where the numbers and rules of pleading paper go, or null when the document is not on it.</summary>
    public PleadingPaper? Pleading()
    {
        if (doc.Page.PleadingLines <= 0) return null;
        const double gap = 6;   // between the text and a rule
        var font = new FontSpec(doc.InitialFontName, doc.InitialFontSize, false, false);
        var pitch = PleadingPitch;
        var baseline = doc.Page.Top * 72 + PleadingBaseline;
        var left = doc.Page.Left * 72;
        var numbers = new List<(string, double, double)>();
        for (var i = 1; i <= Math.Clamp(doc.Page.PleadingLines, 1, 60); i++)
        {
            var text = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            numbers.Add((text, Math.Max(2, left - gap - 3 - gap - measurer.Width(text, font)), baseline + (i - 1) * pitch));
        }

        return new PleadingPaper(numbers, [left - gap - 3, left - gap, (doc.Page.Width - doc.Page.Right) * 72 + gap], doc.Page.Height * 72, font);
    }

    // ---- pages -----------------------------------------------------------------------------------------------------

    // How tall the row of parallel columns starting at a paragraph is: its longest column.
    private double RowHeight(int from, int columns, ColumnSettings? own)
    {
        var (tallest, current, column) = (0.0, 0.0, 0);
        for (var k = from; k < paragraphs.Count && column < columns && paragraphs[k].ColumnSettings == own; k++)
        {
            current += paragraphs[k].Lines.Sum(l => l.Height);
            tallest = Math.Max(tallest, current);
            if (!paragraphs[k].ColumnBreakAfter) continue;
            column++;
            current = 0;
        }

        return tallest;
    }

    private void Paginate()
    {
        pages.Clear();
        // What is in force for the pages being filled: headers and footers, and how far the top and bottom margins have moved.
        var heads = new (bool Changed, HeaderFooter? Value)[4];
        var (topShift, bottomShift) = (0.0, 0.0);
        var changes = Enumerable.Range(0, doc.Count).Where(k => doc[k].Data is HeaderChange or MarginChange { Top: not null } or MarginChange { Bottom: not null }).ToList();
        var nextChange = 0;
        PageLayout NewPage()
        {
            var fresh = new PageLayout();
            heads.CopyTo(fresh.Heads, 0);
            Shift(fresh, pages.Count + 1);
            return fresh;
        }

        // How far the page's text area is moved: by margins changed, and by pictures in its header and footer.
        void Shift(PageLayout of, int number)
        {
            of.TopShift = topShift + (of.HeaderFor(number, doc.Page)?.PictureSize(doc.Page).Height ?? 0);
            of.BottomShift = bottomShift + (of.FooterFor(number, doc.Page)?.PictureSize(doc.Page).Height ?? 0);
        }

        var page = NewPage();
        pages.Add(page);

        // Takes the changes of codes before an index, as content is about to go on the page. On a page that has nothing yet
        // they are its own; otherwise a footer still changes, and the rest from the next page. Returns whether the top moved.
        bool Take(int before)
        {
            var empty = page.Lines.Count == 0 && page.TableRows.Count == 0;
            var was = page.TopShift;
            for (; nextChange < changes.Count && changes[nextChange] < before; nextChange++)
            {
                switch (doc[changes[nextChange]].Data)
                {
                    case HeaderChange h:
                        heads[h.Slot] = (true, h.Value);
                        if (empty || h.Slot >= 2) page.Heads[h.Slot] = heads[h.Slot];
                        break;
                    case MarginChange m:
                        if (m.Top is { } t) topShift = (t - doc.Page.Top) * 72;
                        if (m.Bottom is { } b) bottomShift = (b - doc.Page.Bottom) * 72;
                        break;
                }
            }

            if (empty) Shift(page, pages.IndexOf(page) + 1);
            return page.TopShift != was;
        }
        var avail = doc.Page.TextHeight * 72;
        var top = page.TopShift;
        var noteNumber = 0;
        var columns = Math.Clamp(doc.Page.Columns, 1, 6);
        ColumnSettings? own = null;
        var boxes = ColumnBoxes(columns, own);
        var column = 0;
        // Where the current run of columns starts on the page, and the lowest any of its columns has reached.
        var sectionTop = top;
        var sectionBottom = top;
        var endnotes = new List<int>();
        var outline = new Outline();
        var headers = new Dictionary<int, List<(List<(Line Line, double Top, double X)> Lines, double Height, TableRowBox Box)>>();
        var joined = new List<JoinedCell>();
        var outOfOrder = new HashSet<PageLayout>();
        // The open row of parallel columns: where it starts, and the furthest any of its columns has reached.
        (PageLayout Page, double Top)? rowStart = null;
        var (rowEndPage, rowEndTop) = (0, 0.0);
        void ReachedInRow()
        {
            var at = pages.IndexOf(page);
            if (at > rowEndPage || (at == rowEndPage && top > rowEndTop)) (rowEndPage, rowEndTop) = (at, top);
        }

        // Ends the row: what follows goes below the longest of its columns.
        void EndRow()
        {
            if (rowStart is null) return;
            ReachedInRow();
            (page, top) = (pages[rowEndPage], rowEndTop);
            sectionTop = sectionBottom = top;
            column = 0;
            rowStart = null;
        }
        for (var pi = 0; pi < paragraphs.Count; pi++)
        {
            var p = paragraphs[pi];
            if (p.Columns != columns || !ReferenceEquals(p.ColumnSettings, own))
            {
                // A new number of columns starts under everything above it.
                EndRow();
                sectionTop = top = Math.Max(sectionBottom, top);
                columns = p.Columns;
                own = p.ColumnSettings;
                boxes = ColumnBoxes(columns, own);
                column = 0;
            }

            if (p.TableStart >= 0)
            {
                // A table row is placed whole: its cells side by side, as tall as the tallest.
                var cols = p.TableCols;
                var row = p.Cell / cols;
                var rowParas = new List<ParagraphLayout> { p };
                while (pi + 1 < paragraphs.Count && paragraphs[pi + 1].TableStart == p.TableStart && paragraphs[pi + 1].Cell / cols == row) rowParas.Add(paragraphs[++pi]);
                var cw = boxes[column].Width / cols;
                var widths = p.TableWidths;
                var xs = new double[cols];
                for (var c = 0; c < cols; c++) xs[c] = widths is null ? c * cw : widths.Take(c).Sum();
                var cells = Enumerable.Range(0, cols).Select(_ => new List<Line>()).ToArray();
                foreach (var rp in rowParas)
                {
                    var covered = p.TableDef?.IsCovered(rp.Cell) ?? false;
                    var empty = rp.Count <= 1;
                    foreach (var l in rp.Lines) l.Covered = covered && empty;
                    cells[rp.Cell % cols].AddRange(rp.Lines);
                }

                var def = p.TableDef;
                // The lines of a cell joined down the rows are shared out among its rows as they come.
                if (row == 0) joined.Clear();
                for (var c = 0; c < cols; c++)
                {
                    if ((def?.RowSpanOf(row * cols + c) ?? 1) < 2) continue;
                    joined.Add(new JoinedCell(c, row * cols + c, Math.Min(p.TableRows, row + def!.RowSpanOf(row * cols + c)) - 1, new Queue<Line>(cells[c])));
                    cells[c] = [];
                }

                var rowHeight = cells.Max(c => c.Sum(l => l.Height)) + 2 * RowPad;
                // The last row of a joined cell is as tall as what is left of its text.
                double Height(bool moved)
                {
                    var height = rowHeight;
                    foreach (var j in joined.Where(j => j.LastRow <= row && j.Lines.Count > 0))
                    {
                        var start = !moved && j.Page == page && j.Column == column ? j.Y : top + RowPad;
                        height = Math.Max(height, start + j.Lines.Sum(l => l.Height) + RowPad - top);
                    }

                    return height;
                }
                var rowNotes = new List<List<NoteEntry>>();
                // Notes are counted with the row their cell starts in.
                foreach (var l in cells.SelectMany(c => c).Concat(joined.Where(j => j.Cell / cols == row).SelectMany(j => j.Lines)).ToList())
                {
                    NumberEndnotes(l, endnotes);
                    NumberParagraphs(l, outline);
                    rowNotes.AddRange(NotesOn(l, noteNumber + rowNotes.Count));
                }
                var rowNoteHeight = rowNotes.Sum(n => n.Sum(x => x.Height)) + (page.FootnoteLines.Count == 0 && rowNotes.Count > 0 ? NoteSeparator : 0);
                if (top + Height(false) + page.FootnoteHeight + page.Reserved + page.BottomShift + rowNoteHeight > avail + 0.001 && (page.Lines.Count > 0 || column > 0))
                {
                    // A joined cell that carries on is closed off where it leaves the page.
                    var open = joined.Any(j => j.Cell / cols < row);
                    if (open && page.TableRows.Count > 0) page.TableRows[^1] = page.TableRows[^1] with { JoinedBelow = null };
                    if (column + 1 < columns)
                    {
                        column++;
                        sectionBottom = Math.Max(sectionBottom, top);
                        top = sectionTop;
                    }
                    else
                    {
                        page = NewPage();
                        pages.Add(page);
                        column = 0;
                        top = sectionTop = sectionBottom = page.TopShift;
                        rowNoteHeight = rowNotes.Sum(n => n.Count) * NoteLineHeight + (rowNotes.Count > 0 ? NoteSeparator : 0);
                    }

                    if (p.TableDef is { HeaderRows: > 0 } hd && row >= hd.HeaderRows && headers.TryGetValue(p.TableStart, out var repeat) && repeat.Count == hd.HeaderRows)
                    {
                        foreach (var (hlines, hheight, hbox) in repeat)
                        {
                            foreach (var (hl, relTop, relX) in hlines)
                            {
                                var copy = hl.Copy();
                                copy.Top = top + relTop;
                                copy.BlockX = boxes[column].X + relX;
                                copy.Page = pages.Count - 1;
                                page.RepeatedLines.Add(copy);
                            }

                            page.TableRows.Add(hbox with { Top = top, X = boxes[column].X });
                            top += hheight;
                        }
                    }
                }

                foreach (var n in rowNotes) AddNotes(page, n);
                page.FootnoteHeight += rowNoteHeight;
                noteNumber += rowNotes.Count;
                rowHeight = Height(false);
                if (nextChange < changes.Count && Take(rowParas[^1].Start + rowParas[^1].Count) && page.TableRows.Count == 0) top = sectionTop = sectionBottom = page.TopShift;
                var placedLines = new List<Line>();
                void Place(Line l, int c, double y)
                {
                    l.Top = y;
                    l.BlockX = boxes[column].X + xs[c] + CellPad;
                    l.BlockWidth = SpanWidth(p, row * cols + c, boxes[column].Width) - 2 * CellPad;
                    l.Page = pages.Count - 1;
                    (l.AreaTop, l.AreaBottom) = (top, top + rowHeight);
                    page.Lines.Add(l);
                    placedLines.Add(l);
                }

                var carried = false;
                foreach (var j in joined)
                {
                    var same = j.Page == page && j.Column == column;
                    carried |= j.Page is not null && !same;
                    var y = same ? j.Y : top + RowPad;
                    if (!same) j.Placed.Clear();
                    while (j.Lines.Count > 0 && (j.LastRow <= row || y + j.Lines.Peek().Height <= top + rowHeight - RowPad + 0.001))
                    {
                        var l = j.Lines.Dequeue();
                        Place(l, j.Column0, y);
                        // Its width is the joined cell's, wherever down the cell the line is.
                        l.BlockWidth = SpanWidth(p, j.Cell, boxes[column].Width) - 2 * CellPad;
                        if (j.Placed.Count > 0) l.AreaTop = j.Placed[0].AreaTop;
                        j.Placed.Add(l);
                        y += l.Height;
                    }

                    foreach (var l in j.Placed) l.AreaBottom = top + rowHeight;

                    (j.Page, j.Column, j.Y) = (page, column, y);
                }

                if (joined.Count > 0) outOfOrder.Add(page);
                joined.RemoveAll(j => j.LastRow <= row);
                for (var c = 0; c < cols; c++)
                {
                    var y = top + RowPad;
                    foreach (var l in cells[c])
                    {
                        Place(l, c, y);
                        y += l.Height;
                    }
                }

                var box = new TableRowBox(top, rowHeight, boxes[column].X, cw, cols)
                {
                    ColumnWidths = widths,
                    Borders = p.TableBorders,
                    FirstRow = row == 0,
                    LastRow = row == p.TableRows - 1,
                    Spans = def?.Spans is null ? null : Enumerable.Range(0, cols).Select(c => def.SpanOf(row * cols + c)).ToArray(),
                    Fill = def?.Fill is null ? null : Enumerable.Range(0, cols).Select(c => def.FillOf(def.LeadOf(row * cols + c, cols))).ToArray(),
                    JoinedAbove = def?.RowSpans is null || carried ? null : Enumerable.Range(0, cols).Select(c => def.RowSpanOf(row * cols + c) == 0).ToArray(),
                    JoinedBelow = def?.RowSpans is null || row + 1 >= p.TableRows ? null : Enumerable.Range(0, cols).Select(c => def.RowSpanOf((row + 1) * cols + c) == 0).ToArray(),
                };
                page.TableRows.Add(box);
                if (def is { HeaderRows: > 0 } && row < def.HeaderRows)
                {
                    // Remember a header row, to repeat it where the table carries on on another page.
                    if (!headers.TryGetValue(p.TableStart, out var saved)) headers[p.TableStart] = saved = [];
                    if (saved.Count <= row)
                        saved.Add((placedLines.Select(l => (l, l.Top - top, l.BlockX - boxes[column].X)).ToList(), rowHeight, box));
                }
                top += rowHeight;
                continue;
            }

            var parallel = columns > 1 && own?.Parallel == true;
            if (parallel && rowStart is null)
            {
                // A row that would be cut by the foot of the page starts on the next one, if it fits there.
                var height = RowHeight(pi, columns, own);
                if (top > page.TopShift && top + height + page.FootnoteHeight + page.Reserved + page.BottomShift > avail + 0.001 && height <= avail)
                {
                    page = NewPage();
                    pages.Add(page);
                    top = sectionTop = sectionBottom = page.TopShift;
                }

                rowStart = (page, top);
                (rowEndPage, rowEndTop) = (pages.IndexOf(page), top);
            }

            foreach (var line in p.Lines)
            {
                NumberEndnotes(line, endnotes);
                NumberParagraphs(line, outline);
                var notes = NotesOn(line, noteNumber);
                var noteHeight = notes.Sum(n => n.Sum(x => x.Height)) + (page.FootnoteLines.Count == 0 && notes.Count > 0 ? NoteSeparator : 0);
                var needed = line.Floats.Where(f => f.TakesRoom).Select(f => f.Drop + f.Height).Append(line.Height).Max();
                // Where a band of pictures at the foot of the page starts, when this line has one.
                var band = line.Floats.Where(f => f.Band is not null).Select(f => Math.Clamp(f.Band!.Value, 0, Math.Max(0, avail - f.Height))).DefaultIfEmpty(-1).Min();
                var overlaps = band >= 0 && (top > band + 0.5 || page.Reserved > 0);
                if ((overlaps || top + needed + page.FootnoteHeight + (band >= 0 ? 0 : page.Reserved) + page.BottomShift + noteHeight > avail + 0.001) && (page.Lines.Count > 0 || column > 0))
                {
                    if (!parallel && column + 1 < columns && (top > page.TopShift || page.Lines.Count > 0))
                    {
                        column++;
                        sectionBottom = Math.Max(sectionBottom, top);
                        top = sectionTop;
                    }
                    else
                    {
                        // A tall parallel column carries on in its own place, on the page another column may already have made.
                        var next = parallel ? pages.IndexOf(page) + 1 : pages.Count;
                        if (next == pages.Count) pages.Add(NewPage());
                        page = pages[next];
                        if (!parallel) column = 0;
                        top = sectionTop = sectionBottom = page.TopShift;
                        noteHeight = notes.Sum(n => n.Sum(x => x.Height)) + (notes.Count > 0 ? NoteSeparator : 0);
                    }
                }

                foreach (var n in notes) AddNotes(page, n);
                page.FootnoteHeight += noteHeight;
                noteNumber += notes.Count;
                if (nextChange < changes.Count && Take(line.End)) top = sectionTop = sectionBottom = page.TopShift;
                line.Top = top;
                line.BlockX = boxes[column].X;
                line.BlockWidth = boxes[column].Width;
                line.Page = parallel ? pages.IndexOf(page) : pages.Count - 1;
                line.AreaBottom = 0;
                page.Lines.Add(line);
                if (band >= 0)
                {
                    page.Reserved = Math.Max(page.Reserved, avail - band);
                    line.Floats = [.. line.Floats.Select(f => f.Band is null ? f : f with { Drop = band - top })];
                }
                top += line.Height;
            }

            // In parallel columns a break goes back to where the row started, one column on; after the last, the row ends.
            if (p.ColumnBreakAfter && parallel)
            {
                ReachedInRow();
                if (column + 1 < columns && rowStart is { } start)
                {
                    column++;
                    (page, top) = start;
                    for (var k = pages.IndexOf(page); k < pages.Count; k++) outOfOrder.Add(pages[k]);
                }
                else EndRow();
            }
            // With one column there is no next column: a column break is just the end of the paragraph.
            else if (p.ColumnBreakAfter && column + 1 < columns)
            {
                column++;
                sectionBottom = Math.Max(sectionBottom, top);
                top = sectionTop;
            }
            // A break in the last column goes to the next page, unless the columns end here anyway.
            else if (p.PageBreakAfter || (p.ColumnBreakAfter && columns > 1 && (pi + 1 >= paragraphs.Count || paragraphs[pi + 1].Columns == columns)))
            {
                page = NewPage();
                pages.Add(page);
                column = 0;
                top = sectionTop = sectionBottom = page.TopShift;
            }
        }

        EndRow();
        if (endnotes.Count > 0)
        {
            var lines = new List<NoteEntry> { new("Endnotes", null, NoteLineHeight) };
            for (var n = 0; n < endnotes.Count; n++) lines.AddRange(Entries(doc[endnotes[n]], ToRoman(n + 1) + "."));
            var last = pages[^1];
            var y = 0.0;
            foreach (var l in last.Lines) y = Math.Max(y, l.Top + l.Height);
            foreach (var r in last.TableRows) y = Math.Max(y, r.Top + r.Height);
            if (last.Lines.Count > 0) y += 12;
            foreach (var (text, block, height) in lines)
            {
                if (y + height + last.FootnoteHeight + last.Reserved + last.BottomShift > avail + 0.001 && (last.EndnoteLines.Count > 0 || last.Lines.Count > 0))
                {
                    last = NewPage();
                    pages.Add(last);
                    y = last.TopShift;
                }

                last.EndnoteLines.Add(new EndnoteLine(text, y, block));
                y += height;
            }
        }

        // The text of a joined cell is placed row by row; put it back in the document's order, which moving about counts on.
        foreach (var shared in outOfOrder)
        {
            var ordered = shared.Lines.OrderBy(l => l.Start).ToList();
            shared.Lines.Clear();
            shared.Lines.AddRange(ordered);
        }

        // A trailing empty page created by a page break after the last line stays: that is where the caret goes.
        dirtyPages = false;
    }

    /// <summary>The height of one line of footnote text, in points.</summary>
    public const double NoteLineHeight = 11;

    /// <summary>The height reserved above the first footnote of a page for the separator rule, in points.</summary>
    public const double NoteSeparator = 10;

    /// <summary>The font footnotes are set in.</summary>
    public static readonly FontSpec NoteFont = new("Times New Roman", 9, false, false);

    // A wrapped line of a note, or a whole formatted one.
    private readonly record struct NoteEntry(string Text, PageLayout? Block, double Height);

    private static void AddNotes(PageLayout page, List<NoteEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.Block is { } block) page.FootnoteBlocks[page.FootnoteLines.Count] = block;
            page.FootnoteLines.Add(entry.Text);
        }
    }

    private List<NoteEntry> Entries(in Element note, string number)
    {
        if (note.Data is NoteData { Content: { } content } data)
        {
            var block = Formatted(content, number);
            return [new(number + " " + data.Text, block, block.ContentHeight)];
        }

        return [.. WrapNote(number + " " + note.NoteText, doc.Page.TextWidth * 72).Select(t => new NoteEntry(t, null, NoteLineHeight))];
    }

    // A formatted note is laid out as a small document: as wide as the text, too tall to break, and set in the notes' font.
    private PageLayout Formatted(IReadOnlyList<Element> content, string number)
    {
        var note = WpDocument.FromText("");
        note.InitialFontName = NoteFont.Name;
        note.InitialFontSize = NoteFont.Size;
        note.Page.Width = doc.Page.TextWidth;
        note.Page.Height = 1000;
        note.Page.Left = note.Page.Right = note.Page.Top = note.Page.Bottom = 0;
        note.Page.TabInterval = doc.Page.TabInterval;
        var codes = new List<Element>(content.Count + 8);
        // Its lines are as far apart as those of a plain note.
        var (ascent, descent) = measurer.Metrics(NoteFont);
        codes.Add(new Element(CodeKind.LineSpacing, (int)Math.Round(NoteLineHeight / (ascent + descent) * 100)));
        codes.AddRange((number + " ").Select(c => Element.Char(c)));
        // A table begins a paragraph, so the number has one to itself.
        if (content[0].Kind == CodeKind.TableStart) codes.Add(Element.HRt);
        codes.AddRange(content);
        note.Insert(0, codes);
        return new DocumentLayout(note, measurer).Pages[0];
    }

    // The footnotes referenced on a line, numbered from firstNumber + 1, each as its lines. Also renumbers the reference atoms.
    private List<List<NoteEntry>> NotesOn(Line line, int firstNumber)
    {
        var result = new List<List<NoteEntry>>();
        for (var i = line.Start; i < line.End && i < doc.Count; i++)
        {
            if (doc[i].Kind != CodeKind.Footnote || doc[i].Value == 1) continue;
            var number = firstNumber + result.Count + 1;
            foreach (var a in line.Atoms)
                if (a.Start == i && a.Kind == AtomKind.Word) a.Text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            result.Add(Entries(doc[i], number.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        return result;
    }

    // Works out the outline numbers of the paragraphs that start on this line and puts them on their atoms.
    private void NumberParagraphs(Line line, Outline outline)
    {
        for (var i = line.Start; i < line.End && i < doc.Count; i++)
        {
            if (doc[i].Kind != CodeKind.ParaNumber) continue;
            var label = outline.Next(doc[i].Value);
            foreach (var a in line.Atoms)
                if (a.Start == i && a.Kind == AtomKind.Word) a.Text = label;
        }
    }

    // Numbers the endnote references on a line i, ii, iii... in document order and collects where they are.
    private void NumberEndnotes(Line line, List<int> endnotes)
    {
        for (var i = line.Start; i < line.End && i < doc.Count; i++)
        {
            if (doc[i].Kind != CodeKind.Footnote || doc[i].Value != 1) continue;
            endnotes.Add(i);
            foreach (var a in line.Atoms)
                if (a.Start == i && a.Kind == AtomKind.Word) a.Text = ToRoman(endnotes.Count);
        }
    }

    private static string ToRoman(int n)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (value, symbol) in new[] { (1000, "m"), (900, "cm"), (500, "d"), (400, "cd"), (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i") })
            while (n >= value) { sb.Append(symbol); n -= value; }
        return sb.ToString();
    }

    private List<string> WrapNote(string text, double width) => WrapText(text, width, NoteFont);

    // Wraps text at a width; a line break in the text starts a new line.
    private List<string> WrapText(string text, double width, FontSpec font)
    {
        var all = new List<string>();
        foreach (var para in text.Split('\n')) all.AddRange(WrapOne(para, width, font));
        return all;
    }

    private List<string> WrapOne(string text, double width, FontSpec font)
    {
        var lines = new List<string>();
        var current = new System.Text.StringBuilder();
        foreach (var word in text.Replace('\n', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && measurer.Width(candidate, font) > width)
            {
                lines.Add(current.ToString());
                current.Clear().Append(word);
            }
            else
            {
                current.Clear().Append(candidate);
            }
        }

        lines.Add(current.ToString());
        return lines;
    }

    // ---- positions -------------------------------------------------------------------------------------------------

    /// <summary>Finds the line holding an element index. An index at the start of a wrapped line belongs to that line.</summary>
    public Line? LineAt(int index)
    {
        _ = Pages;
        if (paragraphs.Count == 0) return null;
        var pi = ParagraphAt(index, index);
        var p = paragraphs[pi];
        Line? found = null;
        foreach (var l in p.Lines)
        {
            if (index >= l.Start && (index < l.End || (index == l.End && l == p.Lines[^1] && !l.EndsParagraph))) { found = l; break; }
            found = l;
        }

        // The caret before a paragraph's ending [HRt] sits at the end of its last line, not at the start of the next.
        return found;
    }

    /// <summary>Gets the table cell an element index is in, or null when it is not in a table.</summary>
    public TableCell? CellAt(int index)
    {
        _ = Pages;
        if (paragraphs.Count == 0) return null;
        var p = paragraphs[ParagraphAt(Math.Clamp(index, 0, doc.Count), Math.Clamp(index, 0, doc.Count))];
        return p.TableStart < 0 ? null : new TableCell(p.TableStart, p.TableCols, p.TableRows, p.Cell);
    }

    /// <summary>Gets the index of the first element of a cell of a table, or -1 when the table has no such cell.</summary>
    public int CellStart(int tableStart, int cell)
    {
        foreach (var p in paragraphs)
            if (p.TableStart == tableStart && p.Cell == cell) return p.Start;
        return -1;
    }

    /// <summary>Gets the index just after the last element of a cell of a table (after its [Cell] code), or -1.</summary>
    public int CellEnd(int tableStart, int cell)
    {
        for (var i = paragraphs.Count - 1; i >= 0; i--)
        {
            var p = paragraphs[i];
            if (p.TableStart == tableStart && p.Cell == cell && p.EndsCell) return p.Start + p.Count;
        }

        return -1;
    }

    /// <summary>Gets where the caret goes for an element index.</summary>
    public Caret Locate(int index)
    {
        index = Math.Clamp(index, 0, doc.Count);
        var line = LineAt(index);
        if (line is null) return new Caret(index, 0, 0, 0, 12, null);
        var x = line.Left + CaretX(line, index);
        return new Caret(index, line.Page, x, line.Top, line.Height, line);
    }

    private double CaretX(Line line, int index)
    {
        if (line.Caret is null) BuildCaret(line);
        var k = Math.Clamp(index - line.Start, 0, line.Caret!.Length - 1);
        return line.Caret[k];
    }

    private void BuildCaret(Line line)
    {
        var n = line.End - line.Start;
        var xs = new double[n + 1];
        var lineX = line.Atoms.Count > 0 ? line.Atoms[0].X : 0;
        var cursor = lineX;
        var ai = 0;
        for (var k = 0; k <= n; k++)
        {
            var idx = line.Start + k;
            while (ai < line.Atoms.Count && idx >= line.Atoms[ai].Start + line.Atoms[ai].Count)
            {
                cursor = line.Atoms[ai].X + line.Atoms[ai].Width;
                ai++;
            }

            if (ai < line.Atoms.Count && idx >= line.Atoms[ai].Start)
            {
                var a = line.Atoms[ai];
                xs[k] = a.Kind == AtomKind.Word && idx > a.Start
                    ? a.X + measurer.Width(PrefixText(a, idx - a.Start), a.Font)
                    : a.Kind == AtomKind.Space && idx > a.Start ? a.X + a.Width * (idx - a.Start) / Math.Max(1, a.Count) : a.X;
            }
            else xs[k] = ai < line.Atoms.Count ? line.Atoms[ai].X : cursor;
        }

        line.Caret = xs;
    }

    private string PrefixText(Atom a, int elements)
    {
        var sb = new System.Text.StringBuilder();
        for (var k = 0; k < elements && a.Start + k < doc.Count; k++)
        {
            var e = doc[a.Start + k];
            if (e.IsChar) sb.Append(char.ConvertFromUtf32(e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? e.Value : 0xFFFD));
        }

        return sb.ToString();
    }

    /// <summary>Finds the element index nearest to a point (points from the page's text area) on a page.</summary>
    public int HitTest(int page, double x, double y)
    {
        var pgs = Pages;
        if (page < 0) return 0;
        if (page >= pgs.Count) return doc.Count;
        var lines = pgs[page].Lines.Where(l => !l.Covered).ToList();
        if (lines.Count == 0) return doc.Count == 0 ? 0 : (page > 0 ? LastIndexBefore(page) : 0);
        // In a table cell the point is that cell's, however far below its text.
        var inCell = lines.Where(l => l.AreaBottom > 0 && y >= l.AreaTop && y < l.AreaBottom && x >= l.BlockX - CellPad && x < l.BlockX + l.BlockWidth + CellPad).ToList();
        if (inCell.Count > 0) return IndexInLine(inCell.Find(l => y < l.Top + l.Height) ?? inCell[^1], x);
        // With several columns or table cells, only the lines of the block under x compete.
        static double Away(Line l, double px) => px < l.BlockX ? l.BlockX - px : px > l.BlockX + l.BlockWidth ? px - (l.BlockX + l.BlockWidth) : 0;
        var nearest = lines.Min(l => Away(l, x));
        var inBlock = lines.Where(l => Away(l, x) <= nearest + 0.5).ToList();
        var line = inBlock[^1];
        foreach (var l in inBlock)
        {
            if (y < l.Top + l.Height) { line = l; break; }
        }

        return IndexInLine(line, x);
    }

    private int LastIndexBefore(int page) => pages[page - 1].Lines.Count > 0 ? pages[page - 1].Lines[^1].End : doc.Count;

    private int IndexInLine(Line line, double x)
    {
        if (line.Caret is null) BuildCaret(line);
        var xs = line.Caret!;
        var limit = line.End - line.Start;
        // The caret may not go after the [HRt] that ends the paragraph; it goes before it.
        if (line.EndsParagraph) limit = Math.Max(0, limit - 1);
        var best = 0;
        var bestDist = double.MaxValue;
        for (var k = 0; k <= limit; k++)
        {
            var d = Math.Abs(line.Left + xs[k] - x);
            if (d < bestDist) { bestDist = d; best = k; }
        }

        return line.Start + best;
    }

    /// <summary>Gets the position of the line above or below the caret at the same x, or the same index if there is none.</summary>
    public int MoveVertical(int index, int lines, double? wantX = null)
    {
        var c = Locate(index);
        if (c.Line is null) return index;
        var pgs = Pages;
        var all = pgs.SelectMany(p => p.Lines).Where(l => !l.Covered || ReferenceEquals(l, c.Line)).ToList();
        var at = all.IndexOf(c.Line);
        var to = Math.Clamp(at + lines, 0, all.Count - 1);
        if (to == at) return lines < 0 ? 0 : (c.Line.EndsParagraph ? c.Line.End - 1 : c.Line.End);
        return IndexInLine(all[to], wantX ?? c.X);
    }

    /// <summary>Gets the first and last element index of the line holding <paramref name="index"/>, for Home and End.</summary>
    public (int Start, int End) LineBounds(int index)
    {
        var l = LineAt(index);
        if (l is null) return (0, 0);
        return (l.Start, l.EndsParagraph ? Math.Max(l.Start, l.End - 1) : l.End);
    }
}
