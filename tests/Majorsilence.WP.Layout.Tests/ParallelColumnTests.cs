using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class ParallelColumnTests
{
    private static Element[] Text(string text) => [.. text.Select(c => c == '\n' ? Element.HRt : Element.Char(c))];

    private static readonly ColumnSettings Two = new([2.0, 4.0], [0.5], null) { Parallel = true };

    // Rows of a name beside an address of three lines.
    private static WpDocument Rows(int rows)
    {
        var doc = WpDocument.FromText("");
        var items = new List<Element> { new(CodeKind.Columns, 2, Two) };
        for (var k = 0; k < rows; k++)
            items.AddRange([.. Text($"name{k}"), new(CodeKind.ColumnBreak), .. Text($"street{k}\ntown\ncountry"), new(CodeKind.ColumnBreak)]);
        doc.Insert(0, items);
        return doc;
    }

    private static (int Page, double Top, double X) Of(DocumentLayout layout, string word)
    {
        for (var p = 0; p < layout.Pages.Count; p++)
            foreach (var l in layout.Pages[p].Lines)
                if (l.Atoms.Any(a => a.Text == word)) return (p, l.Top, l.BlockX);
        throw new InvalidOperationException(word + " is not on a page");
    }

    [Fact]
    public void Each_row_starts_across_the_page_below_the_longest_column_before_it()
    {
        var layout = new DocumentLayout(Rows(2), new FixedWidthMeasurer());

        var line = Of(layout, "town").Top - Of(layout, "street0").Top;
        Assert.Equal((0, 0.0, 0.0), Of(layout, "name0"));
        Assert.Equal((0, 0.0, 180.0), Of(layout, "street0"));
        Assert.Equal((0, 3 * line, 0.0), Of(layout, "name1"));
        Assert.Equal((0, 3 * line, 180.0), Of(layout, "street1"));
    }

    [Fact]
    public void A_row_that_would_be_cut_starts_on_the_next_page()
    {
        var layout = new DocumentLayout(Rows(30), new FixedWidthMeasurer());

        for (var k = 0; k < 30; k++) Assert.Equal(Of(layout, $"name{k}").Page, Of(layout, $"street{k}").Page);
        Assert.True(layout.Pages.Count > 1);
    }

    [Fact]
    public void A_column_beside_one_that_runs_onto_the_next_page_starts_on_the_first()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [new(CodeKind.Columns, 2, Two), .. Text(string.Join('\n', Enumerable.Range(0, 60).Select(k => $"long{k}"))), new(CodeKind.ColumnBreak),
            .. Text("short"), new(CodeKind.ColumnBreak), .. Text("after")]);

        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());

        Assert.Equal((0, 0.0, 180.0), Of(layout, "short"));
        Assert.Equal(1, Of(layout, "long59").Page);
        Assert.Equal((1, 0.0), (Of(layout, "after").Page, Of(layout, "after").X));
        Assert.True(Of(layout, "after").Top > Of(layout, "long59").Top);
    }

    [Fact]
    public void They_are_kept_in_a_WordPerfect_file()
    {
        var back = Wp6Format.Read(Wp6Format.Write(Rows(2)));

        var code = Enumerable.Range(0, back.Count).Select(i => back[i]).First(e => e.Data is ColumnSettings);
        Assert.True(((ColumnSettings)code.Data!).Parallel);
    }
}
