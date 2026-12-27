namespace Majorsilence.WP.Document.Formats;

/// <summary>
/// Turns what the office formats say of each paragraph and section back into [Columns] and [Tab Set] codes, written only where
/// something changes. What the document starts with goes into its page setup.
/// </summary>
internal sealed class LayoutCodes(WpDocument doc, List<Element> items)
{
    // Lengths are rounded in the files, some in twips, some in hundredths of a millimetre.
    private const double Near = 0.012;

    private readonly double defaultInterval = doc.Page.TabInterval;
    private TabSettings tabs = new(doc.Page.TabInterval, [], null);
    private (int Count, ColumnSettings? Own) columns = (1, null);
    private bool gapKnown, columnsSeen, tabsSeen;

    /// <summary>Gets the page setup with the tab stops in force.</summary>
    public PageSetup Page
    {
        get
        {
            var page = doc.Page.Clone();
            page.TabInterval = tabs.Interval;
            page.TabStops.Clear();
            page.TabStops.AddRange(tabs.Stops);
            return page;
        }
    }

    /// <summary>Ends the paragraph before with a page or column break in place of its [HRt].</summary>
    public void Break(CodeKind kind)
    {
        if (items.Count == 0) return;
        if (items[^1].Kind == CodeKind.HardReturn) items[^1] = new Element(kind);
        else if (items[^1].Kind == CodeKind.Cell) items.Add(new Element(kind));   // straight after a table
    }

    /// <summary>Sets the columns from here on. Widths and gaps are in inches; null widths mean equal ones.</summary>
    public void Columns(int count, double gap, IReadOnlyList<double>? widths = null, IReadOnlyList<double>? gaps = null)
    {
        count = Math.Clamp(count, 1, 6);
        gap = Math.Clamp(gap, 0, 2);
        var own = count > 1 && widths?.Count == count && gaps?.Count == count - 1 && widths.All(w => w is > 0.05 and < 100) && gaps.All(g => g is >= 0 and < 100) ? new ColumnSettings(widths, gaps, null) : null;
        if (own is not null && own.Widths.Max() - own.Widths.Min() < 0.02 && own.Gaps.Max() - own.Gaps.Min() < 0.02
            && Math.Abs(own.Widths.Sum() + own.Gaps.Sum() - doc.Page.TextWidth) < 0.05)
            (gap, own) = (Math.Clamp(own.Gaps[0], 0, 2), null);

        if (count > 1 && own is null)
        {
            // The document has one gap; other ones are said with the columns they belong to.
            if (!gapKnown) (doc.Page.ColumnGap, gapKnown) = (gap, true);
            else if (Math.Abs(gap - doc.Page.ColumnGap) > Near)
                own = new ColumnSettings([.. Enumerable.Repeat(Math.Max(0.1, (doc.Page.TextWidth - gap * (count - 1)) / count), count)], [.. Enumerable.Repeat(gap, count - 1)], null);
        }

        if (!columnsSeen && own is null) doc.Page.Columns = count;
        else if (count != columns.Count || !Same(own, columns.Own)) items.Add(new Element(CodeKind.Columns, count, own));
        columns = (count, own);
        columnsSeen = true;
    }

    /// <summary>Sets the tab stops of the paragraph that starts here.</summary>
    /// <param name="stops">The left tab stops it lists, in inches from the margin; none when it has the ordinary ones.</param>
    /// <param name="uses">Whether it has tabs or indents, so that the ordinary stops matter to it.</param>
    public void Tabs(IReadOnlyList<TabStop> stops, bool uses)
    {
        var start = !tabsSeen;
        tabsSeen = true;
        if (stops.Count == 0 && !uses) return;
        var wanted = new TabSettings(defaultInterval, [.. stops.Where(s => s.At > 0.001).Select(s => s with { At = Math.Round(s.At, 3) }).Order()], null);
        // Evenly spaced stops as far as the margin are a distance between stops.
        var plain = wanted.Stops.All(s => s.Kind == TabKind.Left);
        if (plain && wanted.Stops.Count > 1 && wanted.Stops[0].At is >= 0.1 and <= 4 && Alike(Shown(new TabSettings(wanted.Stops[0].At, [], null)), [.. wanted.Stops.Where(s => s.At < Edge).Select(s => s.At)]))
            wanted = new TabSettings(wanted.Stops[0].At, [], null);
        if (Alike(Shown(wanted), Shown(tabs)) && wanted.Stops.Where(s => s.Kind != TabKind.Left).SequenceEqual(tabs.Stops.Where(s => s.Kind != TabKind.Left))) return;
        tabs = wanted;
        if (start)
        {
            doc.Page.TabInterval = wanted.Interval;
            doc.Page.TabStops.Clear();
            doc.Page.TabStops.AddRange(wanted.Stops);
        }
        else items.Add(new Element(CodeKind.TabSet, 0, wanted));
    }

    private double Edge => doc.Page.TextWidth - 0.03;

    private List<double> Shown(TabSettings set)
    {
        var result = new List<double>();
        for (var at = PageSetup.NextTabStop(0, set.Interval, set.Stops); at < Edge * 72 && result.Count < 1000; at = PageSetup.NextTabStop(at, set.Interval, set.Stops)) result.Add(at / 72);
        return result;
    }

    private static bool Alike(IReadOnlyList<double> a, IReadOnlyList<double> b) => a.Count == b.Count && a.Zip(b).All(p => Math.Abs(p.First - p.Second) < Near);

    private static bool Same(ColumnSettings? a, ColumnSettings? b) => a is null || b is null ? a is null && b is null : Alike(a.Widths, b.Widths) && Alike(a.Gaps, b.Gaps);
}
