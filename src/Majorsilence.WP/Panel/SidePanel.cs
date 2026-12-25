using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Automation;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP;

/// <summary>What the side panel can show.</summary>
internal enum PanelSection
{
    /// <summary>What is selected: text, a table, a picture or a text box.</summary>
    Properties,
    /// <summary>The named styles.</summary>
    Styles,
    /// <summary>Text and codes to find and replace.</summary>
    Find,
    /// <summary>Spelling, grammar, thesaurus and redaction.</summary>
    Review,
    /// <summary>Symbols to put in.</summary>
    Symbols,
}

/// <summary>The panel at the right of the page, which takes the place of dialogs that work on the text.</summary>
internal sealed class SidePanel : Control
{
    /// <summary>How wide the panel is.</summary>
    public const int PanelWidth = PanelPage.Inside + 2 * PanelPage.Edge;

    private const int Head = 44, TabsHeight = 32;
    private readonly Font title = new("Noto Sans", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly PageTabs tabs = new();
    private readonly DocumentView view;
    private readonly Dictionary<PanelSection, (string Tab, PanelPage Page)[]> sections;
    private readonly Dictionary<PanelSection, int> chosen = [];
    private PanelPage? page;
    private Palette palette = Palette.Light;
    private bool overClose;

    public SidePanel(DocumentView view, Action<string> run, Func<GrammarClient?> grammar, Action<RedactionOptions> saveRedacted, PropertyHost properties, Action<string> insertSymbol)
    {
        this.view = view;
        Width = PanelWidth;
        Visible = false;
        TabStop = false;
        AccessibleName = "Side panel";
        FindText = new FindTextPage(view);
        FindCodes = new FindCodesPage(view);
        Spelling = new SpellingPage(view, run);
        Grammar = new GrammarPage(view, grammar);
        Thesaurus = new ThesaurusPage(view);
        Redaction = new RedactionPage(view, run, saveRedacted);
        TextProperties = new TextPropertiesPage(view, properties);
        TableProperties = new TablePropertiesPage(view, properties);
        BoxProperties = new ObjectPropertiesPage(view, properties, true);
        PictureProperties = new ObjectPropertiesPage(view, properties, false);
        OtherProperties = new OtherPropertiesPage(view, properties);
        PageProperties = new PagePropertiesPage(view, properties);
        ColumnProperties = new ColumnPropertiesPage(view, properties);
        TabProperties = new TabPropertiesPage(view, properties);
        Styles = new StylesPage(view, properties.Say);
        Symbols = new SymbolsPage(view, insertSymbol);
        sections = new()
        {
            // The first four are for ordinary text and have their names to choose from. The others are shown, with no names,
            // for what is selected.
            [PanelSection.Properties] =
            [
                ("Text", TextProperties), ("Page", PageProperties), ("Columns", ColumnProperties), ("Tabs", TabProperties),
                ("Table", TableProperties), ("Text box", BoxProperties), ("Picture", PictureProperties), ("Other", OtherProperties),
            ],
            [PanelSection.Styles] = [("Styles", Styles)],
            [PanelSection.Symbols] = [("Symbols", Symbols)],
            [PanelSection.Find] = [("Text", FindText), ("Codes", FindCodes)],
            [PanelSection.Review] = [("Spelling", Spelling), ("Grammar", Grammar), ("Thesaurus", Thesaurus), ("Redact", Redaction)],
        };
        foreach (var p in Pages)
        {
            p.Visible = false;
            Controls.Add(p);
        }

        Controls.Add(tabs);
        tabs.Chosen += i => { Show(Section, i, false); tabs.Focus(); };
    }

    /// <summary>Raised when the panel is closed, or opened with another section.</summary>
    public event Action? Changed;

    /// <summary>Raised when the page should have the focus again.</summary>
    public event Action? LeaveRequested;

    public TextPropertiesPage TextProperties { get; }

    public PagePropertiesPage PageProperties { get; }

    public ColumnPropertiesPage ColumnProperties { get; }

    public TabPropertiesPage TabProperties { get; }

    public StylesPage Styles { get; }

    public SymbolsPage Symbols { get; }

    public TablePropertiesPage TableProperties { get; }

    public ObjectPropertiesPage BoxProperties { get; }

    public ObjectPropertiesPage PictureProperties { get; }

    public OtherPropertiesPage OtherProperties { get; }

    public FindTextPage FindText { get; }

    public FindCodesPage FindCodes { get; }

    public SpellingPage Spelling { get; }

    public GrammarPage Grammar { get; }

    public ThesaurusPage Thesaurus { get; }

    public RedactionPage Redaction { get; }

    /// <summary>Gets the section shown, or shown last.</summary>
    public PanelSection Section { get; private set; }

    /// <summary>Gets the page shown, or null while the panel is closed.</summary>
    public PanelPage? Page => Visible ? page : null;

    /// <summary>Gets the names of the pages of the section.</summary>
    public PageTabs Tabs => tabs;

    private IEnumerable<PanelPage> Pages => sections.Values.SelectMany(s => s).Select(s => s.Page);

    /// <summary>Gets where the button that closes the panel is.</summary>
    public Rectangle CloseBounds => new(Width - 36, 10, 24, 24);

    /// <summary>Opens a page.</summary>
    /// <param name="section">The section.</param>
    /// <param name="tab">The page in it, or null for the one shown last.</param>
    /// <param name="byCommand">Whether a command asked for this page.</param>
    public void Show(PanelSection section, int? tab, bool byCommand) => Show(section, tab, byCommand, true);

    private void Show(PanelSection section, int? tab, bool byCommand, bool focus)
    {
        var context = Fitting;
        var index = tab ?? (section == PanelSection.Properties && context != 0 ? context : chosen.GetValueOrDefault(section));
        Section = section;
        if (section != PanelSection.Properties || index < TextPages) chosen[section] = index;
        shownFor = context;
        var next = sections[section][index].Page;
        if (page != next) page?.Closed();
        page = next;
        AccessibleName = section + " panel";
        var names = sections[section].Select(s => s.Tab).Take(section == PanelSection.Properties ? TextPages : int.MaxValue).ToArray();
        named = names.Length > 1 && index < names.Length;
        tabs.Show(names, named ? index : 0);
        tabs.Visible = named;
        foreach (var p in Pages) p.Visible = p == next;
        Visible = true;
        Arrange();
        Invalidate();
        Changed?.Invoke();
        next.Opened(byCommand);
        if (focus) next.First.Focus();
    }

    private const int TextPages = 4;
    private int shownFor;
    private bool named;

    // Which page of Properties fits what is selected: 0 is ordinary text.
    private int Fitting => view.SelectedObject is >= 0 and var at
        ? view.Document[at].Kind switch { CodeKind.TextBox => 5, CodeKind.Picture => 6, _ => 7 }
        : view.TableFormat() is not null ? 4 : 0;

    private string Heading => page is PropertyPage properties ? properties.Title : Section.ToString();

    /// <summary>Gets the title at the top.</summary>
    internal string Title => Heading;

    /// <summary>Puts in what has been typed in Properties and not yet entered.</summary>
    public void CommitTyped()
    {
        if (Visible) (page as PropertyPage)?.CommitTyped();
    }

    /// <summary>Closes the panel and goes back to the page.</summary>
    public void Close()
    {
        if (!Visible) return;
        Visible = false;
        page?.Closed();
        Changed?.Invoke();
        LeaveRequested?.Invoke();
    }

    /// <summary>Puts the focus in the page that is open.</summary>
    public void FocusPage() => page?.First.Focus();

    public void DocumentShown()
    {
        if (Visible) page?.DocumentShown();
    }

    public void DocumentEdited(DocumentChange change)
    {
        if (!Visible) return;
        page?.DocumentEdited(change);
    }

    public void Sync()
    {
        if (!Visible) return;
        // A page chosen by name stays until something else is worked on.
        if (Section == PanelSection.Properties && Fitting != shownFor)
        {
            var focused = ContainsFocus;
            Show(Section, null, false, false);
            if (!focused) view.Focus();
            return;
        }

        page?.Sync();
    }

    // ---- keys --------------------------------------------------------------------------------------------------------

    /// <summary>Handles a key while the focus is in the panel. Returns whether it means something here.</summary>
    public bool HandleKey(Keys key)
    {
        var focused = Stops.FirstOrDefault(c => c.Focused);
        if (focused is ComboBox { DroppedDown: true }) return false;
        switch (key)
        {
            case Keys.Escape:
                LeaveRequested?.Invoke();
                return true;
            case Keys.Tab or (Keys.Tab | Keys.Shift):
                var stops = Stops.ToList();
                if (stops.Count == 0) return true;
                var at = focused is null ? -1 : stops.IndexOf(focused);
                stops[key == Keys.Tab ? (at + 1) % stops.Count : at <= 0 ? stops.Count - 1 : at - 1].Focus();
                return true;
            case Keys.Left or Keys.Right when focused == tabs:
                tabs.Step(key == Keys.Left ? -1 : 1);
                return true;
            case Keys.Up or Keys.Down when focused is StyleList styles:
                styles.Step(key == Keys.Up ? -1 : 1);
                return true;
            case Keys.Enter or (Keys.Enter | Keys.Shift) when focused is TextBox { Multiline: false } or ListBox or StyleList:
                return page!.PressEnter(focused, key != Keys.Enter);
            default:
                return false;
        }
    }

    // The controls the Tab key goes through, round and round: it does not leave the panel, Esc does.
    private IEnumerable<Control> Stops
        => page is null ? [] : new Control[] { tabs }.Where(t => t.Visible).Concat(page.Controls.Cast<Control>().Where(c => c is not Label && c.Enabled && c.Visible));

    // ---- look --------------------------------------------------------------------------------------------------------

    /// <summary>Gives the panel its colours.</summary>
    /// <param name="p">The colours.</param>
    /// <param name="own">Whether they differ from those of the rest of the window, so that the panel needs a theme of its own.</param>
    public void ApplyPalette(Palette p, bool own)
    {
        ThemeScope = own ? WindowTheme.Scope(p) : null;
        palette = p;
        BackColor = p.Bar;
        tabs.Palette = p;
        foreach (var each in Pages) each.ApplyPalette(p);
        Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Arrange();
    }

    private void Arrange()
    {
        if (tabs is null) return;   // the base class can size itself before the constructor is done
        tabs.SetBounds(PanelPage.Edge, Head, PanelPage.Inside, TabsHeight);
        var top = named ? Head + TabsHeight : Head;
        page?.SetBounds(1, top, Width - 1, Math.Max(0, Height - top));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var line = new Pen(palette.Line, 1);
        using var text = new SolidBrush(palette.Text);
        g.DrawLine(line, 0.5f, 0, 0.5f, Height);
        g.DrawRun(Heading, title, text, PanelPage.Edge, 27);
        var close = CloseBounds;
        if (overClose)
        {
            using var over = new SolidBrush(palette.Hover);
            g.FillRoundedRectangle(over, close.X, close.Y, close.Width, close.Height, 4);
        }

        Icons.Draw(g, "close", close.X + 6, close.Y + 6, 12, palette.Text);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Hover(CloseBounds.Contains(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Hover(false);
    }

    private void Hover(bool over)
    {
        if (over == overClose) return;
        overClose = over;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && CloseBounds.Contains(e.Location)) Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) title.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>The names of the pages of a section, with a line under the one shown.</summary>
internal sealed class PageTabs : Control, IAutomationStateProvider
{
    private Font font = new("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private Font bold = new("Noto Sans", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly List<Rectangle> places = [];
    private string[] names = [];
    private int selected;
    private Palette palette = Palette.Light;

    public PageTabs()
    {
        TabStop = true;
        AccessibleRole = AccessibleRole.PageTabList;
        AccessibleName = "Pages of the panel";
    }

    /// <summary>Raised with the page to show.</summary>
    public event Action<int>? Chosen;

    public IReadOnlyList<string> Names => names;

    public int SelectedPage => selected;

    string? IAutomationStateProvider.AutomationValue => selected < names.Length ? names[selected] : null;

    IReadOnlyDictionary<string, string> IAutomationStateProvider.AutomationState
        => new Dictionary<string, string> { ["pages"] = string.Join(", ", names) };

    public Palette Palette
    {
        get => palette;
        set
        {
            palette = value;
            BackColor = value.Bar;
            Invalidate();
        }
    }

    private void SetSize(float size)
    {
        if (font.Size == size) return;
        font.Dispose();
        bold.Dispose();
        font = new Font("Noto Sans", size, FontStyle.Regular, GraphicsUnit.Pixel);
        bold = new Font("Noto Sans", size, FontStyle.Bold, GraphicsUnit.Pixel);
    }

    public void Show(string[] pages, int shown)
    {
        (names, selected) = (pages, shown);
        places.Clear();
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        // As wide as the bold name, so that choosing one does not move the others. Where the font the system puts in
        // place of this one is wider, the names get smaller until they fit.
        int[] widths;
        var size = 13f;
        while (true)
        {
            SetSize(size);
            widths = [.. names.Select(n => (int)Math.Ceiling(g.MeasureRunWidth(n, bold)))];
            if (size <= 9f || widths.Sum() + 4 * (names.Length - 1) <= PanelPage.Inside) break;
            size -= 0.5f;
        }

        var gap = names.Length < 2 ? 0 : Math.Clamp((PanelPage.Inside - widths.Sum()) / (names.Length - 1), 4, 20);
        var x = 0;
        foreach (var width in widths)
        {
            places.Add(new Rectangle(x, 0, width, 30));
            x += width + gap;
        }

        Invalidate();
    }

    public Rectangle TabBounds(int tab) => places[tab];

    public void Step(int by) => Chosen?.Invoke((selected + by + names.Length) % names.Length);

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var line = new Pen(palette.Line, 1);
        using var accent = new SolidBrush(palette.Accent);
        using var text = new SolidBrush(palette.Text);
        g.DrawLine(line, 0, 30.5f, Width, 30.5f);
        for (var i = 0; i < places.Count; i++)
        {
            var r = places[i];
            g.DrawRun(names[i], i == selected ? bold : font, i == selected ? accent : text, r.X, 19);
            if (i == selected) g.FillRectangle(accent, r.X, 28, r.Width, 2);
        }

        if (!Focused || selected >= places.Count) return;
        using var ring = new Pen(palette.Accent, 1);
        var at = places[selected];
        g.DrawRoundedRectangle(ring, at.X + 0.5f, 2.5f, at.Width - 1, 22, 3);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && places.FindIndex(r => r.Contains(e.Location)) is >= 0 and var tab) Chosen?.Invoke(tab);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            font.Dispose();
            bold.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>The icons at the right edge of the window that open the panel.</summary>
internal sealed class PanelStrip : Control, IAutomationStateProvider
{
    private static readonly (PanelSection Section, string Icon, string Tip)[] Items = [(PanelSection.Properties, "props", "Properties of what is selected"), (PanelSection.Styles, "styles", "Styles"), (PanelSection.Find, "find", "Find and replace"), (PanelSection.Review, "review", "Review: spelling, grammar, thesaurus, redaction"), (PanelSection.Symbols, "symbols", "Symbols")];
    private readonly ToolTip tips = new();
    private Palette palette = Palette.Light;
    private PanelSection? open;
    private int hover = -1;

    public PanelStrip()
    {
        Width = 46;
        TabStop = false;
        AccessibleRole = AccessibleRole.ToolBar;
        AccessibleName = "Side panel";
    }

    /// <summary>Raised with the section whose icon was pressed.</summary>
    public event Action<PanelSection>? Pressed;

    /// <summary>Gets or sets the section that is open.</summary>
    public PanelSection? Open
    {
        get => open;
        set
        {
            open = value;
            Invalidate();
        }
    }

    public Palette Palette
    {
        get => palette;
        set
        {
            palette = value;
            BackColor = value.Bar;
            Invalidate();
        }
    }

    string? IAutomationStateProvider.AutomationValue => open?.ToString() ?? "closed";

    IReadOnlyDictionary<string, string> IAutomationStateProvider.AutomationState
        => new Dictionary<string, string> { ["sections"] = string.Join(", ", Items.Select(i => i.Section)) };

    public static Rectangle ButtonBounds(PanelSection section) => new(6, 8 + 40 * Array.FindIndex(Items, i => i.Section == section), 34, 34);

    private static int At(Point p) => Array.FindIndex(Items, i => ButtonBounds(i.Section).Contains(p));

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var line = new Pen(palette.Line, 1);
        using var soft = new SolidBrush(palette.AccentSoft);
        using var over = new SolidBrush(palette.Hover);
        g.DrawLine(line, 0.5f, 0, 0.5f, Height);
        for (var i = 0; i < Items.Length; i++)
        {
            var r = ButtonBounds(Items[i].Section);
            var on = open == Items[i].Section;
            if (on || i == hover) g.FillRoundedRectangle(on ? soft : over, r.X, r.Y, r.Width, r.Height, 5);
            Icons.Draw(g, Items[i].Icon, r.X + 8, r.Y + 8, 18, on ? palette.Accent : palette.Text);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Hover(At(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Hover(-1);
    }

    private void Hover(int at)
    {
        if (at == hover) return;
        hover = at;
        tips.SetToolTip(this, at < 0 ? "" : Items[at].Tip);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && At(e.Location) is >= 0 and var at) Pressed?.Invoke(Items[at].Section);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }
}
