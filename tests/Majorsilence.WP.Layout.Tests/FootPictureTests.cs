using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class FootPictureTests
{
    // A letter page's text area is 6.5 by 9 inches. Two pictures across its foot, placed 6 inches down.
    private static DocumentLayout Lay(int linesBefore)
    {
        var doc = WpDocument.FromText(string.Join('\n', Enumerable.Repeat("word", linesBefore)) + "\n\nafter");
        var at = doc.Count - 6;   // the empty paragraph
        doc.Insert(at,
        [
            new Element(CodeKind.Picture, 1, new PictureData([1], 234, 216) { PageTop = 432 }),
            new Element(CodeKind.Picture, 3, new PictureData([2], 198, 216) { PageTop = 432 }),
        ]);
        return new DocumentLayout(doc, new FixedWidthMeasurer());
    }

    [Fact]
    public void Pictures_across_the_foot_of_a_page_sit_side_by_side_with_the_text_above_them()
    {
        var layout = Lay(10);

        var page = layout.Pages[0];
        var line = page.Lines.Single(l => l.Floats.Count > 0);
        Assert.Equal([0.0, 270.0], line.Floats.Select(f => f.X));
        Assert.All(line.Floats, f => Assert.Equal(432, line.Top + f.Drop, 3));
        Assert.Equal(216, page.Reserved, 3);
        Assert.All(page.Lines, l => Assert.True(l.Top <= 432));
    }

    [Fact]
    public void Text_that_reaches_down_to_them_takes_them_to_the_next_page()
    {
        var layout = Lay(40);   // more than 6 inches of lines

        Assert.Equal(2, layout.Pages.Count);
        Assert.DoesNotContain(layout.Pages[0].Lines, l => l.Floats.Count > 0);
        Assert.Contains(layout.Pages[1].Lines, l => l.Floats.Count == 2);
    }
}
