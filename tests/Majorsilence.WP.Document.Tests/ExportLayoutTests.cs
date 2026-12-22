using System.IO.Compression;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class ExportLayoutTests
{
    // One paragraph with a hanging indent, then two columns for one paragraph and back to one.
    private static WpDocument Sample()
    {
        var doc = new WpDocument();
        var items = new List<Element> { new(CodeKind.Indent), new(CodeKind.BackTab), Element.Char('1'), Element.Tab, Element.Char('a'), Element.HRt, new(CodeKind.Columns, 2) };
        items.AddRange(WpDocument.ToElements("in columns"));
        items.Add(Element.HRt);
        items.Add(new Element(CodeKind.Columns, 1));
        items.AddRange(WpDocument.ToElements("after"));
        doc.Insert(0, items);
        return doc;
    }

    private static string Part(byte[] file, string name)
    {
        using var zip = new ZipArchive(new MemoryStream(file));
        using var reader = new StreamReader(zip.GetEntry(name)!.Open());
        return reader.ReadToEnd();
    }

    [Fact]
    public void The_paragraphs_carry_their_indents_and_columns()
    {
        var paragraphs = ExportModel.Build(Sample());

        Assert.Equal((0.5, -0.5), (paragraphs[0].IndentLeft, paragraphs[0].FirstLine));
        Assert.Equal([1, 2, 1], paragraphs.Select(p => p.Columns));
    }

    [Fact]
    public void Docx_says_them_as_paragraph_settings_and_sections_and_reads_the_indent_back()
    {
        var file = DocxFormat.Write(Sample());
        var xml = Part(file, "word/document.xml");

        Assert.Contains("hanging=\"720\"", xml, StringComparison.Ordinal);
        Assert.Contains("num=\"2\"", xml, StringComparison.Ordinal);
        Assert.Equal(3, xml.Split("<w:sectPr").Length - 1);
        var back = DocxFormat.Read(file);
        Assert.Equal([CodeKind.Indent, CodeKind.BackTab], new[] { back[0].Kind, back[1].Kind });
    }

    [Fact]
    public void Odt_says_them_too_and_reads_the_indent_back()
    {
        var file = OdtFormat.Write(Sample());
        var xml = Part(file, "content.xml");

        Assert.Contains("fo:text-indent=\"-0.5in\"", xml, StringComparison.Ordinal);
        Assert.Contains("fo:column-count=\"2\"", xml, StringComparison.Ordinal);
        Assert.Contains("</text:section>", xml, StringComparison.Ordinal);
        var back = OdtFormat.Read(file);
        Assert.Equal([CodeKind.Indent, CodeKind.BackTab], new[] { back[0].Kind, back[1].Kind });
    }
}
