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

    // This footer is first defined on the second page, so it starts there.
    [Fact]
    public void The_number_last_shown_for_a_page_number_is_not_part_of_the_text()
    {
        var doc = Read("10e.wpd");

        var footer = Enumerable.Range(0, doc.Count).Select(i => doc[i].Data).OfType<HeaderChange>().Single(h => h.Slot == 3);
        Assert.Equal($"{HeaderFooter.PageNumber}", footer.Value!.Text.Trim());
        Assert.Null(doc.Page.FooterB);
    }
}
