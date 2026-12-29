using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>WordPerfect's own character sets.</summary>
public class Wp6CharacterTests
{
    [Theory]
    [InlineData("αβγ ΩΔ")]       // Greek
    [InlineData("Привет мир")]   // Cyrillic
    [InlineData("שלום")]         // Hebrew
    [InlineData("∀x ∈ ℝ")]       // mathematics
    [InlineData("ｱｲｳ")]        // Japanese, half width
    [InlineData("مرحبا")]        // Arabic
    public void Text_in_them_is_saved_and_read_back(string text)
    {
        var doc = WpDocument.FromText(text);

        Assert.True(Wp6Format.CanWriteText(doc));
        var back = Wp6Format.Read(CrossCheck.Write(doc));

        Assert.Equal(text, string.Concat(back.Slice(0, back.Count).Where(e => e.IsChar).Select(e => char.ConvertFromUtf32(e.Value))));
    }
}
