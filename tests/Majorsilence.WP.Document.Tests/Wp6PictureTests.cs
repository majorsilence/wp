using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6PictureTests
{
    private static IEnumerable<PictureData> Pictures(WpDocument doc)
        => Enumerable.Range(0, doc.Count).Select(i => doc[i].Data).OfType<PictureData>();

    [Fact]
    public void Pictures_in_wordperfect_6_files_are_read_and_survive_saving()
    {
        TestSet.RequireOrSkip();
        var found = 0;
        foreach (var path in TestSet.Documents("WP6"))
        {
            var bytes = File.ReadAllBytes(path);
            if (!Wp6Format.CanRead(bytes)) continue;
            var doc = Wp6Format.Read(bytes);
            var pictures = Pictures(doc).ToList();
            found += pictures.Count;
            Assert.All(pictures, p =>
            {
                Assert.True(p.Width > 0 && p.Height > 0 && p.Width <= doc.Page.TextWidth * 72 + 0.01, path);
                Assert.True(Wp6Format.Keeps(doc, new Element(CodeKind.Picture, 0, p)), path);
            });

            // Typing before the pictures must not disturb them.
            doc.Insert(0, WpDocument.ToElements("x"));
            var again = Pictures(Wp6Format.Read(Wp6Format.Write(doc))).ToList();
            Assert.Equal(pictures.Select(p => (p.Width, p.Height, Convert.ToBase64String(p.Bytes))), again.Select(p => (p.Width, p.Height, Convert.ToBase64String(p.Bytes))));
        }

        Assert.True(found >= 10, $"only {found} pictures were read");
    }

    [Fact]
    public void A_new_bitmap_picture_is_written_and_read_back()
    {
        // 3 x 2 pixels: red, green, blue on top; white, black, grey below.
        byte[] rgb = [255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 255, 255, 0, 0, 0, 128, 128, 128];
        byte[] png = [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R', 0, 0, 0, 3, 0, 0, 0, 2];
        var doc = WpDocument.FromText("x");
        var picture = new PictureData(png, 144, 96);
        doc.Insert(0, [new Element(CodeKind.Picture, 0, picture), new Element(CodeKind.Picture, 0, picture)]);
        Assert.True(Wp6Format.Keeps(doc, new Element(CodeKind.Picture, 0, picture)));

        var saved = CrossCheck.Write(doc, _ => new RasterImage(3, 2, rgb));
        var read = Pictures(Wp6Format.Read(saved)).ToList();

        Assert.Equal(2, read.Count);
        Assert.All(read, p => Assert.Equal((144.0, 96.0), (p.Width, p.Height)));
        var image = Assert.IsType<VectorImage>(Assert.Single(read[0].Drawing!.Items));
        // The drawing holds a bottom-up 32-bit BMP: its first row is the picture's bottom one, blue first in each pixel.
        Assert.Equal(new byte[] { 255, 255, 255 }, image.Bytes[54..57]);
        Assert.Equal(new byte[] { 0, 0, 255 }, image.Bytes[(54 + 12)..(54 + 15)]);
    }

    [Fact]
    public void A_new_drawing_from_a_wordperfect_5_document_is_written()
    {
        var doc = WpDocument.FromText("x");
        doc.Insert(0, new Element(CodeKind.Picture, 0, new PictureData([.. VectorDrawingTests.Rectangle, .. new byte[4]], 144, 72)));

        var read = Pictures(Wp6Format.Read(CrossCheck.Write(doc))).Single();

        Assert.IsType<VectorShape>(Assert.Single(read.Drawing!.Items));
    }

    [Fact]
    public void A_picture_that_cannot_be_decoded_is_left_out()
    {
        var doc = WpDocument.FromText("x");
        doc.Insert(0, new Element(CodeKind.Picture, 0, new PictureData([1, 2, 3], 10, 10)));

        Assert.False(Wp6Format.Keeps(doc, doc[0]));
        Assert.Empty(Pictures(Wp6Format.Read(CrossCheck.Write(doc))));
    }

    private static List<Element> Boxes(WpDocument doc)
        => Enumerable.Range(0, doc.Count).Select(i => doc[i]).Where(e => e.Kind is CodeKind.TextBox or CodeKind.HorizontalLine).ToList();

    [Fact]
    public void Text_boxes_and_lines_are_written_read_back_and_kept()
    {
        var doc = WpDocument.FromText("x");
        doc.Insert(0, [
            new Element(CodeKind.TextBox, 1, new TextBoxData("Centred \u00e9\nsecond line", 3.5)),
            new Element(CodeKind.HorizontalLine),
            new Element(CodeKind.TextBox, 2, new TextBoxData("Right", 2)),
        ]);
        Assert.True(Wp6Format.Keeps(doc, doc[0]));

        var saved = CrossCheck.Write(doc);
        var read = Wp6Format.Read(saved);
        var boxes = Boxes(read);

        Assert.Equal([CodeKind.TextBox, CodeKind.HorizontalLine, CodeKind.TextBox], boxes.Select(e => e.Kind));
        var first = Assert.IsType<TextBoxData>(boxes[0].Data);
        Assert.Equal(("Centred \u00e9\nsecond line", 3.5, 1), (first.Text, first.Width, boxes[0].Value));
        Assert.Equal(2, boxes[2].Value);
        Assert.All(boxes, e => Assert.True(Wp6Format.Keeps(read, e)));
        // Saving what was read writes the same codes: nothing is added a second time.
        Assert.Equal(saved, CrossCheck.Write(read));
    }

    [Fact]
    public void Text_boxes_in_wordperfect_6_files_survive_saving()
    {
        TestSet.RequireOrSkip();
        var (found, tables) = (0, 0);
        foreach (var path in TestSet.Documents("WP6"))
        {
            var bytes = File.ReadAllBytes(path);
            if (!Wp6Format.CanRead(bytes)) continue;
            var doc = Wp6Format.Read(bytes);
            var boxes = Boxes(doc).Select(e => e.Data).OfType<TextBoxData>().ToList();
            found += boxes.Count;
            var again = Boxes(Wp6Format.Read(Wp6Format.Write(doc))).Select(e => e.Data).OfType<TextBoxData>();
            Assert.Equal(boxes, again.Select((b, i) => b with { Wp6 = boxes[i].Wp6 }));
            Assert.All(boxes, b => Assert.True(b.Floating));   // all of these go with a paragraph
            tables += boxes.Count(b => b.Text.StartsWith("Attribute scores\nBody", StringComparison.Ordinal));
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"{found} text boxes");
        Assert.True(found > 0, "no text box was read");
        Assert.True(tables > 0, "the rows of a table in a box run together");
    }
}
