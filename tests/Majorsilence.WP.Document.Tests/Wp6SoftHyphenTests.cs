using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6SoftHyphenTests
{
    [Fact]
    public void A_soft_hyphen_is_saved_as_WordPerfects_code_and_not_as_a_question_mark()
    {
        var back = Wp6Format.Read(Wp6Format.Write(WpDocument.FromText("indivi\u00ADdual")));

        Assert.Equal("individual", back.GetText());
        Assert.Contains(Enumerable.Range(0, back.Count), i => back[i].Data is RawCode { Label: "SHyph" });
    }
}
