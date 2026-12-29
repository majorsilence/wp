using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>The font a WordPerfect file's text starts in, before any font code.</summary>
public class Wp6InitialFontTests
{
    [Theory]
    [InlineData("small-table.wpd", "Helve")]
    [InlineData("table-in-footnote-which-is-in-table.wpd", "Courier")]
    public void It_comes_from_the_files_initial_font_packet(string name, string font)
    {
        TestSet.RequireOrSkip();
        var file = File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", name));

        var doc = Wp6Format.Read(file);

        Assert.Equal((font, 12.0), (doc.InitialFontName, doc.InitialFontSize));
        Assert.Equal(file, Wp6Format.Write(doc));
        CrossCheck.Same(doc, file);
    }
}

/// <summary>A wrap that WordPerfect marks as not ending the paragraph's style.</summary>
public class Wp6LineEndTests
{
    [Theory]
    [InlineData("40obcianstvo.wpd")]
    [InlineData("Ecclesiastes.wpd")]
    public void A_marked_wrap_ends_the_line(string name)
    {
        TestSet.RequireOrSkip();
        var file = File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", name));

        var doc = Wp6Format.Read(file);

        Assert.Equal(file, Wp6Format.Write(doc));
        CrossCheck.Same(doc, file);
    }
}
