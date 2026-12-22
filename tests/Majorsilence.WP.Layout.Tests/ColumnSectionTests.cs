using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class ColumnSectionTests
{
    private static Element[] Text(string text) => [.. text.Select(c => Element.Char(c))];

    private static (double X, double Top, double Width) Place(PageLayout page, string word)
    {
        var line = page.Lines.Single(l => l.Atoms.Any(a => a.Text == word));
        return (line.BlockX, line.Top, line.BlockWidth);
    }

    private static WpDocument Sample()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [.. Text("above"), Element.HRt, new(CodeKind.Columns, 2), .. Text("left"), Element.HRt, .. Text("more"),
            new(CodeKind.ColumnBreak), .. Text("right"), new(CodeKind.ColumnBreak), new(CodeKind.Columns, 1), .. Text("below")]);
        return doc;
    }

    [Fact]
    public void Columns_start_and_stop_partway_down_a_page()
    {
        var page = new DocumentLayout(Sample(), new FixedWidthMeasurer()).Pages.Single();

        var above = Place(page, "above");
        var left = Place(page, "left");
        var more = Place(page, "more");
        var right = Place(page, "right");
        var below = Place(page, "below");

        Assert.Equal(6.5 * 72, above.Width, 3);
        Assert.True(left.Width < above.Width / 2);
        Assert.Equal((0, more.Top > left.Top), (left.X, true));
        Assert.Equal(left.Top, right.Top, 3);
        Assert.True(right.X > left.Width);
        Assert.Equal((0.0, above.Width), (below.X, below.Width));
        Assert.True(below.Top > more.Top);   // under the longer of the two columns
    }

    [Fact]
    public void Removing_the_columns_code_lays_the_rest_out_again()
    {
        var doc = Sample();
        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());
        Assert.True(Place(layout.Pages[0], "more").Width < 300);

        doc.Delete(Enumerable.Range(0, doc.Count).First(i => doc[i].Kind == CodeKind.Columns), 1);

        Assert.Equal(6.5 * 72, Place(layout.Pages[0], "more").Width, 3);
    }
}
public class TabSetCodeTests
{
    [Fact]
    public void A_tab_set_partway_through_changes_the_stops_from_there_on()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [new(CodeKind.Tab), Element.Char('a'), Element.HRt, new(CodeKind.TabSet, 0, new TabSettings(1, [2.0], [])),
            new(CodeKind.Tab), Element.Char('b'), Element.HRt, new(CodeKind.Tab), Element.Char('c')]);

        var lines = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].Lines;
        double Left(int line, string word) => lines[line].Atoms.Single(a => a.Text == word).X;

        Assert.Equal((36.0, 144.0, 144.0), (Left(0, "a"), Left(1, "b"), Left(2, "c")));
    }
}
