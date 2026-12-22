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

        var saved = Wp6Format.Write(doc);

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

        var back = Wp6Format.Read(Wp6Format.Write(doc));

        Assert.Equal(kinds, Enumerable.Range(0, back.Count).Select(i => back[i].Kind));
    }
}
