using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6TabTests
{
    [Fact]
    public void New_tabs_and_indents_use_WordPerfects_codes()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [new(CodeKind.Indent), Element.Char('a'), new(CodeKind.Tab), Element.Char('b'), new(CodeKind.IndentBoth)]);

        var saved = CrossCheck.Write(doc);

        foreach (var sub in new byte[] { 0x11, 0x30, 0x38 })
            Assert.True(saved.AsSpan().IndexOf(new byte[] { 0xE0, sub }) >= 0);
        var back = Wp6Format.Read(saved);
        Assert.Equal([CodeKind.Indent, CodeKind.Char, CodeKind.Tab, CodeKind.Char, CodeKind.IndentBoth],
            Enumerable.Range(0, back.Count).Select(i => back[i].Kind));
    }

    [Fact]
    public void Tabs_and_indents_in_real_documents_are_shown()
    {
        TestSet.RequireOrSkip();
        var kinds = TestSet.Documents("WP6").Where(f => Wp6Format.CanRead(File.ReadAllBytes(f)))
            .SelectMany(path => { var d = Wp6Format.Read(File.ReadAllBytes(path)); return Enumerable.Range(0, d.Count).Select(i => d[i].Kind); })
            .ToHashSet();

        Assert.Contains(CodeKind.Tab, kinds);
        Assert.Contains(CodeKind.Indent, kinds);
        Assert.Contains(CodeKind.IndentBoth, kinds);
    }
}
public class Wp6LineCodeTests
{
    [Fact]
    public void Center_flush_right_and_back_tab_are_written_and_read_back()
    {
        var doc = WpDocument.FromText("");
        CodeKind[] kinds = [CodeKind.Indent, CodeKind.BackTab, CodeKind.Center, CodeKind.FlushRight];
        doc.Insert(0, kinds.Select(k => new Element(k)).ToArray());

        var back = Wp6Format.Read(CrossCheck.Write(doc));

        Assert.Equal(kinds, Enumerable.Range(0, back.Count).Select(i => back[i].Kind));
    }
}
public class Wp6ColumnCodeTests
{
    [Fact]
    public void Columns_that_start_and_stop_in_the_text_are_written_and_read_back()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [Element.Char('a'), Element.HRt, new(CodeKind.Columns, 2), Element.Char('b'), new(CodeKind.ColumnBreak),
            Element.Char('c'), Element.HRt, new(CodeKind.Columns, 1), Element.Char('d')]);

        var saved = CrossCheck.Write(doc);
        var back = Wp6Format.Read(saved);

        Assert.Equal(1, back.Page.Columns);
        Assert.Equal(Enumerable.Range(0, doc.Count).Select(i => (doc[i].Kind, doc[i].Value)), Enumerable.Range(0, back.Count).Select(i => (back[i].Kind, back[i].Value)));
        Assert.Equal(saved, CrossCheck.Write(back));
    }
}
