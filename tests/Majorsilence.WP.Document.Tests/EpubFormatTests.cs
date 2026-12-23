using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class EpubFormatTests
{
    private static readonly XNamespace H = "http://www.w3.org/1999/xhtml";

    // Codes that give text the look of a style, then put the plain look back.
    private static IEnumerable<Element> Styled(WpDocument doc, string style, string text)
    {
        var s = doc.Styles[style];
        var on = Enumerable.Range(0, Attr.Count).Where(s.Has).ToList();
        return [new Element(CodeKind.FontSize, (int)(s.FontSize * 100)), .. on.Select(Element.On), .. WpDocument.ToElements(text), .. on.Select(Element.Off), new Element(CodeKind.FontSize, 1200), Element.HRt];
    }

    private static Dictionary<string, string> Files(byte[] epub)
    {
        using var zip = new ZipArchive(new MemoryStream(epub));
        return zip.Entries.ToDictionary(e => e.FullName, e => { using var r = new StreamReader(e.Open(), Encoding.UTF8); return r.ReadToEnd(); });
    }

    private static XElement Body(string page) => XDocument.Parse(page, LoadOptions.PreserveWhitespace).Root!.Element(H + "body")!;

    private static WpDocument Book()
    {
        var doc = new WpDocument();
        doc.Load(
        [
            .. WpDocument.ToElements("Foreword\n"),
            .. Styled(doc, "Heading 1", "One & only"), .. WpDocument.ToElements("Text of one"), new Element(CodeKind.Footnote, 0, "First\nnote"), Element.HRt,
            .. Styled(doc, "Heading 2", "Part"), .. WpDocument.ToElements("Part text\n"),
            .. Styled(doc, "Heading 1", "Two"), .. WpDocument.ToElements("Text of two"), new Element(CodeKind.Footnote, 1, "Last"), new Element(CodeKind.Footnote, 0, "Second"), Element.HRt,
        ]);
        return doc;
    }

    [Fact]
    public void The_mimetype_is_first_and_stored()
    {
        var epub = EpubFormat.Write(Book(), new EpubInfo("T"));
        Assert.Equal("mimetypeapplication/epub+zip", Encoding.ASCII.GetString(epub, 30, 28));
        Assert.Equal(0, BitConverter.ToUInt16(epub, 8));   // no compression
    }

    [Fact]
    public void Chapters_start_at_the_top_heading_and_the_contents_nest()
    {
        var files = Files(EpubFormat.Write(Book(), new EpubInfo("My <Book>", "A. Writer", "en-GB")));
        Assert.Equal("Foreword", Body(files["EPUB/chapter1.xhtml"]).Value);
        Assert.Equal("One & only", Body(files["EPUB/chapter2.xhtml"]).Element(H + "h1")!.Value);
        Assert.Equal("Part", Body(files["EPUB/chapter2.xhtml"]).Element(H + "h2")!.Value);
        Assert.Equal("Two", Body(files["EPUB/chapter3.xhtml"]).Element(H + "h1")!.Value);
        Assert.DoesNotContain("EPUB/chapter4.xhtml", files.Keys);
        var top = Body(files["EPUB/nav.xhtml"]).Descendants(H + "ol").First();
        Assert.Equal(["My <Book>", "One & only", "Two", "Notes"], top.Elements(H + "li").Select(li => li.Element(H + "a")!.Value));
        Assert.Equal("chapter2.xhtml#h2", top.Elements(H + "li").ElementAt(1).Element(H + "ol")!.Descendants(H + "a").Single().Attribute("href")!.Value);
        var opf = files["EPUB/package.opf"];
        Assert.Contains("<dc:title>My &lt;Book&gt;</dc:title>", opf, StringComparison.Ordinal);
        Assert.Contains("<dc:creator>A. Writer</dc:creator>", opf, StringComparison.Ordinal);
        Assert.Contains("<dc:language>en-GB</dc:language>", opf, StringComparison.Ordinal);
    }

    [Fact]
    public void A_heading_keeps_all_of_its_styles_look()
    {
        var doc = new WpDocument();
        var style = new TextState(TextState.DefaultFont, 14) { Color = 0x0000FF };
        style.Apply(Element.On(Attr.SmallCaps));
        style.Apply(Element.On(Attr.Underline));
        doc.Styles["Heading 1"] = style;
        doc.Load([new Element(CodeKind.Color, 0x0000FF), .. Styled(doc, "Heading 1", "Look"), new Element(CodeKind.Color, 0), .. WpDocument.ToElements("Longer plain text")]);
        var css = Files(EpubFormat.Write(doc, new EpubInfo("T")))["EPUB/style.css"].Split('\n').Single(l => l.StartsWith("h1 ", StringComparison.Ordinal));
        foreach (var part in new[] { "small-caps", "underline", "#0000ff" }) Assert.Contains(part, css, StringComparison.Ordinal);
    }

    [Fact]
    public void Notes_link_both_ways()
    {
        var files = Files(EpubFormat.Write(Book(), new EpubInfo("T")));
        var notes = Body(files["EPUB/notes.xhtml"]);
        Assert.Equal(["fn1", "fn2", "en1"], notes.Descendants(H + "div").Select(d => d.Attribute("id")!.Value));
        foreach (var link in notes.Descendants(H + "a").Select(a => a.Attribute("href")!.Value.Split('#')))
            Assert.Contains(Body(files["EPUB/" + link[0]]).Descendants(H + "a"), a => a.Attribute("id")?.Value == link[1] && a.Attribute("href")!.Value.StartsWith("notes.xhtml#", StringComparison.Ordinal));
        Assert.Equal(["1. First", "note"], notes.Descendants(H + "div").First().Elements(H + "p").Select(p => p.Value));
    }

    [Fact]
    public void Formatting_spaces_tables_and_odd_characters_survive()
    {
        var doc = new WpDocument();
        doc.Load(
        [
            .. WpDocument.ToElements("plain plain "), Element.On(Attr.Bold), .. WpDocument.ToElements("bold"), Element.Off(Attr.Bold), Element.Tab, .. WpDocument.ToElements("a  b"),
            Element.Char(0xFFFF), Element.Char(0x1F600), Element.HRt, Element.HRt,
            new Element(CodeKind.TableStart, 2, new TableData(2, null, null, TableBorders.Grid, [2, 0, 1, 1], [0xFF0000, -1, -1, -1], 1)),
            .. WpDocument.ToElements("head"), new Element(CodeKind.Cell), new Element(CodeKind.Cell), .. WpDocument.ToElements("c1"), new Element(CodeKind.Cell), .. WpDocument.ToElements("c2"), new Element(CodeKind.Cell),
            new Element(CodeKind.HorizontalLine), Element.HRt, new Element(CodeKind.TextBox, 1, new TextBoxData("in\nbox", 2)),
        ]);
        var body = Body(Files(EpubFormat.Write(doc, new EpubInfo("T")))["EPUB/chapter1.xhtml"]);
        var first = body.Elements(H + "p").First();
        Assert.Equal("plain plain bold\u2003a\u00a0 b\U0001F600", first.Value);
        Assert.Equal("bold", first.Element(H + "b")!.Value);
        Assert.Equal("\u00a0", body.Elements(H + "p").ElementAt(1).Value);
        var table = body.Element(H + "table")!;
        Assert.Equal("2", table.Element(H + "thead")!.Descendants(H + "th").Single().Attribute("colspan")!.Value);
        Assert.Equal(["c1", "c2"], table.Element(H + "tbody")!.Descendants(H + "td").Select(d => d.Value));
        Assert.Single(body.Elements(H + "hr"));
        Assert.Equal(["in", "box"], body.Element(H + "div")!.Elements(H + "p").Select(p => p.Value));
    }

    [Fact]
    public void An_empty_document_and_a_blank_title_still_make_a_book()
    {
        var files = Files(EpubFormat.Write(new WpDocument(), new EpubInfo(" ")));
        Assert.Contains("<dc:title>Untitled</dc:title>", files["EPUB/package.opf"], StringComparison.Ordinal);
        Assert.Single(Body(files["EPUB/nav.xhtml"]).Descendants(H + "a"));
    }

    [Theory]
    [InlineData("en", true)]
    [InlineData("fr-CA", true)]
    [InlineData("", false)]
    [InlineData("English", false)]
    public void Language_tags_are_checked(string tag, bool valid) => Assert.Equal(valid, EpubFormat.IsLanguage(tag));
}
