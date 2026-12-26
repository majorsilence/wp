using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>What an eBook says about itself.</summary>
/// <param name="Title">The title.</param>
/// <param name="Author">The author, or empty.</param>
/// <param name="Language">The language tag, such as "en" or "fr-CA".</param>
/// <param name="Cover">A PNG, JPEG or GIF picture for the cover, or null.</param>
public sealed record EpubInfo(string Title, string Author = "", string Language = "en", byte[]? Cover = null);

/// <summary>
/// Writes an eBook (EPUB 3). A book has no fixed pages: headers, footers, columns, margins and paper size are left out, sizes
/// are relative so the reader can change them, and notes are links to a chapter of their own.
/// </summary>
public static class EpubFormat
{
    private static readonly XNamespace H = "http://www.w3.org/1999/xhtml";
    private static readonly XNamespace Ops = "http://www.idpf.org/2007/ops";
    private static readonly XNamespace Opf = "http://www.idpf.org/2007/opf";
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";

    /// <summary>Gets whether a language tag has the usual form (a 2 or 3 letter language, then optional parts).</summary>
    public static bool IsLanguage(string tag) => System.Text.RegularExpressions.Regex.IsMatch(tag, "^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$");

    /// <summary>Gets whether a picture can be a cover: a PNG, JPEG or GIF file.</summary>
    public static bool IsCover(byte[] bytes) => PictureData.PixelSize(bytes) is not null && DocxFormat.ImageExtension(bytes) != "bmp";

    /// <summary>
    /// Writes a document as .epub. A new chapter starts at each heading of the highest level used; a heading is a paragraph
    /// that looks like one of the document's styles named "Heading 1" to "Heading 6".
    /// </summary>
    /// <param name="doc">The document.</param>
    /// <param name="info">The title and so on.</param>
    /// <param name="toPng">Turns a drawing or BMP picture into a PNG file; without it such pictures are left out.</param>
    public static byte[] Write(WpDocument doc, EpubInfo info, Func<PictureData, byte[]?>? toPng = null) => new Writer(doc, info, toPng).Write();

    private sealed record Heading(int Level, string Text, string File, string Id);

    private sealed class Writer(WpDocument doc, EpubInfo info, Func<PictureData, byte[]?>? toPng)
    {
        private readonly List<ExportParagraph> all = [.. ExportModel.Build(doc).Where(p => !p.InContents)];   // an eBook has its own contents
        private readonly Dictionary<string, string> classes = [];
        private readonly List<(string File, XElement Body)> chapters = [];
        private readonly List<Heading> headings = [];
        private readonly List<(string Name, byte[] Bytes)> images = [];
        private readonly List<XElement> footnotes = [];
        private readonly List<XElement> endnotes = [];
        private TextState body = new();
        private string file = "";

        public byte[] Write()
        {
            // What most of the text looks like is the book's own style; only what differs from it is written on runs.
            body = all.SelectMany(p => p.Runs).Where(r => r.Text.Length > 0)
                .GroupBy(r => (r.State.FontName, r.State.FontSize))
                .MaxBy(g => g.Sum(r => r.Text.Length))?.First().State.Clone() ?? new TextState(doc.InitialFontName, doc.InitialFontSize);
            body.Attributes = 0;
            body.Color = 0;

            var top = all.Select(HeadingLevel).Where(l => l > 0).DefaultIfEmpty(0).Min();
            StartChapter();
            for (var i = 0; i < all.Count;)
            {
                var p = all[i];
                if (p.TableId >= 0)
                {
                    var table = all.Skip(i).TakeWhile(x => x.TableId == p.TableId).ToList();
                    chapters[^1].Body.Add(Table(table));
                    i += table.Count;
                }
                else if (p.Box is { } box)
                {
                    var lines = all.Skip(i).TakeWhile(x => x.Box == p.Box && x.TableId < 0).ToList();
                    chapters[^1].Body.Add(new XElement(H + "div", new XAttribute("class", "box"),
                        new XAttribute("style", $"margin-left: {Percent(box.Left)}; margin-right: {Percent(box.Right)}"), lines.Select(x => Paragraph(x, 0))));
                    i += lines.Count;
                }
                else
                {
                    var level = HeadingLevel(p);
                    if (level > 0 && level == top && chapters[^1].Body.HasElements) StartChapter();
                    if (p.Rule) chapters[^1].Body.Add(new XElement(H + "hr"));
                    if (!p.Rule || p.Runs.Count > 0) chapters[^1].Body.Add(Paragraph(p, level));
                    i++;
                }
            }

            return Package();
        }

