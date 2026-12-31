using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>What a WordPerfect 5 file holds that libwpd drops: equation boxes and marks for the table of contents.</summary>
public class Wp5ExtrasTests
{
    // The smallest header of a WordPerfect 5 file, with the document right after it.
    private static byte[] File5(params byte[][] body)
    {
        byte[] header = [0xFF, (byte)'W', (byte)'P', (byte)'C', 16, 0, 0, 0, 1, 0x0A, 0, 1, 0, 0, 0, 0];
        return [.. header, .. body.SelectMany(b => b)];
    }

    private static byte[] Text(string text) => [.. text.Select(c => c == '\n' ? (byte)0x0A : (byte)c)];

    // A variable-length code: group, subgroup, length, data, length, subgroup, group.
    private static byte[] Code(byte group, byte sub, byte[] data)
    {
        var size = data.Length + 4;
        return [group, sub, (byte)size, (byte)(size >> 8), .. data, (byte)size, (byte)(size >> 8), sub, group];
    }

    [Fact]
    public void Marked_text_is_listed_in_the_table_of_contents()
    {
        var doc = LegacyFormats.Read(File5(Code(0xD7, 0, [1]), Text("Climate"), Code(0xD7, 1, [1]), Text("\nRain.")));

        var mark = Assert.Single(Enumerable.Range(0, doc.Count), i => doc[i].Kind == CodeKind.Mark);
        Assert.Equal(new MarkData(MarkKind.Contents, "Climate", "", 2), doc[mark].Data);
        Assert.StartsWith("Climate", doc.GetText(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_mark_around_nothing_and_a_mark_for_a_list_are_left_out()
    {
        var doc = LegacyFormats.Read(File5(Code(0xD7, 0, [0]), Code(0xD7, 1, [0]), Code(0xD7, 0, [0x20]), Text("Table 1"), Code(0xD7, 1, [0x20])));

        Assert.DoesNotContain(Enumerable.Range(0, doc.Count), i => doc[i].Kind == CodeKind.Mark);
        Assert.Equal("Table 1", doc.GetText().TrimEnd());
    }

    [Fact]
    public void An_equation_box_becomes_an_equation()
    {
        var source = Text("x~=~a over b");
        byte[] body = [.. new byte[100], 0xDF, 0, 0, 0, 0x12, 0, 0, 0, 0, 0, (byte)source.Length, 0, .. source, 0, 0, 0, 0xDF];

        var doc = LegacyFormats.Read(File5(Text("So "), Code(0xDA, 4, body), Text(".")));

        var equation = Assert.Single(Enumerable.Range(0, doc.Count), i => doc[i].Kind == CodeKind.Equation);
        Assert.Equal(@"x \  = \  \frac{a}{b}", ((EquationData)doc[equation].Data!).Source);
    }
}
