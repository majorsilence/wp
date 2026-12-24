using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class FormattingTests
{
    // "abcd" with a font (carrying a size), a size and a colour set in the middle of it.
    private static WpDocument Mixed()
    {
        var doc = new WpDocument();
        doc.Insert(0, [Element.Char('a'), new Element(CodeKind.Font, 1600, "Arial"), Element.Char('b'), new Element(CodeKind.FontSize, 2000), new Element(CodeKind.Color, 0xFF0000), Element.Char('c'), Element.Char('d')]);
        return doc;
    }

    private static List<(string Font, double Size, int Color)> Looks(WpDocument doc)
        => [.. Enumerable.Range(0, doc.Count).Where(i => doc[i].IsChar).Select(i => doc.StateAt(i)).Select(s => (s.FontName, s.FontSize, s.Color))];

    [Fact]
    public void A_size_goes_over_the_sizes_inside_a_selection_and_leaves_the_rest()
    {
        var doc = Mixed();
        Formatting.SetFontSize(doc, 0, 6, 14.5);   // a to c
        Assert.Equal([("Times New Roman", 14.5, 0), ("Arial", 14.5, 0), ("Arial", 14.5, 0xFF0000), ("Arial", 20, 0xFF0000)], Looks(doc));
        doc.Undo();
        Assert.Equal(Looks(Mixed()), Looks(doc));
    }

    [Fact]
    public void A_font_goes_over_the_fonts_inside_a_selection_and_leaves_the_sizes()
    {
        var doc = Mixed();
        Formatting.SetFont(doc, 0, 3, "Verdana");   // a and b
        Assert.Equal([("Verdana", 12, 0), ("Verdana", 16, 0), ("Arial", 20, 0xFF0000), ("Arial", 20, 0xFF0000)], Looks(doc));
    }

    [Fact]
    public void A_colour_goes_over_the_colours_inside_a_selection()
    {
        var doc = Mixed();
        Formatting.SetColor(doc, 0, 6, 0x0000FF);
        Assert.Equal([0x0000FF, 0x0000FF, 0x0000FF, 0xFF0000], Looks(doc).Select(l => l.Color));
    }
}