        private void StartChapter()
        {
            file = "chapter" + Number(chapters.Count + 1) + ".xhtml";
            chapters.Add((file, new XElement(H + "body")));
        }

        // ---- paragraphs --------------------------------------------------------------------------------------------------

        private int HeadingLevel(ExportParagraph p)
        {
            if (p.TableId >= 0 || p.Box is not null || PlainText(p).Length == 0) return 0;
            for (var level = 1; level <= 6; level++)
                if (doc.Styles.TryGetValue("Heading " + Number(level), out var style) && p.Runs.Where(r => r.Text.Trim().Length > 0).All(r => Marks.SameLook(r.State, style)))
                    return level;
            return 0;
        }

        private static string PlainText(ExportParagraph p) => string.Join(' ', string.Concat(p.Runs.Select(r => r.Text)).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        private XElement Paragraph(ExportParagraph p, int level)
        {
            var element = new XElement(H + (level > 0 ? "h" + Number(level) : "p"));
            var css = new StringBuilder();
            var align = p.Justification switch { Justification.Center => "center", Justification.Right => "right", Justification.Full or Justification.FullAllLines => "justify", _ => null };
            if (align is not null) css.Append("text-align: ").Append(align).Append("; ");
            if (Math.Abs(p.LineSpacing - 1) > 0.001) css.Append("line-height: ").Append(Number(p.LineSpacing * 1.2)).Append("; ");
            if (p.IndentLeft != 0) css.Append("margin-left: ").Append(Percent(p.IndentLeft)).Append("; ");
            if (p.IndentRight != 0) css.Append("margin-right: ").Append(Percent(p.IndentRight)).Append("; ");
            if (p.FirstLine != 0) css.Append("text-indent: ").Append(Percent(p.FirstLine)).Append("; ");
            if (p.PageBreakBefore && chapters[^1].Body.HasElements) css.Append("break-before: page; ");
            if (css.Length > 0) element.Add(new XAttribute("class", Class("p", css.ToString())));
            if (level > 0)
            {
                var id = "h" + Number(headings.Count + 1);
                element.Add(new XAttribute("id", id));
                headings.Add(new Heading(level, PlainText(p), file, id));
            }

            foreach (var run in p.Runs) element.Add(Run(run, level > 0 ? doc.Styles["Heading " + Number(level)] : body));
            if (!element.Nodes().Any()) element.Add("\u00a0");   // an empty line keeps its height
            return element;
        }

        private object? Run(ExportRun run, TextState around)
        {
            if (run.Equation is { } equation) return EquationXml.ToMathMl(equation) is var math && Equation.PlainText(Equation.Parse(equation.Source).Root).Length > 0 ? math : null;
            if (run.Field is { } field) run = run with { Text = field.PlainText };
            if (run.Picture is { } picture) return Picture(picture);
            if (run.Note is { } note) return NoteReference(note, run.Endnote);
            if (run.Text.Length == 0) return null;

            var s = run.State;
            object content = Spaced(Clean(run.Text));
            bool Extra(int attribute) => s.Has(attribute) && !around.Has(attribute);
            var css = new StringBuilder();
            if (s.FontName != around.FontName) css.Append("font-family: ").Append(Family(s.FontName)).Append("; ");
            // Superscript and subscript get their smaller size from their own element.
            var size = SizeOf(s) / SizeOf(around);
            if (Math.Abs(size - 1) > 0.01) css.Append("font-size: ").Append(Number(size)).Append("em; ");
            if (s.Color != around.Color) css.Append(CultureInfo.InvariantCulture, $"color: #{s.Color & 0xFFFFFF:x6}; ");
            else if (Extra(Attr.Redline)) css.Append("color: #c00000; ");
            if (Extra(Attr.SmallCaps)) css.Append("font-variant: small-caps; ");
            var lines = (Extra(Attr.Underline) || Extra(Attr.DoubleUnderline) ? "underline " : "") + (Extra(Attr.Strikeout) ? "line-through " : "") + (Extra(Attr.DoubleUnderline) ? "double " : "");
            if (lines.Length > 0) css.Append("text-decoration: ").Append(lines.TrimEnd()).Append("; ");
            if (around.Has(Attr.Bold) && !s.Has(Attr.Bold)) css.Append("font-weight: normal; ");
            if (around.Has(Attr.Italic) && !s.Has(Attr.Italic)) css.Append("font-style: normal; ");
            if (css.Length > 0) content = new XElement(H + "span", new XAttribute("class", Class("t", css.ToString())), content);
            if (Extra(Attr.Bold)) content = new XElement(H + "b", content);
            if (Extra(Attr.Italic)) content = new XElement(H + "i", content);
            if (Extra(Attr.Superscript)) content = new XElement(H + "sup", content);
            else if (Extra(Attr.Subscript)) content = new XElement(H + "sub", content);
            return content;
        }

        private static double SizeOf(TextState s)
        {
            var plain = s.Clone();
            plain.Attributes &= ~((1u << Attr.Superscript) | (1u << Attr.Subscript));
            return Math.Max(plain.EffectiveSize, 1);
        }

        // Readers fold white space: a tab becomes a wide space, and of several spaces all but the last do not fold.
        private static string Spaced(string text)
        {
            var sb = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
                sb.Append(text[i] switch { '\t' => '\u2003', '\n' or '\r' => ' ', ' ' when (i + 1 < text.Length && text[i + 1] == ' ') || i == 0 && text.Length == 1 => text.Length == 1 ? ' ' : '\u00a0', var c => c });
            return sb.ToString();
        }

        private static string Clean(string text)
        {
            var sb = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                if (i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], text[i])) sb.Append(text[i]).Append(text[++i]);
                else if (XmlConvert.IsXmlChar(text[i])) sb.Append(text[i]);
            }

