using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class LineCodeTests
{
    private static Line First(params Element[] elements)
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, elements);
        return new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].Lines[0];
    }

    private static Element[] Text(string text) => [.. text.Select(c => Element.Char(c))];

    [Fact]
    public void A_tab_moves_on_from_the_margin_and_from_a_stop()
    {
        var line = First([new(CodeKind.Tab), new(CodeKind.Tab), .. Text("x")]);

        Assert.Equal(72, Left(line, "x"), 3);
    }

    private static double Left(Line line, string word) => line.Offset + line.Atoms.Single(a => a.Text == word).X;

    private static double Right(Line line, string word) => Left(line, word) + line.Atoms.Single(a => a.Text == word).Width;

    [Fact]
    public void Center_and_flush_right_place_the_text_after_them()
    {
        var width = 6.5 * 72;
        var line = First([.. Text("ab"), new(CodeKind.Center), .. Text("mid"), new(CodeKind.FlushRight), .. Text("end")]);

        Assert.Equal(0, Left(line, "ab"), 3);
        Assert.Equal(width / 2, (Left(line, "mid") + Right(line, "mid")) / 2, 3);
        Assert.Equal(width, Right(line, "end"), 3);
    }

    [Fact]
    public void A_back_tab_after_an_indent_hangs_the_first_line()
    {
        var words = string.Join(' ', Enumerable.Repeat("word", 60));
        var doc = WpDocument.FromText("");
        doc.Insert(0, [new(CodeKind.Indent), new(CodeKind.BackTab), .. Text(words)]);

        var lines = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].Lines;

        Assert.Equal(0, lines[0].Offset + lines[0].Atoms.First(a => a.Text.Length > 0).X, 3);
        Assert.Equal(36, lines[1].Offset + lines[1].Atoms.First(a => a.Text.Length > 0).X, 3);
    }
}

public class HyphenBreakTests
{
    [Fact]
    public void A_line_breaks_after_a_hyphen_between_letters()
    {
        var word = string.Join('-', Enumerable.Repeat("abcdefgh", 20));
        var lines = new DocumentLayout(WpDocument.FromText(word), new FixedWidthMeasurer()).Pages[0].Lines;

        Assert.True(lines.Count > 1);
        Assert.All(lines.Take(lines.Count - 1), l => Assert.EndsWith("-", l.Atoms[^1].Text));
        Assert.Equal(word, string.Concat(lines.SelectMany(l => l.Atoms).Select(a => a.Text)));
    }
}
