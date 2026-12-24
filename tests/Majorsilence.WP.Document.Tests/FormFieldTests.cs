using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class FormFieldTests
{
    private static readonly FormFieldData[] Fields =
    [
        new(FormFieldKind.Text, "Name", "", 2.5, Required: true),
        new(FormFieldKind.Text, "Town", "Trois-Rivi\u00E8res <&>", 2),
        new(FormFieldKind.Text, "Comments", "First line\nSecond", 4, 5),
        new(FormFieldKind.CheckBox, "Agreed", FormFieldData.Checked),
        new(FormFieldKind.CheckBox, "Other"),
        new(FormFieldKind.List, "Size", "Large", 1.5, Choices: "Small\nMedium\nLarge"),
        new(FormFieldKind.List, "Colour", "", 1.5, Choices: "Red\nBlue"),
    ];

    private static WpDocument Sample()
    {
        var doc = new WpDocument();
        foreach (var f in Fields)
        {
            doc.InsertText(doc.Count, f.Name + ": ");
            doc.Insert(doc.Count, new Element(CodeKind.FormField, 0, f));
            doc.InsertText(doc.Count, " after\n");
        }

        return doc;
    }

    private static FormFieldData[] In(WpDocument doc) => [.. Enumerable.Range(0, doc.Count).Where(i => doc[i].Kind == CodeKind.FormField).Select(i => (FormFieldData)doc[i].Data!)];

    // A check box has no width of its own.
    private static FormFieldData Plain(FormFieldData f) => f with { Wp6 = null, DrawnAs = null, Width = f.Kind == FormFieldKind.CheckBox ? 0 : f.Width };

    [Fact]
    public void Fields_survive_docx()
    {
        var back = DocxFormat.Read(DocxFormat.Write(Sample()));
        Assert.Equal(Fields.Select(Plain), In(back).Select(Plain));
        Assert.Equal(Sample().GetText().TrimEnd(), back.GetText().TrimEnd());
    }

    [Fact]
    public void Fields_survive_odt()
    {
        var back = OdtFormat.Read(OdtFormat.Write(Sample()));
        Assert.Equal(Fields.Select(Plain), In(back).Select(Plain));
        Assert.Equal(Sample().GetText().TrimEnd(), back.GetText().TrimEnd());
    }

    [Fact]
    public void Fields_survive_a_WordPerfect_file()
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
        var bytes = CrossCheck.Write(Sample(), _ => new RasterImage(1, 1, [1, 2, 3]), null, (_, _) => new EquationPicture(new PictureData(png, 72, 14), 3));
        var back = Wp6Format.Read(bytes);
        Assert.Equal(Fields.Select(Plain), In(back).Select(Plain));
        // Nothing changed, so nothing is written differently.
        Assert.Equal(bytes, CrossCheck.Write(back, _ => throw new InvalidOperationException(), null, (_, _) => throw new InvalidOperationException()));
    }

    [Fact]
    public void Word_controls_made_elsewhere_are_read()
    {
        const string xml = """
            <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>
            <w:sdt><w:sdtPr><w:docPartObj/></w:sdtPr><w:sdtContent><w:p><w:r><w:t>Whole paragraph</w:t></w:r></w:p></w:sdtContent></w:sdt>
            <w:p><w:r><w:t>A </w:t></w:r><w:sdt><w:sdtPr><w:tag w:val="who"/><w:text/></w:sdtPr><w:sdtContent><w:r><w:t>Ann</w:t></w:r></w:sdtContent></w:sdt>
            <w:sdt><w:sdtPr><w:richText/></w:sdtPr><w:sdtContent><w:r><w:t> rich</w:t></w:r></w:sdtContent></w:sdt></w:p></w:body></w:document>
            """;
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        using (var w = new StreamWriter(zip.CreateEntry("word/document.xml").Open())) w.Write(xml);
        var doc = DocxFormat.Read(ms.ToArray());
        Assert.Equal("Whole paragraph\nA  rich", doc.GetText());
        Assert.Equal(("who", "Ann"), (Assert.Single(In(doc)).Name, In(doc)[0].Value));
    }

    [Fact]
    public void Redaction_reaches_into_fields()
    {
        var (copy, _) = Redaction.Apply(Sample(), new RedactionOptions { Words = ["medium", "Second"] });
        Assert.DoesNotContain(In(copy), f => f.Name is "Size" or "Comments");
        Assert.Equal(5, In(copy).Length);
    }

    [Fact]
    public void An_ebook_has_the_values_as_text()
    {
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(EpubFormat.Write(Sample(), new EpubInfo("Form"))));
        var text = string.Concat(zip.Entries.Where(e => e.Name.EndsWith(".xhtml", StringComparison.Ordinal)).Select(e => new StreamReader(e.Open()).ReadToEnd()));
        Assert.Contains("\u2612", text, StringComparison.Ordinal);
        Assert.Contains("Red / Blue", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Odd_values_are_put_right()
    {
        Assert.Equal(new FormFieldData(FormFieldKind.List, "Field", "", 12, 1, "a"), new FormFieldData(FormFieldKind.List, " \u0001", "b", 99, 7, "a").Normalised());
        Assert.Equal("a b", new FormFieldData(FormFieldKind.Text, "x", "a\r\nb").Normalised().Value);
        Assert.Null(FormFieldData.Unpack("9\u001Fx"));
    }
}
