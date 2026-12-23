using System.Buffers.Binary;
using System.IO.Compression;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class FloatExportTests
{
    // Enough of a PNG for its size to be read.
    private static byte[] Png()
    {
        var bytes = new byte[40];
        new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }.CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(16), 10);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20), 10);
        return bytes;
    }

    private static readonly PictureData Picture = new(Png(), 100, 60);

    private static WpDocument Make(int side, PictureData picture)
    {
        var doc = WpDocument.FromText("before\nbeside");
        doc.Insert(7, [new Element(CodeKind.Picture, side, picture)]);
        return doc;
    }

    public static TheoryData<int, double, double, double?, int, double> Places => new()
    {
        { 0, 0, 0, null, 0, 0 },
        { 1, 0, 0, null, 1, 0 },
        { 2, 0, 12.5, null, 2, 0 },
        { 3, 0, 0, 250, 3, 0 },
        { 1, 30, 0, 0, 1, 30 },
        { 3, -50, 18, null, 1, 468 - 100 - 50 },   // the place is kept, measured from the left
        { 2, 20, 0, -36, 1, (468 - 100) / 2 + 20 },   // in the top margin
    };

    [Theory]
    [MemberData(nameof(Places))]
    public void A_floating_picture_is_read_back_where_it_was(int side, double offset, double drop, double? top, int sideAfter, double offsetAfter)
    {
        var doc = Make(side, Picture with { FloatOffset = offset, FloatDrop = drop, PageTop = top });
        foreach (var back in new[] { DocxFormat.Read(DocxFormat.Write(doc)), OdtFormat.Read(OdtFormat.Write(doc)) })
        {
            Assert.Equal((CodeKind.Picture, sideAfter), (back[7].Kind, back[7].Value));
            var picture = (PictureData)back[7].Data!;
            Assert.Equal((100.0, 60.0), (Math.Round(picture.Width, 1), Math.Round(picture.Height, 1)));
            Assert.Equal(offsetAfter, picture.FloatOffset, 0.02);
            Assert.Equal(drop, picture.FloatDrop, 0.02);
            Assert.Equal(top is null, picture.PageTop is null);
            if (top is { } y) Assert.Equal(y, picture.PageTop!.Value, 0.02);
            Assert.Equal("before\nbeside", back.GetText());
        }
    }

    [Fact]
    public void An_indent_after_a_floating_picture_is_still_the_paragraphs()
    {
        var doc = Make(1, Picture);
        doc.Insert(8, [new Element(CodeKind.Indent)]);
        Assert.Equal(0.5, ExportModel.Build(doc)[1].IndentLeft);
    }

    [Fact]
    public void In_a_table_cell_a_picture_stays_in_the_line()
    {
        var doc = new WpDocument();
        doc.Insert(0, [new Element(CodeKind.TableStart, 1, new TableData(1, null)), new Element(CodeKind.Picture, 1, Picture), new Element(CodeKind.Cell)]);
        foreach (var back in new[] { DocxFormat.Read(DocxFormat.Write(doc)), OdtFormat.Read(OdtFormat.Write(doc)) })
            Assert.Equal((CodeKind.Picture, 0), (back[1].Kind, back[1].Value));
    }

    // As Word places pictures: from the edge of the paper, or by the foot of the page; text above and below only.
    [Theory]
    [InlineData("<wp:positionH relativeFrom=\"page\"><wp:posOffset>1828800</wp:posOffset></wp:positionH><wp:positionV relativeFrom=\"page\"><wp:posOffset>1828800</wp:posOffset></wp:positionV>", "<wp:wrapSquare/>", 1, 72.0, 72.0)]
    [InlineData("<wp:positionH relativeFrom=\"margin\"><wp:align>right</wp:align></wp:positionH><wp:positionV relativeFrom=\"margin\"><wp:align>bottom</wp:align></wp:positionV>", "<wp:wrapTight/>", 3, 0.0, 648.0 - 60)]
    [InlineData("<wp:positionH relativeFrom=\"column\"><wp:align>center</wp:align></wp:positionH>", "<wp:wrapTopAndBottom/>", 0, 0.0, null)]
    public void Words_own_ways_of_placing_are_understood(string position, string wrap, int side, double offset, double? top)
    {
        var file = new MemoryStream();
        file.Write(DocxFormat.Write(Make(1, Picture)));
        using (var zip = new ZipArchive(file, ZipArchiveMode.Update, true))
        {
            string xml;
            using (var reader = new StreamReader(zip.GetEntry("word/document.xml")!.Open())) xml = reader.ReadToEnd();
            zip.GetEntry("word/document.xml")!.Delete();
            var prefix = xml[(xml.IndexOf("positionH", StringComparison.Ordinal) - 3)..].StartsWith("wp:", StringComparison.Ordinal);
            string Said(string s) => prefix ? s : s.Replace("wp:", "", StringComparison.Ordinal);
            var (from, to) = (xml.IndexOf(Said("<wp:positionH"), StringComparison.Ordinal), xml.IndexOf(Said("<wp:extent"), StringComparison.Ordinal));
            xml = xml[..from] + Said(position) + xml[to..];
            from = xml.IndexOf(Said("<wp:wrapSquare"), StringComparison.Ordinal);
            xml = xml[..from] + Said(wrap) + xml[(xml.IndexOf("/>", from, StringComparison.Ordinal) + 2)..];
            using var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open());
            writer.Write(xml);
        }

        var element = DocxFormat.Read(file.ToArray())[7];
        var picture = (PictureData)element.Data!;
        Assert.Equal((CodeKind.Picture, side, offset), (element.Kind, element.Value, picture.FloatOffset));
        Assert.Equal(top, picture.PageTop);
    }
}
