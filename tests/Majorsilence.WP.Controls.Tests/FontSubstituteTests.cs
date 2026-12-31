using Xunit;

namespace Majorsilence.WP.Controls.Tests;

public class FontSubstituteTests
{
    private static bool Installed(string name) => name is "Arial" or "Times New Roman" or "Liberation Mono" or "Wingdings";

    [Theory]
    [InlineData("Arial  (TT)", "Arial", false, false)]
    [InlineData("CG Times (W1) Bold", "Times New Roman", true, false)]
    [InlineData("Times Roman Bold Italic", "Times New Roman", true, true)]
    [InlineData("Univers (Scalable)", "Arial", false, false)]
    [InlineData("Courier 10cpi", "Liberation Mono", false, false)]
    [InlineData("TmsRmn 12pt (AD)", "Times New Roman", false, false)]
    [InlineData("Helvetica Narrow Bold Oblique", "Arial", true, true)]
    [InlineData("Wingdings", "Wingdings", false, false)]
    [InlineData("Some Font", "Some Font", false, false)]
    public void A_missing_font_is_shown_in_one_that_is_like_it(string name, string family, bool bold, bool italic) =>
        Assert.Equal((family, bold, italic), FontSubstitutes.Resolve(name, false, false, Installed));
}
