using System.IO.Compression;
using System.Text;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class FloatingTextBoxTests
{
    private static WpDocument Make(int alignment, TextBoxData box)
    {
        var doc = WpDocument.FromText("before\nbeside the box");
        doc.Insert(7, [new Element(CodeKind.TextBox, alignment, box)]);
        return doc;
    }

    private static Element Box(WpDocument doc) => doc.Slice(0, doc.Count).Single(e => e.Kind == CodeKind.TextBox);

    public static TheoryData<int, double, double, double?> Places => new()
    {
        { 0, 0, 0, null }, { 1, 0, 12.6, null }, { 2, 0, 0, 252 }, { 0, 36, 0, 0 },
    };

    [Theory]
    [MemberData(nameof(Places))]
    public void A_floating_box_is_read_back_where_it_was_in_every_format(int alignment, double offset, double drop, double? top)
    {
        var doc = Make(alignment, new TextBoxData("One <line>\nand  another", 2.25) { Floating = true, FloatOffset = offset, FloatDrop = drop, PageTop = top });
        foreach (var (name, back) in new[] { ("docx", DocxFormat.Read(DocxFormat.Write(doc))), ("odt", OdtFormat.Read(OdtFormat.Write(doc))), ("wpd", Wp6Format.Read(CrossCheck.Write(doc))) })
        {
            var element = Box(back);
            var box = (TextBoxData)element.Data!;
            Assert.Equal((name, alignment, true, "One <line>\nand  another", 2.25), (name, element.Value, box.Floating, box.Text, Math.Round(box.Width, 2)));
            Assert.Equal(offset, box.FloatOffset, 0.05);
            Assert.Equal(drop, box.FloatDrop, 0.05);
            Assert.Equal(top is null, box.PageTop is null);
            if (top is { } y) Assert.Equal(y, box.PageTop!.Value, 0.05);
            Assert.Equal("before\nbeside the box", back.GetText());
        }
    }

    [Fact]
    public void The_font_of_a_box_is_kept()
    {
        var doc = Make(0, new TextBoxData("boxed", 2) { Floating = true });
        doc.Insert(7, [new Element(CodeKind.FontSize, 2000), new Element(CodeKind.Font, 0, "Courier New")]);
        foreach (var back in new[] { DocxFormat.Read(DocxFormat.Write(doc)), OdtFormat.Read(OdtFormat.Write(doc)) })
        {
            var state = new TextState();
            foreach (var e in back.Slice(0, back.Count).TakeWhile(e => e.Kind != CodeKind.TextBox)) state.Apply(e);
            Assert.Equal(("Courier New", 20.0), (state.FontName, state.FontSize));
        }
    }

    [Fact]
    public void A_box_on_its_own_line_and_one_in_a_cell_do_not_float()
    {
        Assert.False(((TextBoxData)Box(Wp6Format.Read(CrossCheck.Write(Make(1, new TextBoxData("x", 2))))).Data!).Floating);
        var doc = new WpDocument();
        doc.Insert(0, [new Element(CodeKind.TableStart, 1, new TableData(1, null)), new Element(CodeKind.TextBox, 0, new TextBoxData("in a cell", 2) { Floating = true }), new Element(CodeKind.Cell)]);
        Assert.Contains(ExportModel.Build(doc, floatBoxes: true), p => p.Box is not null && p.Runs[0].Text == "in a cell");
        Assert.DoesNotContain(ExportModel.Build(Make(0, new TextBoxData("x", 2) { Floating = true })), p => p.Runs.Any(r => r.Box is not null));
    }

    private const string Names = "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" xmlns:v=\"urn:schemas-microsoft-com:vml\" xmlns:mc=\"http://schemas.openxmlformats.org/markup-compatibility/2006\" xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\" xmlns:wps=\"http://schemas.microsoft.com/office/word/2010/wordprocessingShape\"";
    private const string Words = "<w:txbxContent><w:p><w:r><w:t>in the</w:t></w:r></w:p><w:p><w:r><w:t>box</w:t></w:r></w:p></w:txbxContent>";
    private const string Old = "<w:pict><v:shape style=\"position:absolute;margin-left:36pt;margin-top:18pt;width:2in;height:60pt\"><v:textbox>" + Words + "</v:textbox></v:shape></w:pict>";

    private static WpDocument ReadWord(string run)
    {
        using var file = new MemoryStream();
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open(), new UTF8Encoding(false)))
            writer.Write($"<w:document {Names}><w:body><w:p>{run}<w:r><w:t>text</w:t></w:r></w:p></w:body></w:document>");
        return DocxFormat.Read(file.ToArray());
    }

    // Word writes a box twice, the second time for programs older than 2010, whose files have only that one.
    [Theory]
    [InlineData("<w:r>" + Old + "</w:r>", 36.0)]
    [InlineData("<w:r><mc:AlternateContent><mc:Choice Requires=\"wps\"><w:drawing><wp:anchor><wp:positionH relativeFrom=\"column\"><wp:posOffset>914400</wp:posOffset></wp:positionH><wp:positionV relativeFrom=\"paragraph\"><wp:posOffset>228600</wp:posOffset></wp:positionV><wp:extent cx=\"1828800\" cy=\"762000\"/><wps:wsp><wps:txbx>" + Words + "</wps:txbx></wps:wsp></wp:anchor></w:drawing></mc:Choice><mc:Fallback>" + Old + "</mc:Fallback></mc:AlternateContent></w:r>", 72.0)]
    public void Words_own_boxes_are_read_once(string run, double offset)
    {
        var doc = ReadWord(run);
        var box = (TextBoxData)Box(doc).Data!;
        Assert.Equal(("in the\nbox", 2.0, true, offset, 18.0), (box.Text, box.Width, box.Floating, box.FloatOffset, box.FloatDrop));
        Assert.Equal("text", doc.GetText());
    }

    // The place of a floating picture used to be lost when a document was first saved as .wpd.
    [Theory]
    [InlineData(1, 0, 14.4, null)]
    [InlineData(3, -24, 0, 144.0)]
    [InlineData(2, 0, 0, null)]
    [InlineData(0, 0, 0, null)]
    public void A_new_floating_picture_keeps_its_place_in_a_wpd_file(int side, double offset, double drop, double? top)
    {
        var doc = WpDocument.FromText("words");
        doc.Insert(0, new Element(CodeKind.Picture, side, new PictureData([.. VectorDrawingTests.Rectangle, .. new byte[4]], 144, 72) { FloatOffset = offset, FloatDrop = drop, PageTop = top }));
        var back = Wp6Format.Read(CrossCheck.Write(doc));
        var element = back.Slice(0, back.Count).Single(e => e.Kind == CodeKind.Picture);
        var picture = (PictureData)element.Data!;
        Assert.Equal(side, element.Value);
        if (side == 0) return;
        Assert.Equal((offset, drop, top), (Math.Round(picture.FloatOffset, 1), Math.Round(picture.FloatDrop, 1), picture.PageTop is { } y ? Math.Round(y, 1) : null));
    }
}
