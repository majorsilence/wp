using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6TableStartTests
{
    [Fact]
    public void A_table_with_formatting_ahead_of_its_first_row_is_still_a_table()
    {
        var doc = new WpDocument();
        doc.Load([new Element(CodeKind.TableStart, 1, new TableData(1, null)), Element.Char('a'), new Element(CodeKind.Cell, 0)]);
        var file = Wp6Format.Write(doc);
        // Turn bold on between the end of the table's definition (group D4, sub-group 2B) and its first row.
        var at = BitConverter.ToInt32(file, 4);
        while (!(file[at] == 0xD4 && file[at + 1] == 0x2B)) at++;
        at += BitConverter.ToUInt16(file, at + 2);
        byte[] edited = [.. file.AsSpan(0, at), 0xF2, (byte)Attr.Bold, 0xF2, .. file.AsSpan(at)];

        var back = Wp6Format.Read(edited);

        var start = Enumerable.Range(0, back.Count).Single(i => back[i].Kind == CodeKind.TableStart);
        var letter = Enumerable.Range(start, back.Count - start).First(i => back[i].IsChar);
        Assert.True(back.StateAt(letter).Has(Attr.Bold));
        Assert.Equal(edited, Wp6Format.Write(back));
    }
}
