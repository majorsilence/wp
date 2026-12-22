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
public class FloatingPictureTests
{
    private static WpDocument Sample(int side, double width)
    {
        var picture = new PictureData([1, 2, 3], width, 40);
        var doc = WpDocument.FromText(string.Join(' ', Enumerable.Repeat("word", 200)));
        doc.Insert(0, [new Element(CodeKind.Picture, side, picture)]);
        return doc;
    }

    [Theory]
    [InlineData(1, 100, 109, 359)]   // picture at the left: text to its right
    [InlineData(3, 100, 0, 359)]     // at the right: text to its left
    public void Text_runs_beside_a_floating_picture_until_it_has_passed(int side, double width, double left, double room)
    {
        var layout = new DocumentLayout(Sample(side, width), new FixedWidthMeasurer());
        var lines = layout.Pages[0].Lines;

        var picture = Assert.Single(lines[0].Floats);
        Assert.Equal(side == 1 ? 0 : 6.5 * 72 - width, picture.X, 3);
        var beside = lines.TakeWhile((_, i) => lines.Take(i).Sum(l => l.Height) < 39.5).ToList();
        Assert.True(beside.Count >= 2);
        Assert.All(beside, l => { Assert.Equal(left, l.Left + l.Atoms.First(a => a.Kind == AtomKind.Word).X, 3); Assert.True(l.Atoms[^1].X + l.Atoms[^1].Width <= (side == 1 ? 6.5 * 72 : room) + 36); });
        Assert.Equal(0, lines[beside.Count].Atoms[0].X, 3);
        Assert.True(lines[beside.Count].Atoms.Count(a => a.Text == "word") > beside[0].Atoms.Count(a => a.Text == "word"));
    }

    [Fact]
    public void An_indent_that_already_clears_a_picture_at_the_left_is_not_added_to_it()
    {
        var doc = Sample(1, 50);   // ends at 50 pt, short of the second tab stop at 72
        doc.Insert(1, [new Element(CodeKind.Indent), new Element(CodeKind.Indent)]);

        var first = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].Lines[0];

        Assert.Equal(72, first.Atoms.First(a => a.Kind == AtomKind.Word).X, 3);
    }

    [Fact]
    public void A_picture_that_leaves_no_room_beside_it_stays_in_the_line()
    {
        var lines = new DocumentLayout(Sample(2, 400), new FixedWidthMeasurer()).Pages[0].Lines;

        Assert.Empty(lines[0].Floats);
        Assert.Contains(lines.SelectMany(l => l.Atoms), a => a.Kind == AtomKind.Picture);
    }
}

public class UnequalColumnTests
{
    [Fact]
    public void Text_takes_the_width_of_the_column_it_is_in()
    {
        var doc = new WpDocument();
        var columns = new ColumnSettings([3.5, 2.0], [0.5], []);
        var items = new List<Element> { new(CodeKind.Columns, 2, columns) };
        items.AddRange(WpDocument.ToElements("left"));
        items.Add(new Element(CodeKind.ColumnBreak));
        items.AddRange(WpDocument.ToElements("right"));
        doc.Insert(0, items);

        var lines = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].Lines;

        Assert.Equal((0, 252), (lines[0].BlockX, lines[0].BlockWidth));
        Assert.Equal((288, 144), (lines[1].BlockX, lines[1].BlockWidth));
    }
}
