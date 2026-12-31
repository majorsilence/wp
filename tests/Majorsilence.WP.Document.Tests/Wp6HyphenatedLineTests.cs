using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6HyphenatedLineTests
{
    [Fact]
    public void A_line_WordPerfect_broke_inside_a_word_does_not_put_a_space_in_it()
    {
        var file = Wp6Format.Write(WpDocument.FromText("door"));
        // The hyphenation mark, then a deletable soft return, as WordPerfect leaves them in a divided word.
        byte[] edited = [.. file, 0x85, 0xBC, (byte)'g', (byte)'a', (byte)'a', (byte)'n', (byte)'s'];

        var back = Wp6Format.Read(edited);

        Assert.Equal("doorgaans", back.GetText());
        Assert.Equal(edited, Wp6Format.Write(back));
    }
}
