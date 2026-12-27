using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

/// <summary>Where the text after a tab to a centre, right or decimal stop goes.</summary>
public class TabKindLayoutTests
{
    // Ten points to a character, so that places are easy to work out.
    private sealed class Measurer : ITextMeasurer
    {
        public double Width(string text, in FontSpec font) => text.Length * 10;

        public (double Ascent, double Descent) Metrics(in FontSpec font) => (8, 2);
    }

    // The left and right edge, in points, of each word of the first line.
    private static List<(string Text, double Left, double Right)> Words(string text, params TabStop[] stops)
    {
        var doc = WpDocument.FromText(text);
        doc.Page.TabStops.AddRange(stops);
        var layout = new DocumentLayout(doc, new Measurer());
        return [.. layout.Pages[0].Lines[0].Atoms.Where(a => a.Kind == AtomKind.Word).Select(a => (a.Text, a.X, a.X + a.Width))];
    }

    [Fact]
    public void Text_ends_at_a_right_stop_and_is_centred_on_a_centre_one()
    {
        var words = Words("a\tright\tmid", new TabStop(2, TabKind.Right), new TabStop(4, TabKind.Center));

        Assert.Equal(("right", 94.0, 144.0), words[1]);
        Assert.Equal(("mid", 273.0, 303.0), words[2]);
    }

    [Fact]
    public void The_full_stop_of_a_number_stands_at_a_decimal_stop()
    {
        var stop = new TabStop(2, TabKind.DecimalPoint);

        Assert.Equal(("12.50", 124.0, 174.0), Words("\t12.50", stop)[0]);
        Assert.Equal(("7", 134.0, 144.0), Words("\t7", stop)[0]);
    }

    [Fact]
    public void Text_too_long_for_its_room_before_a_right_stop_runs_on_past_it()
    {
        var words = Words("abcdefgh\tlongword", new TabStop(1.5, TabKind.Right));

        Assert.Equal(("longword", 80.0, 160.0), words[1]);
    }
}
