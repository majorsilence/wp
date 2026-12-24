using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class CrossCheckTests
{
    // The documents are written afresh, from what the editor understands of them: the codes it copies prove nothing.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Real_documents_written_afresh_are_read_the_same_by_the_libwpd_port(int part)
    {
        TestSet.RequireOrSkip();
        var found = new List<string>();
        foreach (var path in TestSet.Documents("WP6").Where((_, i) => i % 4 == part))
        {
            var bytes = File.ReadAllBytes(path);
            if (!Wp6Format.CanRead(bytes)) continue;
            var doc = Redaction.Apply(Wp6Format.Read(bytes), new RedactionOptions()).Document;
            found.AddRange(CrossCheck.Differences(doc, Wp6Format.Write(doc)).Select(d => Path.GetFileName(path) + ": " + d));
        }

        Assert.True(found.Count == 0, string.Join('\n', found));
    }

    // Found by the check above: a new column break used to make the whole file unreadable for libwpd, and so for LibreOffice.
    [Fact]
    public void A_new_column_break_does_not_damage_the_file()
    {
        var doc = WpDocument.FromText("onetwo");
        doc.Insert(3, [new Element(CodeKind.ColumnBreak)]);
        doc.Insert(0, [new Element(CodeKind.Columns, 2)]);
        var back = Wp6Format.Read(CrossCheck.Write(doc));
        Assert.Single(back.Slice(0, back.Count), e => e.Kind == CodeKind.ColumnBreak);
    }

    [Fact]
    public void Justification_in_a_table_is_the_same_in_the_file_as_in_the_editor()
    {
        static List<string> Looks(WpDocument doc)
        {
            var state = new TextState();
            var looks = new List<string>();
            foreach (var e in doc.Slice(0, doc.Count))
            {
                state.Apply(e);
                if (e.IsChar) looks.Add(char.ConvertFromUtf32(e.Value) + (int)state.Justification);
            }

            return looks;
        }

        static Element To(Justification justification) => new(CodeKind.Justification, (int)justification);
        var doc = new WpDocument();
        doc.Insert(0, [To(Justification.Center), Element.Char('a'), Element.HRt, new Element(CodeKind.TableStart, 2, new TableData(1, null)), Element.Char('b'), To(Justification.Right), new Element(CodeKind.Cell),
            Element.Char('c'), new Element(CodeKind.Cell), Element.Char('d')]);
        var file = CrossCheck.Write(doc);
        var back = Wp6Format.Read(file);
        Assert.Equal(["a2", "b2", "c3", "d3"], Looks(back));
        Assert.Equal(file, Wp6Format.Write(back));

        // A table's end brings back the justification from before it, also when the file has no code for that.
        var table = Enumerable.Range(0, back.Count).Last(i => back[i].Kind == CodeKind.Cell);
        back.Delete(table + 1, 1);
        Assert.Equal(CodeKind.Char, back[table + 1].Kind);
        Assert.Equal(["a2", "b2", "c3", "d2"], Looks(Wp6Format.Read(Wp6Format.Write(back))));
    }

    [Fact]
    public void Formatting_of_an_empty_line_does_not_run_on_in_older_files()
    {
        var doc = WpDocument.FromText("before\n\nafter");
        doc.Insert(8, [Element.Off(Attr.Bold)]);
        doc.Insert(7, [Element.On(Attr.Bold)]);
        var read = LegacyFormats.Import(CrossCheck.Write(doc));
        var state = new TextState();
        foreach (var e in read.Slice(0, read.Count)) state.Apply(e);
        Assert.False(state.Has(Attr.Bold));
        Assert.Equal("before\n\nafter", read.GetText());
    }

    [Fact]
    public void A_fonts_name_is_that_of_its_family()
    {
        foreach (var name in new[] { "Verdana ", "Verdana Regular", "Verdana-WP" })
        {
            var doc = WpDocument.FromText("x");
            doc.Insert(0, [new Element(CodeKind.Font, 0, name)]);
            var state = new TextState();
            var back = Wp6Format.Read(Wp6Format.Write(doc));
            foreach (var e in back.Slice(0, back.Count)) state.Apply(e);
            Assert.Equal("Verdana", state.FontName);
        }
    }
}
