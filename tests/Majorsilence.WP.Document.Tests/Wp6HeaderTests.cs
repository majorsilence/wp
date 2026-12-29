using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>Headers and footers as a WordPerfect file defines them.</summary>
public class Wp6HeaderTests
{
    private static WpDocument Read(string name)
    {
        TestSet.RequireOrSkip();
        return Wp6Format.Read(File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", name)));
    }

    [Fact]
    public void A_footer_defined_again_on_the_first_page_replaces_the_one_before()
        => Assert.EndsWith("(E)", Read("10e.wpd").Page.Footer!.Text, StringComparison.Ordinal);

    [Fact]
    public void The_number_last_shown_for_a_page_number_is_not_part_of_the_text()
        => Assert.Equal($"{HeaderFooter.PageNumber}", Read("10e.wpd").Page.FooterB!.Text.Trim());
}
