namespace Majorsilence.WP.Document;

/// <summary>A header or footer: plain text that repeats on every page, drawn in the top or bottom margin.</summary>
/// <param name="Text">The text; lines are separated by <c>\n</c> and <see cref="HeaderFooter.PageNumber"/> stands for the page number.</param>
/// <param name="Alignment">Where the text sits between the margins.</param>
public sealed record HeaderFooter(string Text, Justification Alignment = Justification.Center)
{
    /// <summary>The character that stands for the page number inside <see cref="Text"/> (a private-use code point).</summary>
    public const char PageNumber = '\uE000';

    /// <summary>Gets a picture in the header or footer, or null. Unlike the text, it takes room from the body: a header's
    /// pushes the text down, a footer's ends it higher.</summary>
    public PictureData? Picture { get; init; }

    /// <summary>Gets the size the picture is shown at on a page, in points: no wider than the text, nor taller than a third of
    /// the paper. Zero without a picture.</summary>
    public (double Width, double Height) PictureSize(PageSetup page)
    {
        if (Picture is not { Width: > 0, Height: > 0 } p) return (0, 0);
        var fit = Math.Min(1, Math.Min(page.TextWidth * 72 / p.Width, page.Height * 24 / p.Height));
        return (p.Width * fit, p.Height * fit);
    }

    // Whether two show the same: pictures read twice are alike but not the same object.
    internal static bool Same(HeaderFooter? a, HeaderFooter? b)
        => a is null || b is null ? a is null && b is null
            : a.Text == b.Text && a.Alignment == b.Alignment && (a.Picture?.Bytes ?? []).AsSpan().SequenceEqual(b.Picture?.Bytes ?? []);

    /// <summary>Gets the text with the page number filled in.</summary>
    public string ForPage(int page) => Text.Replace(PageNumber.ToString(), page.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);

    /// <summary>Gets the text as people read it when it is shown outside a page (the placeholder written as "#").</summary>
    public string Display => Text.Replace(PageNumber, '#');
}

/// <summary>Paper size and margins, in inches.</summary>
public sealed class PageSetup
{
    /// <summary>Gets or sets the paper width.</summary>
    public double Width { get; set; } = 8.5;

    /// <summary>Gets or sets the paper height.</summary>
    public double Height { get; set; } = 11;

    /// <summary>Gets or sets the left margin.</summary>
    public double Left { get; set; } = 1;

    /// <summary>Gets or sets the right margin.</summary>
    public double Right { get; set; } = 1;

    /// <summary>Gets or sets the top margin.</summary>
    public double Top { get; set; } = 1;

    /// <summary>Gets or sets the bottom margin.</summary>
    public double Bottom { get; set; } = 1;

    /// <summary>Gets or sets the number of newspaper columns (1 to 6). The text fills each column in turn, then the next page.</summary>
    public int Columns { get; set; } = 1;

    /// <summary>Gets or sets the space between columns, in inches.</summary>
    public double ColumnGap { get; set; } = 0.5;

    /// <summary>Gets or sets the distance between tab stops, in inches, measured from the left margin (0.1 to 4).</summary>
    public double TabInterval { get; set; } = 0.5;

    /// <summary>Gets the tab stops set one by one, in inches from the left margin, in order. Past the last one, stops repeat at <see cref="TabInterval"/>.</summary>
    public List<TabStop> TabStops { get; private set; } = [];

    /// <summary>Gets or sets the number of columns read from a file's own column definition (0 when it had none). The writer keeps that definition while the columns are unchanged.</summary>
    public int ColumnsRead { get; set; }

    /// <summary>Gets or sets the gap, in inches, of the column definition read from a file.</summary>
    public double ColumnGapRead { get; set; }

    /// <summary>Returns the position, in points from the left margin, of the next tab stop after <paramref name="x"/> points.</summary>
    public double NextTabStop(double x) => NextTabStop(x, TabInterval, TabStops);

    /// <summary>Gets the first stop past <paramref name="x"/> (points from the left margin) for a tab interval and stops in inches.</summary>
    public static double NextTabStop(double x, double tabInterval, IReadOnlyList<TabStop> tabStops) => NextTab(x, tabInterval, tabStops).At;

    /// <summary>As <see cref="NextTabStop(double, double, IReadOnlyList{TabStop})"/>, with the stop's kind. Repeated stops are left ones.</summary>
    public static (double At, TabKind Kind) NextTab(double x, double tabInterval, IReadOnlyList<TabStop> tabStops)
    {
        var interval = Math.Clamp(tabInterval, 0.1, 4) * 72;
        var last = 0.0;
        foreach (var stop in tabStops)
        {
            var at = stop.At * 72;
            last = Math.Max(last, at);
            if (at > x + 0.001) return (at, stop.Kind);
        }

        // Without custom stops (or past the last) the stops repeat at the interval, counted from the margin.
        return (tabStops.Count == 0 ? (Math.Floor((x + 0.001) / interval) + 1) * interval : last + (Math.Floor((x - last + 0.001) / interval) + 1) * interval, TabKind.Left);
    }

    /// <summary>Gets or sets the header (Header A), or null when there is none.</summary>
    public HeaderFooter? Header { get; set; }

    /// <summary>Gets or sets the footer (Footer A), or null when there is none.</summary>
    public HeaderFooter? Footer { get; set; }

    /// <summary>Gets or sets Header B, used on the even pages when set (Header A then serves the odd pages), or null.</summary>
    public HeaderFooter? HeaderB { get; set; }

    /// <summary>Gets or sets Footer B, used on the even pages when set (Footer A then serves the odd pages), or null.</summary>
    public HeaderFooter? FooterB { get; set; }

    /// <summary>Gets the header that shows on a page (numbered from 1): B on even pages when there is one, otherwise A.</summary>
    public HeaderFooter? HeaderFor(int pageNumber) => pageNumber % 2 == 0 && HeaderB is not null ? HeaderB : Header;

    /// <summary>Gets the footer that shows on a page (numbered from 1): B on even pages when there is one, otherwise A.</summary>
    public HeaderFooter? FooterFor(int pageNumber) => pageNumber % 2 == 0 && FooterB is not null ? FooterB : Footer;

    /// <summary>Gets or sets whether the header or footer was changed here, so a copy kept in a file the document was read from is out of date.</summary>
    public bool HeaderFooterEdited { get; set; }

    /// <summary>Gets or sets whether the user changed the margins, so a file writer must write margin codes instead of keeping the ones it read.</summary>
    public bool Edited { get; set; }

    /// <summary>Gets or sets the tab settings as last read from a WordPerfect file, to tell whether they have changed since.</summary>
    public string TabsRead { get; set; } = "0.5|";

    /// <summary>Gets the tab interval and stops as one string.</summary>
    public string TabsKey => FormattableString.Invariant($"{TabInterval:0.###}|") + string.Join(';', TabStops.Select(t => t.ToString("0.###")));

    /// <summary>Gets or sets the number of numbered lines of pleading paper (0 for ordinary paper): numbers in the left margin and rules beside the text.</summary>
    public int PleadingLines { get; set; }

    /// <summary>Gets the width of the text area.</summary>
    public double TextWidth => Math.Max(0.5, Width - Left - Right);

    /// <summary>Gets the height of the text area.</summary>
    public double TextHeight => Math.Max(0.5, Height - Top - Bottom);

    /// <summary>Copies the setup.</summary>
    public PageSetup Clone()
    {
        var copy = (PageSetup)MemberwiseClone();
        copy.TabStops = [.. TabStops];
        return copy;
    }
}