            return sb.ToString();
        }

        // ---- notes -------------------------------------------------------------------------------------------------------

        private XElement NoteReference(string note, bool endnote)
        {
            var list = endnote ? endnotes : footnotes;
            var kind = endnote ? "en" : "fn";
            var n = Number(list.Count + 1);
            var label = endnote ? Roman(list.Count + 1) : n;
            var lines = Clean(note).Split('\n');
            list.Add(new XElement(H + "div", new XAttribute("id", kind + n), new XAttribute("class", "note"),
                lines.Select((line, i) => new XElement(H + "p",
                    i > 0 ? null : new XElement(H + "a", new XAttribute("href", file + "#" + kind + "ref" + n), label + "."),
                    (i > 0 ? "" : " ") + Spaced(line)))));
            return new XElement(H + "sup", new XElement(H + "a", new XAttribute(Ops + "type", "noteref"),
                new XAttribute("href", "notes.xhtml#" + kind + n), new XAttribute("id", kind + "ref" + n), label));
        }

        private static string Roman(int n)
        {
            var sb = new StringBuilder();
            foreach (var (value, symbol) in new[] { (1000, "m"), (900, "cm"), (500, "d"), (400, "cd"), (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i") })
                while (n >= value) { sb.Append(symbol); n -= value; }
            return sb.ToString();
        }

        private XElement Notes()
        {
            XElement? Section(List<XElement> notes, string title, string type) => notes.Count == 0 ? null
                : new XElement(H + "section", new XAttribute(Ops + "type", type), new XElement(H + "h2", title), notes);
            return new XElement(H + "body", Section(footnotes, "Footnotes", "footnotes"), Section(endnotes, "Endnotes", "endnotes"));
        }

        // ---- pictures and tables -----------------------------------------------------------------------------------------

        private XElement? Picture(PictureData picture)
        {
            var bytes = picture.Drawing is null && DocxFormat.ImageExtension(picture.Bytes) != "bmp" ? picture.Bytes : toPng?.Invoke(picture);
            if (bytes is null) return null;
            var at = images.FindIndex(x => ReferenceEquals(x.Bytes, bytes));
            if (at < 0)
            {
                at = images.Count;
                images.Add(("image" + Number(at + 1) + "." + DocxFormat.ImageExtension(bytes), bytes));
            }

            return new XElement(H + "img", new XAttribute("src", images[at].Name), new XAttribute("alt", "Picture " + Number(at + 1)),
                new XAttribute("style", "width: " + Percent(picture.Width / 72)));
        }

        private XElement Table(List<ExportParagraph> paragraphs)
        {
            var first = paragraphs[0];
            var cols = first.TableCols;
            var widths = first.TableWidths is { } own && own.Length == cols ? own : [.. Enumerable.Repeat(doc.Page.TextWidth / cols, cols)];
            var total = Math.Max(widths.Sum(), 0.01);
            var kind = first.TableBorders switch { TableBorders.Grid => "grid", TableBorders.Outside => "outside", _ => "plain" };
            var table = new XElement(H + "table", new XAttribute("class", kind), new XAttribute("style", "width: " + Percent(total)),
                new XElement(H + "colgroup", widths.Select(w => new XElement(H + "col", new XAttribute("style", "width: " + Number(w / total * 100) + "%")))));
            var headerRows = Math.Min(first.TableDef?.HeaderRows ?? 0, first.TableRows);
            var head = headerRows > 0 ? new XElement(H + "thead") : null;
            var rest = new XElement(H + "tbody");
            var byCell = paragraphs.ToLookup(p => p.Cell);
            for (var row = 0; row < first.TableRows; row++)
            {
                var tr = new XElement(H + "tr");
                for (var c = 0; c < cols; c++)
                {
                    var cell = row * cols + c;
                    var span = Math.Min(first.TableDef?.SpanOf(cell) ?? 1, cols - c);
                    var rowSpan = first.TableDef?.RowSpanOf(cell) ?? 1;
                    if (span == 0 || rowSpan == 0) continue;   // covered by a joined cell
                    var td = new XElement(H + (row < headerRows ? "th" : "td"));
                    if (span > 1) td.Add(new XAttribute("colspan", span));
                    if (rowSpan > 1) td.Add(new XAttribute("rowspan", rowSpan));
                    if (first.TableDef?.FillOf(cell) is >= 0 and var rgb) td.Add(new XAttribute("style", string.Create(CultureInfo.InvariantCulture, $"background-color: #{rgb:x6}")));
                    td.Add(byCell[cell].Select(p => Paragraph(p, 0)));
                    tr.Add(td);
                }

                (row < headerRows ? head! : rest).Add(tr);
            }

            if (head is not null) table.Add(head);
            if (rest.HasElements) table.Add(rest);
            return table;
        }

        // ---- stylesheet --------------------------------------------------------------------------------------------------

        private string Class(string prefix, string css)
        {
            if (!classes.TryGetValue(css, out var name)) classes[css] = name = prefix + Number(classes.Count + 1);
            return name;
        }

        private string Percent(double inches) => Number(Math.Clamp(inches / doc.Page.TextWidth * 100, -100, 100)) + "%";

        private static string Family(string name)
        {
            var quoted = new StringBuilder("\"");
            foreach (var c in Clean(name).Where(c => !char.IsControl(c))) quoted.Append(c is '"' or '\\' ? "\\" : "").Append(c);
            var generic = name.Contains("Courier", StringComparison.OrdinalIgnoreCase) || name.Contains("Mono", StringComparison.OrdinalIgnoreCase) ? "monospace"
                : name.Contains("Arial", StringComparison.OrdinalIgnoreCase) || name.Contains("Helvetica", StringComparison.OrdinalIgnoreCase) || name.Contains("Sans", StringComparison.OrdinalIgnoreCase) || name.Contains("Calibri", StringComparison.OrdinalIgnoreCase) ? "sans-serif" : "serif";
            return quoted.Append("\", ").Append(generic).ToString();
        }

        private string Stylesheet()
        {
            var css = new StringBuilder();
            css.Append("body { font-family: ").Append(Family(body.FontName)).Append("; }\n");
            css.Append("p { margin: 0; }\n");
            foreach (var level in headings.Select(h => h.Level).Distinct().Order())
            {
                var s = doc.Styles["Heading " + Number(level)];
                css.Append(CultureInfo.InvariantCulture, $"h{level} {{ font-family: {Family(s.FontName)}; font-size: {Number(SizeOf(s) / SizeOf(body))}em; font-weight: {(s.Has(Attr.Bold) ? "bold" : "normal")}; font-style: {(s.Has(Attr.Italic) ? "italic" : "normal")}; {More(s)}margin: 0.8em 0 0.4em 0; break-after: avoid; }}\n");
            }

            // Black is left to the reader, whose page may be dark.
            static string More(TextState s)
            {
                var lines = (s.Has(Attr.Underline) || s.Has(Attr.DoubleUnderline) ? "underline " : "") + (s.Has(Attr.Strikeout) ? "line-through " : "") + (s.Has(Attr.DoubleUnderline) ? "double " : "");
                return (s.Color != 0 ? string.Create(CultureInfo.InvariantCulture, $"color: #{s.Color & 0xFFFFFF:x6}; ") : s.Has(Attr.Redline) ? "color: #c00000; " : "")
                    + (s.Has(Attr.SmallCaps) ? "font-variant: small-caps; " : "") + (lines.Length > 0 ? "text-decoration: " + lines.TrimEnd() + "; " : "");
            }

            css.Append("img { max-width: 100%; }\n.cover { text-align: center; }\n.note { margin-bottom: 0.5em; }\n");
            css.Append(".box { border: 1px solid; padding: 0.3em; }\n");
            css.Append("table { border-collapse: collapse; max-width: 100%; }\nth, td { padding: 0.2em 0.4em; vertical-align: top; text-align: left; font-weight: inherit; }\n");
            css.Append(".grid th, .grid td, .outside { border: 1px solid; }\n");
            foreach (var (rule, name) in classes) css.Append('.').Append(name).Append(" { ").Append(rule).Append("}\n");
            return css.ToString();
        }

        // ---- package -----------------------------------------------------------------------------------------------------

        private string Title => Clean(info.Title).Trim() is { Length: > 0 } title ? title : "Untitled";

        private string Page(string title, XElement bodyElement)
        {
            var html = new XElement(H + "html", new XAttribute(XNamespace.Xmlns + "epub", Ops), new XAttribute("lang", info.Language), new XAttribute(XNamespace.Xml + "lang", info.Language),
                new XElement(H + "head", new XElement(H + "title", title), new XElement(H + "link", new XAttribute("rel", "stylesheet"), new XAttribute("type", "text/css"), new XAttribute("href", "style.css"))),
                bodyElement);
            // White space between elements would show up in the text, so none is added.
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE html>\n" + html.ToString(SaveOptions.DisableFormatting);
        }

        // Headings as nested lists. A level that skips one (Heading 1 then Heading 3) nests one deep all the same.
        private XElement Contents()
        {
            var root = new XElement(H + "ol");
            var open = new Stack<(int Level, XElement List)>([(0, root)]);
            foreach (var h in headings)
            {
                while (open.Count > 1 && open.Peek().Level >= h.Level) open.Pop();
                var item = new XElement(H + "li", new XElement(H + "a", new XAttribute("href", h.File + "#" + h.Id), Clean(h.Text)));
                var (_, list) = open.Peek();
                if (list.Name != H + "ol")
                {
                    // The parent is a list item: its list is made when the first heading under it turns up.
                    if (list.Element(H + "ol") is not { } sub) list.Add(sub = new XElement(H + "ol"));
                    list = sub;
                }

                list.Add(item);
                open.Push((h.Level, item));
            }

            // Text before the first heading, and a book without any, is reached by the title.
            if (headings.Count == 0 || headings[0].File != chapters[0].File)
                root.AddFirst(new XElement(H + "li", new XElement(H + "a", new XAttribute("href", chapters[0].File), Title)));
            if (footnotes.Count + endnotes.Count > 0) root.Add(new XElement(H + "li", new XElement(H + "a", new XAttribute("href", "notes.xhtml"), "Notes")));
            return new XElement(H + "body", new XElement(H + "nav", new XAttribute(Ops + "type", "toc"), new XAttribute("id", "toc"), new XElement(H + "h1", "Contents"), root));
        }

        private byte[] Package()
        {
            var manifest = new XElement(Opf + "manifest");
            var spine = new XElement(Opf + "spine");
            var files = new List<(string Name, byte[] Bytes)>();
            void Put(string id, string name, string type, byte[] bytes, string? properties = null, bool read = false)
            {
                files.Add((name, bytes));
                manifest.Add(new XElement(Opf + "item", new XAttribute("id", id), new XAttribute("href", name), new XAttribute("media-type", type), properties is null ? null : new XAttribute("properties", properties)));
                if (read) spine.Add(new XElement(Opf + "itemref", new XAttribute("idref", id)));
            }

            const string Xhtml = "application/xhtml+xml";
            if (info.Cover is { } cover)
            {
                var extension = DocxFormat.ImageExtension(cover);
                Put("cover-image", "cover." + extension, DocxFormat.ImageMime(extension), cover, "cover-image");
                Put("cover", "cover.xhtml", Xhtml, Utf8(Page(Title, new XElement(H + "body", new XElement(H + "div", new XAttribute("class", "cover"),
                    new XElement(H + "img", new XAttribute("src", "cover." + extension), new XAttribute("alt", "Cover")))))), read: true);
            }

            foreach (var (name, content) in chapters)
            {
                if (!content.HasElements) content.Add(new XElement(H + "p", "\u00a0"));
                Put(Path.GetFileNameWithoutExtension(name), name, Xhtml, Utf8(Page(headings.FirstOrDefault(h => h.File == name)?.Text is { } text ? Clean(text) : Title, content)), content.Descendants(EquationXml.Ml + "math").Any() ? "mathml" : null, read: true);
            }

            if (footnotes.Count + endnotes.Count > 0) Put("notes", "notes.xhtml", Xhtml, Utf8(Page("Notes", Notes())), read: true);
            Put("nav", "nav.xhtml", Xhtml, Utf8(Page("Contents", Contents())), "nav");
            Put("css", "style.css", "text/css", Utf8(Stylesheet()));
            foreach (var (name, bytes) in images) Put(Path.GetFileNameWithoutExtension(name), name, DocxFormat.ImageMime(Path.GetExtension(name)[1..]), bytes);

            var package = new XElement(Opf + "package", new XAttribute("version", "3.0"), new XAttribute("unique-identifier", "id"), new XAttribute(XNamespace.Xml + "lang", info.Language),
                new XElement(Opf + "metadata", new XAttribute(XNamespace.Xmlns + "dc", Dc),
                    new XElement(Dc + "identifier", new XAttribute("id", "id"), "urn:uuid:" + Guid.NewGuid()),
                    new XElement(Dc + "title", Title),
                    new XElement(Dc + "language", info.Language),
                    Clean(info.Author).Trim() is { Length: > 0 } author ? new XElement(Dc + "creator", author) : null,
                    new XElement(Opf + "meta", new XAttribute("property", "dcterms:modified"), DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture))),
                manifest, spine);

            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                void Add(string name, byte[] bytes, CompressionLevel level = CompressionLevel.Optimal)
                {
                    using var s = zip.CreateEntry(name, level).Open();
                    s.Write(bytes);
                }

                // The format requires this entry first and not compressed.
                Add("mimetype", "application/epub+zip"u8.ToArray(), CompressionLevel.NoCompression);
                Add("META-INF/container.xml", Utf8("<?xml version=\"1.0\" encoding=\"UTF-8\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"EPUB/package.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>"));
                Add("EPUB/package.opf", Utf8("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" + package));
                foreach (var (name, bytes) in files) Add("EPUB/" + name, bytes);
            }

            return stream.ToArray();
        }

        private static byte[] Utf8(string text) => new UTF8Encoding(false).GetBytes(text);

        private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
