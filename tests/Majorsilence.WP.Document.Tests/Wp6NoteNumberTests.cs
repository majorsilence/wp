using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6NoteNumberTests
{
    // A group as WordPerfect frames it: id, sub-group, size, flags, no data, size again, id.
    private static byte[] Group(byte sub) => [0xDA, sub, 10, 0, 0, 0, 0, 10, 0, 0xDA];

    [Fact]
    public void A_note_number_left_in_the_text_is_kept_but_not_shown()
    {
        var file = Wp6Format.Write(WpDocument.FromText("ab"));
        var body = BitConverter.ToInt32(file, 4);
        byte[] reference = [.. Group(0x0E), (byte)'1', (byte)'6', .. Group(0x0F)];
        byte[] edited = [.. file.AsSpan(0, body), (byte)'a', .. reference, (byte)'b'];

        var back = Wp6Format.Read(edited);

        Assert.Equal("ab", back.GetText());
        Assert.Equal(edited, Wp6Format.Write(back));
    }
}
