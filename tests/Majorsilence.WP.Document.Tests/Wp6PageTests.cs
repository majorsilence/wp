using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6PageTests
{
    [Fact]
    public void Page_setup_and_starting_font_of_a_document_from_elsewhere_are_saved()
    {
        var doc = WpDocument.FromText("text");
        (doc.Page.Width, doc.Page.Height, doc.Page.Left, doc.Page.Right, doc.Page.Top, doc.Page.Bottom) = (8.27, 11.69, 1.5, 0.5, 2, 0.75);
        doc.InitialFontName = "Arial";
        doc.InitialFontSize = 14;

        var read = Wp6Format.Read(CrossCheck.Write(doc));

        var p = read.Page;
        Assert.Equal((8.27, 11.69, 1.5, 0.5, 2, 0.75), (Math.Round(p.Width, 2), Math.Round(p.Height, 2), p.Left, p.Right, p.Top, p.Bottom));
        var state = read.StateAt(read.Count);
        Assert.Equal(("Arial", 14.0), (state.FontName, state.FontSize));
    }

    [Theory]
    [InlineData(0.8, new double[0])]
    [InlineData(0.5, new[] { 1.25, 3.0 })]
    [InlineData(1.0, new[] { 0.75 })]
    public void Tab_settings_are_saved_read_back_and_kept(double interval, double[] stops)
    {
        var doc = WpDocument.FromText("a\tb");
        doc.Page.TabInterval = interval;
        doc.Page.TabStops.AddRange(stops.Select(s => new TabStop(s)));

        var saved = CrossCheck.Write(doc);
        var read = Wp6Format.Read(saved);

        Assert.Equal(interval, read.Page.TabInterval);
        Assert.Equal(stops, read.Page.TabStops.Select(s => s.At));
        Assert.Equal(saved, CrossCheck.Write(read));

        // Going back to the usual tabs replaces the ones in the file.
        read.Page.TabInterval = 0.5;
        read.Page.TabStops.Clear();
        var reset = Wp6Format.Read(CrossCheck.Write(read)).Page;
        Assert.Equal((0.5, 0), (reset.TabInterval, reset.TabStops.Count));
    }

    [Fact]
    public void Characters_without_a_WordPerfect_code_are_reported()
    {
        Assert.True(Wp6Format.CanWriteText(WpDocument.FromText("caf\u00e9 \u20ac\n\u2014")));
        Assert.False(Wp6Format.CanWriteText(WpDocument.FromText("smile \U0001F600")));
    }
}
