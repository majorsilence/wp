using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using UglyToad.PdfPig;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class PdfTests
{
    [Fact]
    public void Text_is_its_true_size_and_words_keep_their_distance()
    {
        HeadlessRenderer.Use();
        using var form = new MainForm { Width = 900, Height = 700 };
        form.Show();
        var doc = WpDocument.FromText("Twelve point words in a line");
        doc.Insert(3, new Element(CodeKind.Footnote, 0, "Note text"));
        doc.Page.Header = new HeaderFooter("Header text", Justification.Right);
        form.OpenDocument(doc, "Test");
        var path = Path.Combine(Directory.CreateTempSubdirectory("wp-pdf-").FullName, "a.pdf");
        try
        {
            form.WritePdf(path, new BatesStamp("B", 1));
            using var pdf = PdfDocument.Open(path);
            var letters = pdf.GetPage(1).Letters;
            double Size(string value, Func<double, bool> at) => letters.First(l => l.Value == value && at(l.StartBaseLine.Y)).PointSize;
            Assert.Equal(12, Size("w", y => y is > 600 and < 725), 0.05);
            Assert.Equal(9, Size("N", y => y < 200), 0.05);
            Assert.Equal(10, Size("H", y => y > 725), 0.05);
            Assert.Equal(10, Size("0", y => y < 60), 0.05);
            // The end of a word is a word space (a quarter of an em) from the next.
            var d = letters.Last(l => l.Value == "s" && l.StartBaseLine.Y > 600 && l.StartBaseLine.Y < 725);
            var i = letters.Last(l => l.Value == "i" && l.StartBaseLine.X > d.EndBaseLine.X && l.StartBaseLine.Y > 600 && l.StartBaseLine.Y < 725 && l.StartBaseLine.X < d.EndBaseLine.X + 6);
            Assert.Equal(3, i.StartBaseLine.X - d.EndBaseLine.X, 0.1);
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }
}
