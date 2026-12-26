using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>Attributes set for a whole table cell, which the file says in the cell's code rather than around its text.</summary>
public class Wp6CellAttributeTests
{
    private static byte[] Sample(string name)
    {
        TestSet.RequireOrSkip();
        return File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", name));
    }

    // Each character with whether it is bold.
    private static List<(char Char, bool Bold)> Look(WpDocument doc)
    {
        var state = new TextState();
        var look = new List<(char, bool)>();
        foreach (var e in doc.Slice(0, doc.Count))
        {
            state.Apply(e);
            if (e.IsChar && !char.IsWhiteSpace((char)e.Value)) look.Add(((char)e.Value, state.Has(Attr.Bold)));
        }

        return look;
    }

    [Theory]
    [InlineData("small-table.wpd")]
    [InlineData("05mechanicalservice.wpd")]
    [InlineData("keji2001finalrep.wpd")]
    [InlineData("expectation_document.wpd")]
    [InlineData("reiskosten.wpd")]
    [InlineData("1414.wp")]
    public void A_cells_attributes_show_on_its_text_as_the_libwpd_port_reads_them(string name)
    {
        var file = Sample(name);
        var doc = Wp6Format.Read(file);
        var port = LegacyFormats.Import(file);
        var bold = Look(doc).Count(c => c.Bold);
        var expected = Look(port).Count(c => c.Bold);
        Assert.True(Math.Abs(bold - expected) <= expected / 50, $"{bold} bold characters, the port finds {expected}");
        Assert.Equal(file, Wp6Format.Write(doc));
    }

    [Fact]
    public void Taking_bold_off_text_in_a_bold_cell_is_saved()
    {
        var doc = Wp6Format.Read(Sample("small-table.wpd"));
        var state = new TextState();
        var at = -1;
        var cell = false;
        for (var i = 0; i < doc.Count && at < 0; i++)
        {
            state.Apply(doc[i]);
            cell |= doc[i].Kind == CodeKind.TableStart;
            if (cell && doc[i].IsChar && state.Has(Attr.Bold)) at = i;
        }

        Assert.True(at >= 0, "no bold text in a table");
        var before = Look(doc);
        doc.Insert(at + 1, [Element.On(Attr.Bold)]);
        doc.Insert(at, [Element.Off(Attr.Bold)]);
        var edited = Look(doc);
        Assert.Equal(before.Count(c => c.Bold) - 1, edited.Count(c => c.Bold));

        var file = Wp6Format.Write(doc);

        Assert.Equal(edited, Look(Wp6Format.Read(file)));
        Assert.Equal(edited.Count(c => c.Bold), Look(LegacyFormats.Import(file)).Count(c => c.Bold));
    }

    // A table changed in the editor is written afresh, without the cell codes that said the attributes.
    [Fact]
    public void A_bold_cells_text_stays_bold_when_the_table_is_written_afresh()
    {
        var doc = Wp6Format.Read(Sample("small-table.wpd"));
        var at = Enumerable.Range(0, doc.Count).First(i => doc[i].Kind == CodeKind.TableStart);
        var table = (TableData)doc[at].Data!;
        var fresh = doc[at] with { Data = table with { Raw = null } };
        doc.Delete(at, 1);
        doc.Insert(at, [fresh]);
        var expected = Look(doc);
        Assert.Contains(expected, c => c.Bold);

        var file = Wp6Format.Write(doc);

        Assert.Equal(expected, Look(Wp6Format.Read(file)));
        Assert.Equal(expected.Count(c => c.Bold), Look(LegacyFormats.Import(file)).Count(c => c.Bold));
    }
}
