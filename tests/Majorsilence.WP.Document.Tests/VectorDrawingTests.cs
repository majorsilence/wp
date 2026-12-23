using System.IO.Compression;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class VectorDrawingTests
{
    // Headerless WPG 1, as WordPerfect 5 embeds it: a 2 x 1 inch page holding one filled rectangle.
    internal static readonly byte[] Rectangle =
    [
        0x0F, 6, 1, 0, 0x60, 0x09, 0xB0, 0x04,          // start: 2400 x 1200 units
        0x01, 2, 1, 4,                                    // solid fill, palette colour 4
        0x07, 8, 0xB0, 0x04, 0x2C, 0x01, 0x58, 0x02, 0x90, 0x01, // rectangle at (1200, 300), 600 x 400
        0x10, 0,                                          // end
    ];

    [Fact]
    public void Wpg_becomes_shapes_in_inches_from_the_top_left()
    {
        var drawing = VectorDrawing.FromWpg([.. Rectangle, .. new byte[4]]);

        Assert.NotNull(drawing);
        Assert.Equal((2.0, 1.0), (drawing.Width, drawing.Height));
        var shape = Assert.IsType<VectorShape>(Assert.Single(drawing.Items));
        Assert.Equal(unchecked((int)0xFF7F0000), shape.Fill);
        Assert.Equal(new VectorPoint(1.0, (1200 - 300 - 400) / 1200.0), shape.Path[0].End);
        Assert.Equal(PathVerb.Close, shape.Path[^1].Verb);
    }

    [Fact]
    public void Bitmap_files_and_junk_are_not_drawings()
    {
        Assert.Null(VectorDrawing.FromWpg(new byte[100]));
        Assert.Null(new PictureData([1, 2, 3], 10, 10).Drawing);
    }

    [Fact]
    public void Reading_the_drawing_leaves_equality_alone()
    {
        byte[] bytes = [.. Rectangle, .. new byte[4]];
        var read = new PictureData(bytes, 144, 72);
        Assert.NotNull(read.Drawing);

        Assert.Equal(new PictureData(bytes, 144, 72), read);
    }

    [Fact]
    public void Export_holds_the_rendered_picture_or_none()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, new Element(CodeKind.Picture, 0, new PictureData([.. Rectangle, .. new byte[4]], 144, 72)));
        byte[] png = [0x89, (byte)'P', (byte)'N', (byte)'G', 1];

        foreach (var write in new Func<WpDocument, Func<PictureData, byte[]?>?, byte[]>[] { DocxFormat.Write, (d, r) => OdtFormat.Write(d, r) })
        {
            using var with = new ZipArchive(new MemoryStream(write(doc, _ => png)));
            Assert.Single(with.Entries, e => e.FullName.EndsWith("1.png", StringComparison.Ordinal));
            using var without = new ZipArchive(new MemoryStream(write(doc, null)));
            Assert.DoesNotContain(without.Entries, e => e.FullName.EndsWith("1.png", StringComparison.Ordinal) || e.FullName.EndsWith("1.bmp", StringComparison.Ordinal));
        }
    }
}
