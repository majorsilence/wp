using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Majorsilence.WP.Pdf;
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

[Collection("process-wide UI state")]
public class PdfImportTests
{
    private static readonly string? Shots = Environment.GetEnvironmentVariable("WP_SHOT_DIR");

    private static byte[] ToPdf(WpDocument doc)
    {
        HeadlessRenderer.Use();
        using var measurer = new FormsTextMeasurer();
        using var print = DocumentPrinter.Create(doc, new Layout.DocumentLayout(doc, measurer), "Test");
        using var stream = new MemoryStream();
        print.PrintToPdf(stream);
        return stream.ToArray();
    }

    private static WpDocument Again(WpDocument doc) => PdfImport.Read(ToPdf(doc)).Document;

    private static string[] Words(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    // How many of the words come back in the same order (the longest common sequence).
    private static double Kept(string[] a, string[] b)
    {
        if (a.Length == 0) return 1;
        var row = new int[b.Length + 1];
        foreach (var word in a)
        {
            var corner = 0;
            for (var j = 1; j <= b.Length; j++) (corner, row[j]) = (row[j], word == b[j - 1] ? corner + 1 : Math.Max(row[j], row[j - 1]));
        }

        return (double)row[^1] / a.Length;
    }

    [Fact]
    public void Real_documents_come_back_with_their_words_in_order()
    {
        TestSet.RequireOrSkip();
        var results = new List<(string Name, double Kept, int Words)>();
        foreach (var path in TestSet.Documents("WP6").Concat(TestSet.Documents("WP5")))
        {
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length > 120_000 || (!Wp6Format.CanRead(bytes) && !LegacyFormats.CanRead(bytes))) continue;
            var doc = FileOperations.Load(path);
            var words = Words(doc.GetText());
            if (words.Length is < 20 or > 6000) continue;
            var back = Again(doc);
            results.Add((Path.GetFileName(path), Kept(words, Words(back.GetText())), words.Length));
        }

        if (Shots is not null) File.WriteAllLines(Path.Combine(Shots, "pdfimport.txt"), results.OrderBy(r => r.Kept).Select(r => $"{r.Kept:0.000} {r.Words} {r.Name}"));
        Assert.True(results.Count > 40, results.Count + " documents");
        Assert.True(results.Average(r => r.Kept) > 0.9, "average " + results.Average(r => r.Kept));
    }

    private static readonly string Long = string.Join(' ', Enumerable.Repeat("The quick brown fox jumps over the lazy dog near the river bank", 5)) + ".";

    [Fact]
    public void Wrapped_lines_become_one_paragraph()
    {
        var doc = WpDocument.FromText(Long + "\n" + Long + "\n\nShort one.\nShort two.");
        Assert.Equal(doc.GetText(), Again(doc).GetText());
    }

    [Fact]
    public void A_header_with_the_page_number_is_not_in_the_text()
    {
        var doc = WpDocument.FromText(string.Join("\n", Enumerable.Range(1, 40).Select(n => n + " " + Long)));
        doc.Page.Header = new HeaderFooter("Report " + HeaderFooter.PageNumber, Justification.Right);
        var back = Again(doc);
        Assert.Equal(doc.Page.Header, back.Page.Header);
        Assert.DoesNotContain("Report", back.GetText(), StringComparison.Ordinal);
        Assert.Equal(1, Kept(Words(doc.GetText()), Words(back.GetText())));
    }

    [Fact]
    public void Fonts_bold_and_page_size_come_back()
    {
        var doc = WpDocument.FromText("Plain and strong words");
        doc.Insert(16, Element.Off(Attr.Bold));
        doc.Insert(10, Element.On(Attr.Bold));
        doc.InitialFontName = "Arial";
        doc.InitialFontSize = 11;
        doc.Page.Width = 8.27;
        doc.Page.Height = 11.69;
        var back = Again(doc);
        // Without Arial the PDF holds the font that stands in for it, which has the same measures.
        Assert.True(back.InitialFontName is "Arial" or "Liberation Sans", back.InitialFontName);
        Assert.Equal((11.0, 8.27, 11.69), (back.InitialFontSize, back.Page.Width, back.Page.Height));
        var bold = "";
        var on = false;
        for (var i = 0; i < back.Count; i++)
        {
            if (back[i].Kind == CodeKind.AttrOn && back[i].Value == Attr.Bold) on = true;
            else if (back[i].Kind == CodeKind.AttrOff && back[i].Value == Attr.Bold) on = false;
            else if (on && back[i].IsChar) bold += (char)back[i].Value;
        }

        Assert.Equal("strong", bold.Trim());
    }

    [Fact]
    public void Columns_are_read_one_after_the_other()
    {
        var doc = WpDocument.FromText(string.Join("\n", Enumerable.Range(1, 14).Select(n => n + " " + Long)));
        doc.Insert(0, new Element(CodeKind.Columns, 2));
        Assert.Equal(1, Kept(Words(doc.GetText()), Words(Again(doc).GetText())));
    }

    [Fact]
    public void A_table_comes_back_as_a_table()
    {
        var doc = new WpDocument();
        List<Element> items = [new Element(CodeKind.TableStart, 3, new TableData(3, null))];
        foreach (var cell in new[] { "Name", "Town", "Amount", "Ann", "Halifax", "12", "Bob", "Moncton", "340" })
        {
            items.AddRange(WpDocument.ToElements(cell));
            items.Add(new Element(CodeKind.Cell));
        }

        doc.Insert(0, items);
        var back = Again(doc);
        var start = Enumerable.Range(0, back.Count).Single(i => back[i].Kind == CodeKind.TableStart);
        Assert.Equal((3, 3), (back[start].Value, ((TableData)back[start].Data!).Rows));
        Assert.Equal(9, Enumerable.Range(0, back.Count).Count(i => back[i].Kind == CodeKind.Cell));
        Assert.Equal(Words(doc.GetText()), Words(back.GetText()));
    }

    [Fact]
    public void Damaged_files_are_refused_and_never_crash()
    {
        var good = ToPdf(WpDocument.FromText(Long));
        Assert.True(PdfImport.CanRead(good));
        Assert.Throws<InvalidDataException>(() => PdfImport.Read("%PDF-1.4 nothing"u8.ToArray()));
        var random = new Random(5);
        for (var n = 0; n < 60; n++)
        {
            var bad = (byte[])good.Clone();
            for (var k = 0; k < 20; k++) bad[random.Next(8, bad.Length)] = (byte)random.Next(256);
            if (n % 3 == 0) bad = bad[..random.Next(20, bad.Length)];
            try { PdfImport.Read(bad); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void Opening_a_pdf_says_what_to_expect_and_does_not_keep_its_path()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("wp-pdf-").FullName, "a.pdf");
        try
        {
            File.WriteAllBytes(path, ToPdf(WpDocument.FromText("Hello there")));
            string? told = null;
            var doc = FileOperations.Load(path, null, text => told = text);
            Assert.Equal("Hello there", doc.GetText());
            Assert.Null(doc.FilePath);
            Assert.False(doc.Modified);
            Assert.Contains("PDF", told, StringComparison.Ordinal);
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }
}
