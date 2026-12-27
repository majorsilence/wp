using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Paper, margins and pleading paper.</summary>
internal sealed class PagePropertiesPage : PropertyPage
{
    internal static readonly (string Name, double Width, double Height)[] Papers =
    [
        ("Letter", 8.5, 11), ("Legal", 8.5, 14), ("A4", 8.27, 11.69), ("A5", 5.83, 8.27),
    ];

    private readonly ComboBox paper;
    private readonly TextBox left, right, top, bottom, lines;
    private readonly CheckBox pleading;
    private readonly Label status;

    public PagePropertiesPage(DocumentView view, PropertyHost host) : base(view, host)
    {
        paper = Choice("Paper", i => Host.Say("PaperSize", [Papers[i].Name]),
            "Letter (8.5 x 11 in)", "Legal (8.5 x 14 in)", "A4 (8.27 x 11.69 in)", "A5 (5.83 x 8.27 in)");
        left = MarginField("Left margin in inches", 0);
        right = MarginField("Right margin in inches", 1);
        top = MarginField("Top margin in inches", 2);
        bottom = MarginField("Bottom margin in inches", 3);
        status = Note("", 34);
        pleading = Check("Pleading paper", on => Host.Say("PleadingPaper", [on ? 28.0 : 0.0]));
        lines = Typed("Lines on the page", text =>
        {
            if (View.Document.Page.PleadingLines > 0 && TryNumber(text, out var n)) Host.Say("PleadingPaper", [(double)(int)Math.Clamp(n, 10, 60)]);
        });
        Buttons(false, ("Space the text to the numbers", () => Host.Say("SpaceToPleading", [])));
    }

    public override string Title => "Page";

    public override Control First => paper;

    internal ComboBox PaperBox => paper;

    internal TextBox LeftBox => left;

    internal TextBox TopBox => top;

    internal CheckBox PleadingBox => pleading;

    internal TextBox LinesBox => lines;

    internal string Status => status.Text;

    private TextBox MarginField(string label, int side) => Typed(label, text =>
    {
        var page = View.Document.Page;
        var all = new[] { page.Left, page.Right, page.Top, page.Bottom };
        if (!TryNumber(text, out var inches)) return;
        all[side] = inches;
        status.Text = Fits(page.Width, page.Height, all[0], all[1], all[2], all[3]) ? "" : "The margins leave no room for text.";
        if (status.Text.Length == 0) Host.Say("Margins", [all[0], all[1], all[2], all[3]]);
    });

    /// <summary>Gets whether margins leave at least an inch each way for text.</summary>
    internal static bool Fits(double width, double height, double left, double right, double top, double bottom)
        => Math.Min(Math.Min(left, right), Math.Min(top, bottom)) >= 0 && Math.Max(Math.Max(left, right), Math.Max(top, bottom)) <= 10
           && left + right <= width - 1 && top + bottom <= height - 1;

    protected override void Load()
    {
        var page = View.Document.Page;
        Set(paper, Array.FindIndex(Papers, p => Math.Abs(p.Width - page.Width) < 0.02 && Math.Abs(p.Height - page.Height) < 0.02));
        Set(left, Number(page.Left));
        Set(right, Number(page.Right));
        Set(top, Number(page.Top));
        Set(bottom, Number(page.Bottom));
        Set(pleading, page.PleadingLines > 0);
        Set(lines, page.PleadingLines > 0 ? Number(page.PleadingLines) : "");
    }
}

/// <summary>Newspaper columns.</summary>
internal sealed class ColumnPropertiesPage : PropertyPage
{
    private readonly ComboBox count;
    private readonly TextBox gap;

    public ColumnPropertiesPage(DocumentView view, PropertyHost host) : base(view, host)
    {
        count = Choice("Number of columns", i => Host.Say("Columns", [i + 1.0, View.Document.Page.ColumnGap]), "1", "2", "3", "4", "5", "6");
        gap = Typed("Space between them in inches", text =>
        {
            if (TryNumber(text, out var inches)) Host.Say("Columns", [(double)View.Document.Page.Columns, Math.Clamp(inches, 0, 2)]);
        });
    }

    public override string Title => "Columns";

    public override Control First => count;

    internal ComboBox CountBox => count;

    internal TextBox GapBox => gap;

    protected override void Load()
    {
        Set(count, Math.Clamp(View.Document.Page.Columns, 1, 6) - 1);
        Set(gap, Number(View.Document.Page.ColumnGap));
    }
}

/// <summary>Where the tab stops are.</summary>
internal sealed class TabPropertiesPage : PropertyPage
{
    private readonly TextBox interval;
    private readonly TextBox stops;

    public TabPropertiesPage(DocumentView view, PropertyHost host) : base(view, host)
    {
        interval = Typed("A tab stop every (inches)", text =>
        {
            if (TryNumber(text, out var inches)) Host.Say("TabStops", [Math.Clamp(inches, 0.1, 4), List(View.Document.Page.TabStops)]);
        });
        stops = Typed("Stops, such as 1, 2C, 4R, 5D", text => Host.Say("TabStops", [View.Document.Page.TabInterval, List(ParseStops(text))]));
    }

    public override string Title => "Tabs";

    public override Control First => interval;

    internal TextBox IntervalBox => interval;

    internal TextBox StopsBox => stops;

    private static string List(IEnumerable<TabStop> values) => string.Join(", ", values.Select(t => t.ToString()));

    /// <summary>
    /// Gets the stops typed in: positive numbers of inches, each with C, R or D after it for a centre, right or decimal stop,
    /// sorted, one to a place. Anything else is ignored.
    /// </summary>
    internal static List<TabStop> ParseStops(string text)
        => [.. text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => Majorsilence.WP.Document.TabStop.TryParse(t, out var stop) ? stop : new Majorsilence.WP.Document.TabStop(-1))
            .Where(t => t.At is > 0 and <= 30).DistinctBy(t => t.At).Order()];

    protected override void Load()
    {
        Set(interval, Number(View.Document.Page.TabInterval));
        Set(stops, List(View.Document.Page.TabStops));
    }
}
