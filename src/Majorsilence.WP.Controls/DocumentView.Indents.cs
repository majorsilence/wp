using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>
/// A paragraph's indent is codes at its start: [-&gt;Indent] moves its left edge a tab stop to the right, then [&lt;-Back Tab] or
/// [Tab] moves the first line alone. So an indent is always at a tab stop, and saves in every format.
/// </summary>
public partial class DocumentView
{
    /// <summary>
    /// Gets where a paragraph can be indented to, in inches from the left margin: the margin and the tab stops in effect at the
    /// caret's paragraph, leaving at least half an inch for text.
    /// </summary>
    public IReadOnlyList<double> IndentStops() => [.. StopsAt(document.ParagraphStart(caret)).Select(s => s.At)];

    /// <summary>Gets where the caret's paragraph starts, and where its first line does, in inches from the left margin.</summary>
    public (double Left, double First) ParagraphIndent()
    {
        var ps = document.ParagraphStart(caret);
        var stops = StopsAt(ps);
        var (left, first, _, _) = LeadingIndent(ps, stops);
        return (stops[left].At, stops[first].At);
    }

    /// <summary>
    /// Indents the selected paragraphs (or the caret's) to the tab stops nearest to <paramref name="left"/> and, for the first
    /// line, <paramref name="first"/>, in inches from the left margin. One step to undo. Outline paragraphs are left alone.
    /// </summary>
    public void SetParagraphIndent(double left, double first) => Perform(() => SetParagraphIndentCore(left, first), "ParagraphIndent", left, first);

    private void SetParagraphIndentCore(double left, double first)
    {
        var starts = SelectedParagraphStarts();
        var (to, from) = (caret, anchor);
        document.BeginGroup("Indent");
        try
        {
            // From the last, so that the starts still to do do not move.
            for (var p = starts.Count - 1; p >= 0; p--) Indent(starts[p], left, first, ref to, ref from);
        }
        finally { document.EndGroup(); }
        // The edits moved the caret about; it goes back to the text it was at.
        MoveCaret(Math.Clamp(to, 0, document.Count), false);
        anchor = Math.Clamp(from, 0, document.Count);
    }

    private void Indent(int ps, double left, double first, ref int caretAt, ref int anchorAt)
    {
        var stops = StopsAt(ps);
        var (oldLeft, oldFirst, codes, content) = LeadingIndent(ps, stops);
        if (content < document.Count && document[content].Kind == CodeKind.ParaNumber) return;

        int Nearest(double at) => Enumerable.Range(0, stops.Count).MinBy(k => Math.Abs(stops[k].At - at));
        var toLeft = Nearest(left);
        var toFirst = Nearest(first);
        // A [Tab] only moves the line over to a left stop.
        while (toFirst > toLeft && !Enumerable.Range(toLeft + 1, toFirst - toLeft).All(k => stops[k].Kind == TabKind.Left)) toFirst--;
        if (toLeft == oldLeft && toFirst == oldFirst) return;

        var kind = codes.Any(i => document[i].Kind == CodeKind.IndentBoth) ? CodeKind.IndentBoth : CodeKind.Indent;
        var said = Enumerable.Repeat(new Element(kind), toLeft)
            .Concat(Enumerable.Repeat(new Element(toFirst < toLeft ? CodeKind.BackTab : CodeKind.Tab), Math.Abs(toFirst - toLeft))).ToArray();
        var at = codes.Count > 0 ? codes[0] : content;
        for (var k = codes.Count - 1; k >= 0; k--)
        {
            document.Delete(codes[k], 1);
            if (caretAt > codes[k]) caretAt--;
            if (anchorAt > codes[k]) anchorAt--;
        }

        if (said.Length == 0) return;
        document.Insert(at, said);
        if (caretAt >= at) caretAt += said.Length;
        if (anchorAt >= at) anchorAt += said.Length;
    }

    // The margin and the tab stops of the tab set in effect at a paragraph, as far as there is room for text after them.
    private List<(double At, TabKind Kind)> StopsAt(int ps)
    {
        var page = document.Page;
        var (interval, own) = (page.TabInterval, (IReadOnlyList<TabStop>)page.TabStops);
        for (var i = Math.Min(ps, document.Count) - 1; i >= 0; i--)
        {
            if (document[i].Data is not TabSettings set) continue;
            (interval, own) = (set.Interval, set.Stops);
            break;
        }

        var stops = new List<(double, TabKind)> { (0, TabKind.Left) };
        var room = (page.TextWidth - 0.5) * 72;
        for (var x = 0.0; ;)
        {
            var (next, kind) = PageSetup.NextTab(x, interval, own);
            if (next > room) return stops;
            stops.Add((next / 72, kind));
            x = next;
        }
    }

    // What the codes before a paragraph's text do to its indent: the stops (by number) of its left edge and first line, where
    // those codes are, and where the text (or anything else that shows) starts.
    private (int Left, int First, List<int> Codes, int Content) LeadingIndent(int ps, List<(double At, TabKind Kind)> stops)
    {
        var codes = new List<int>();
        int left = 0, at = 0, i = ps;
        for (; i < document.Count; i++)
        {
            var kind = document[i].Kind;
            if (kind is CodeKind.Indent or CodeKind.IndentBoth) left = at = Math.Min(at + 1, stops.Count - 1);
            else if (kind == CodeKind.BackTab) at = Math.Max(0, at - 1);
            else if (kind == CodeKind.Tab) at = Math.Min(at + 1, stops.Count - 1);
            else if (kind is CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.Font or CodeKind.FontSize or CodeKind.Color
                     or CodeKind.Justification or CodeKind.LineSpacing or CodeKind.TabSet or CodeKind.Unknown) continue;
            else break;
            codes.Add(i);
        }

        return (left, at, codes, i);
    }
}
