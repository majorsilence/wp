using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class HeaderPictureTests
{
    // A one-pixel PNG, shown two inches by one.
    private static readonly PictureData Logo = new(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="), 144, 72);

    private static double FirstTop(WpDocument doc) => new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].Lines[0].Top;

    [Fact]
    public void A_headers_picture_pushes_the_text_down_and_a_footers_ends_it_higher()
    {
        var doc = WpDocument.FromText("text");
        doc.Page.Header = new HeaderFooter("") { Picture = Logo };
        doc.Page.Footer = new HeaderFooter("foot") { Picture = Logo };

        var page = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0];

        Assert.Equal(72, page.Lines[0].Top, 3);
        Assert.Equal(72, page.BottomShift, 3);
        Assert.Equal(0, FirstTop(WpDocument.FromText("text")), 3);
    }

    [Fact]
    public void It_is_kept_with_the_header_in_a_WordPerfect_file()
    {
        var doc = WpDocument.FromText("text");
        doc.Page.Header = new HeaderFooter("letterhead") { Picture = Logo };

        var header = Wp6Format.Read(Wp6Format.Write(doc, _ => new RasterImage(1, 1, [255, 0, 0]))).Page.Header!;

        Assert.Equal("letterhead", header.Text);
        Assert.Equal(144, header.Picture!.Width, 1);
        Assert.Equal(72, header.Picture.Height, 1);
    }

    [Fact]
    public void A_picture_in_a_note_is_laid_out_with_it()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [Element.Char('a'), new(CodeKind.Footnote, 0, new NoteData("", null) { Content = [new(CodeKind.Picture, 0, Logo)] })]);

        var page = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0];

        Assert.True(page.FootnoteBlocks[0].ContentHeight >= 72);
    }
}
