using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Writes and reads Office Open XML (.docx) documents: paragraphs, runs with character formatting, tabs, page breaks and page setup.</summary>
public static class DocxFormat
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    /// <summary>Writes a document as .docx.</summary>
    /// <param name="doc">The document.</param>
    /// <param name="rasterize">Turns a picture that is a drawing into a PNG file; without it such pictures are left out.</param>
    public static byte[] Write(WpDocument doc, Func<PictureData, byte[]?>? rasterize = null)
    {
        var body = new XElement(W + "body");
        var notes = new List<string>();
        var endnotes = new List<string>();
        var images = new List<PictureData>();
        var textWidthTwips = (int)Math.Round(doc.Page.TextWidth * 1440);
        var bookmarks = 0;
        var fieldCount = 0;
        var boxCount = 0;
        XElement MakePara(ExportParagraph p)
        {
            var pPr = new XElement(W + "pPr");
            if (p.PageBreakBefore) pPr.Add(new XElement(W + "pageBreakBefore"));
            if (p.Box is { } box)
            {
                var edge = new Func<string, XElement>(n => new XElement(W + n, new XAttribute(W + "val", "single"), new XAttribute(W + "sz", 6), new XAttribute(W + "space", 4), new XAttribute(W + "color", "000000")));
                pPr.Add(new XElement(W + "pBdr", edge("top"), edge("left"), edge("bottom"), edge("right")));
            }

            if (p.Rule) pPr.Add(new XElement(W + "pBdr", new XElement(W + "bottom", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", 6), new XAttribute(W + "space", 1), new XAttribute(W + "color", "000000"))));
            if ((p.TabStops ?? doc.Page.TabStops) is { Count: > 0 } stops)
                pPr.Add(new XElement(W + "tabs", stops.Select(t => new XElement(W + "tab", new XAttribute(W + "val", t.Kind switch { TabKind.Center => "center", TabKind.Right => "right", TabKind.DecimalPoint => "decimal", _ => "left" }), new XAttribute(W + "pos", (int)Math.Round(t.At * 1440))))));
            else if (p.RightTab)
                pPr.Add(new XElement(W + "tabs", new XElement(W + "tab", new XAttribute(W + "val", "right"), new XAttribute(W + "pos", textWidthTwips))));
            if (Math.Abs(p.LineSpacing - 1) > 0.001)
                pPr.Add(new XElement(W + "spacing", new XAttribute(W + "line", (int)Math.Round(p.LineSpacing * 240)), new XAttribute(W + "lineRule", "auto")));
            if (p.Box is not null || p.IndentLeft != 0 || p.IndentRight != 0 || p.FirstLine != 0)
            {
                var (left, right) = p.Box ?? (p.IndentLeft, p.IndentRight);
                var ind = new XElement(W + "ind", new XAttribute(W + "left", (int)Math.Round(left * 1440)), new XAttribute(W + "right", (int)Math.Round(right * 1440)));
                if (p.FirstLine != 0) ind.Add(new XAttribute(W + (p.FirstLine < 0 ? "hanging" : "firstLine"), (int)Math.Round(Math.Abs(p.FirstLine) * 1440)));
                pPr.Add(ind);
            }

            var jc = p.Justification switch { Justification.Center => "center", Justification.Right => "right", Justification.Full or Justification.FullAllLines => "both", _ => null };
            if (jc is not null) pPr.Add(new XElement(W + "jc", new XAttribute(W + "val", jc)));
            var para = new XElement(W + "p");
            if (pPr.HasElements) para.Add(pPr);
            if (p.ColumnBreakBefore) para.Add(new XElement(W + "r", new XElement(W + "br", new XAttribute(W + "type", "column"))));
            // Word sets an equation large only when it has the paragraph to itself.
            var alone = p.Runs.All(r => r.Equation is not null || r.Mark is not null || string.IsNullOrWhiteSpace(r.Text) && r.Field is null && r.Note is null && r.Picture is null) && p.Runs.Count(r => r.Equation is not null) == 1;
            foreach (var run in p.Runs)
            {
                if (run.Equation is { } equation)
                {
                    var math = EquationXml.ToOffice(Equation.Parse(equation.Source).Root, EquationRun(run.State));
                    para.Add(equation.Display && alone
                        ? new XElement(EquationXml.M + "oMathPara", new XElement(EquationXml.M + "oMathParaPr", new XElement(EquationXml.M + "jc", new XAttribute(EquationXml.M + "val", jc is "center" or "right" ? jc : "left"))), math)
                        : math);
                    continue;
                }

                if (run.Picture is { } shown)
                {
                    if (shown.ForExport(rasterize) is { } picture) 
                    {
                        images.Add(picture);
                        var drawing = DrawingRun(picture, images.Count);
                        if (run.Side > 0) FloatXml.Anchor(drawing, picture, picture.Width, run.Side, p, doc.Page);
                        para.Add(drawing);
                    }

                    continue;
                }

                if (run.Box is { } floating)
                {
                    var drawing = TextBoxXml.ToWord(floating, 10000 + ++boxCount, run.State.EffectiveSize, line => { var held = new XElement(W + "p"); AddRun(held, run with { Text = line }); return held; });
                    FloatXml.Anchor(drawing, floating, floating.Width * 72, run.Side, p, doc.Page);
                    para.Add(drawing);
                    continue;
                }

                if (run.Mark is { } mark) { AddMark(para, mark, ref bookmarks); continue; }
                if (run.Field is { } field)
                {
                    var holder = new XElement("holder");
                    AddRun(holder, run with { Text = "x" });
                    var inner = holder.Elements().First();
                    inner.Remove();
                    para.Add(FormFieldXml.ToWord(field, 1000 + ++fieldCount, inner));
                    continue;
                }
                if (run.Note is null) { AddRun(para, run); continue; }
                var list = run.Endnote ? endnotes : notes;
                list.Add(run.Note);
                para.Add(new XElement(W + "r", new XElement(W + "rPr", new XElement(W + "vertAlign", new XAttribute(W + "val", "superscript"))),
                    new XElement(W + (run.Endnote ? "endnoteReference" : "footnoteReference"), new XAttribute(W + "id", list.Count + 1))));
            }

            return para;
        }

        var all = ExportModel.Build(doc, floatBoxes: true);
        var sectionEnds = new List<(XElement After, int Columns, ColumnSettings? Own)>();   // where the number of columns changes
        var (columns, ownColumns) = (all[0].Columns, all[0].ColumnSettings);
        for (var i = 0; i < all.Count; i++)
        {
            var p = all[i];
            if ((p.Columns != columns || p.ColumnSettings != ownColumns) && body.Elements().LastOrDefault() is { } last)
            {
                // A section ends with a paragraph that holds its settings; a table cannot, so one follows it.
                if (last.Name != W + "p") body.Add(last = LowParagraph());
                sectionEnds.Add((last, columns, ownColumns));
            }

            (columns, ownColumns) = (p.Columns, p.ColumnSettings);
            if (p.TableId < 0) { body.Add(MakePara(p)); continue; }
            var group = all.Skip(i).TakeWhile(x => x.TableId == p.TableId).ToList();
            if (p.ColumnBreakBefore)
            {
                // A cell cannot hold a column break.
                var holder = LowParagraph();
                holder.Add(new XElement(W + "r", new XElement(W + "br", new XAttribute(W + "type", "column"))));
                body.Add(holder);
                p.ColumnBreakBefore = false;
            }

            i += group.Count - 1;
            var widths = Enumerable.Range(0, p.TableCols).Select(c => p.TableWidths is { } tw ? (int)Math.Round(tw[c] * 1440) : textWidthTwips / p.TableCols).ToArray();
            var borders = new XElement(W + "tblBorders");
            foreach (var edge in new[] { "top", "left", "bottom", "right", "insideH", "insideV" })
                borders.Add(new XElement(W + edge, new XAttribute(W + "val", p.TableBorders == TableBorders.None || (p.TableBorders == TableBorders.Outside && edge.StartsWith("inside", StringComparison.Ordinal)) ? "nil" : "single"), new XAttribute(W + "sz", 4), new XAttribute(W + "space", 0), new XAttribute(W + "color", "000000")));
            var tbl = new XElement(W + "tbl", new XElement(W + "tblPr", new XElement(W + "tblW", new XAttribute(W + "w", widths.Sum()), new XAttribute(W + "type", "dxa")), borders),
                new XElement(W + "tblGrid", widths.Select(w => new XElement(W + "gridCol", new XAttribute(W + "w", w)))));
            for (var row = 0; row < p.TableRows; row++)
            {
                var tr = new XElement(W + "tr");
                if (row < (p.TableDef?.HeaderRows ?? 0)) tr.Add(new XElement(W + "trPr", new XElement(W + "tblHeader")));
                for (var c = 0; c < p.TableCols; c++)
                {
                    var span = p.TableDef?.SpanOf(row * p.TableCols + c) ?? 1;
                    if (span == 0) continue;   // covered by the joined cell before it
                    span = Math.Min(span, p.TableCols - c);
                    var rowSpan = p.TableDef?.RowSpanOf(row * p.TableCols + c) ?? 1;
                    var tcPr = new XElement(W + "tcPr", new XElement(W + "tcW", new XAttribute(W + "w", Enumerable.Range(c, span).Sum(k => widths[k])), new XAttribute(W + "type", "dxa")));
                    if (span > 1) tcPr.Add(new XElement(W + "gridSpan", new XAttribute(W + "val", span)));
                    if (rowSpan != 1) tcPr.Add(new XElement(W + "vMerge", rowSpan > 1 ? new XAttribute(W + "val", "restart") : null));
                    if (p.TableDef?.FillOf(row * p.TableCols + c) is >= 0 and var rgb) tcPr.Add(new XElement(W + "shd", new XAttribute(W + "val", "clear"), new XAttribute(W + "color", "auto"), new XAttribute(W + "fill", rgb.ToString("X6", CultureInfo.InvariantCulture))));
                    var tc = new XElement(W + "tc", tcPr);
                    var cellParas = group.Where(x => x.Cell == row * p.TableCols + c).ToList();
                    foreach (var cp in cellParas) tc.Add(MakePara(cp));
                    if (cellParas.Count == 0) tc.Add(new XElement(W + "p"));
                    tr.Add(tc);
                }

                tbl.Add(tr);
            }

            body.Add(tbl);
        }

        if (body.Elements().LastOrDefault()?.Name == W + "tbl") body.Add(new XElement(W + "p"));

        var pg = doc.Page;
        // These formats are written with one of each: a header first defined partway through is used for the whole.
        var (header, headerB, footer, footerB) = (pg.Header ?? HeaderChange.First(doc, 0), pg.HeaderB ?? HeaderChange.First(doc, 1), pg.Footer ?? HeaderChange.First(doc, 2), pg.FooterB ?? HeaderChange.First(doc, 3));
        Func<double, int> tw = inches => (int)Math.Round(inches * 1440);
        XNamespace r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var evenOdd = headerB is not null || footerB is not null;
        XElement Section(int count, ColumnSettings? own, bool continuous)
        {
            var sect = new XElement(W + "sectPr");
            if (header is not null) sect.Add(new XElement(W + "headerReference", new XAttribute(W + "type", "default"), new XAttribute(r + "id", "rIdHdr")));
            if (footer is not null) sect.Add(new XElement(W + "footerReference", new XAttribute(W + "type", "default"), new XAttribute(r + "id", "rIdFtr")));
            if (headerB is not null) sect.Add(new XElement(W + "headerReference", new XAttribute(W + "type", "even"), new XAttribute(r + "id", "rIdHdr2")));
            if (footerB is not null) sect.Add(new XElement(W + "footerReference", new XAttribute(W + "type", "even"), new XAttribute(r + "id", "rIdFtr2")));
            if (continuous) sect.Add(new XElement(W + "type", new XAttribute(W + "val", "continuous")));
            sect.Add(
                new XElement(W + "pgSz", new XAttribute(W + "w", tw(pg.Width)), new XAttribute(W + "h", tw(pg.Height))),
                new XElement(W + "pgMar", new XAttribute(W + "top", tw(pg.Top)), new XAttribute(W + "right", tw(pg.Right)), new XAttribute(W + "bottom", tw(pg.Bottom)),
                    new XAttribute(W + "left", tw(pg.Left)), new XAttribute(W + "header", 720), new XAttribute(W + "footer", 720), new XAttribute(W + "gutter", 0)));
            if (pg.PleadingLines > 0)
            {
                // Word numbers the lines there are, not fixed places on the paper.
                XElement Border(string side, string style) => new(W + side, new XAttribute(W + "val", style), new XAttribute(W + "sz", 4), new XAttribute(W + "space", 4), new XAttribute(W + "color", "000000"));
                sect.Add(new XElement(W + "pgBorders", new XAttribute(W + "offsetFrom", "text"), Border("left", "double"), Border("right", "single")),
                    new XElement(W + "lnNumType", new XAttribute(W + "countBy", 1), new XAttribute(W + "restart", "newPage")));
            }

            if (own is not null)
                sect.Add(new XElement(W + "cols", new XAttribute(W + "num", count), new XAttribute(W + "equalWidth", 0),
                    own.Widths.Select((w, k) => new XElement(W + "col", new XAttribute(W + "w", tw(w)), k < own.Gaps.Count ? new XAttribute(W + "space", tw(own.Gaps[k])) : null))));
            else if (count > 1) sect.Add(new XElement(W + "cols", new XAttribute(W + "num", count), new XAttribute(W + "space", tw(pg.ColumnGap))));
            return sect;
        }

        for (var i = 0; i < sectionEnds.Count; i++)
        {
            var (after, count, own) = sectionEnds[i];
            if (after.Element(W + "pPr") is not { } pPr) after.AddFirst(pPr = new XElement(W + "pPr"));
            pPr.Add(Section(count, own, i > 0));
        }

        body.Add(Section(columns, ownColumns, sectionEnds.Count > 0));
        if (pg.PleadingLines > 0) body.AddFirst(Bookmark(ref bookmarks, PleadingBookmark + pg.PleadingLines.ToString(CultureInfo.InvariantCulture)));

        var document = new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), new XElement(W + "document", new XAttribute(XNamespace.Xmlns + "w", W), new XAttribute(XNamespace.Xmlns + "r", r), body.Descendants(EquationXml.M + "oMath").Any() ? new XAttribute(XNamespace.Xmlns + "m", EquationXml.M) : null, body));
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            Add(zip, "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" + string.Concat(images.Select(x => ImageExtension(x.Bytes)).Distinct().Select(x => $"<Default Extension=\"{x}\" ContentType=\"{ImageMime(x)}\"/>")) + "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/><Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>" + (header is null ? "" : "<Override PartName=\"/word/header1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.header+xml\"/>") + (footer is null ? "" : "<Override PartName=\"/word/footer1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml\"/>") + (headerB is null ? "" : "<Override PartName=\"/word/header2.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.header+xml\"/>") + (footerB is null ? "" : "<Override PartName=\"/word/footer2.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml\"/>") + ("<Override PartName=\"/word/settings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml\"/>") + "</Types>");
            Add(zip, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
            Add(zip, "word/document.xml", document.Declaration + Environment.NewLine + document.Root);
            Add(zip, "word/styles.xml", StyleXml.DocxPart(doc.Styles));
            {
                Add(zip, "word/_rels/document.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rIdSty\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>"
                    + (header is null ? "" : "<Relationship Id=\"rIdHdr\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/header\" Target=\"header1.xml\"/>")
                    + (footer is null ? "" : "<Relationship Id=\"rIdFtr\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer\" Target=\"footer1.xml\"/>")
                    + (headerB is null ? "" : "<Relationship Id=\"rIdHdr2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/header\" Target=\"header2.xml\"/>")
                    + (footerB is null ? "" : "<Relationship Id=\"rIdFtr2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer\" Target=\"footer2.xml\"/>")
                    + ("<Relationship Id=\"rIdSet\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings\" Target=\"settings.xml\"/>")
                    + string.Concat(images.Select((x, k) => $"<Relationship Id=\"rIdImg{k + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"media/image{k + 1}.{ImageExtension(x.Bytes)}\"/>"))
                    + (notes.Count == 0 ? "" : "<Relationship Id=\"rIdFn\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/footnotes\" Target=\"footnotes.xml\"/>")
                    + (endnotes.Count == 0 ? "" : "<Relationship Id=\"rIdEn\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/endnotes\" Target=\"endnotes.xml\"/>") + "</Relationships>");
                if (header is not null) Add(zip, "word/header1.xml", HeaderFooterPart("hdr", header));
                if (footer is not null) Add(zip, "word/footer1.xml", HeaderFooterPart("ftr", footer));
                if (headerB is not null) Add(zip, "word/header2.xml", HeaderFooterPart("hdr", headerB));
                if (footerB is not null) Add(zip, "word/footer2.xml", HeaderFooterPart("ftr", footerB));
                // Programs differ in how far apart they take the tab stops to be when the file does not say.
                Add(zip, "word/settings.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:settings xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" + $"<w:defaultTabStop w:val=\"{tw(pg.TabInterval)}\"/>" + (evenOdd ? "<w:evenAndOddHeaders/>" : "") + "</w:settings>");
                if (notes.Count > 0) Add(zip, "word/footnotes.xml", FootnotesPart(notes, "footnote"));
                if (endnotes.Count > 0) Add(zip, "word/endnotes.xml", FootnotesPart(endnotes, "endnote"));
                for (var k = 0; k < images.Count; k++) AddBytes(zip, $"word/media/image{k + 1}.{ImageExtension(images[k].Bytes)}", images[k].Bytes);
            }
        }

        return ms.ToArray();
    }

    // What Word has no code for is kept as bookmarks, which it leaves alone.
    private const string PleadingBookmark = "_WPpleading_";
    private const string TableBookmark = "_WPtable_";

    // A paragraph too low to see, for what a table cannot say itself: the end of a section, or a column break.
    private static XElement LowParagraph() => new(W + "p", new XElement(W + "pPr",
        new XElement(W + "spacing", new XAttribute(W + "before", 0), new XAttribute(W + "after", 0), new XAttribute(W + "line", 20), new XAttribute(W + "lineRule", "exact"))));

    private static bool IsLow(XElement p) => p.Element(W + "pPr")?.Element(W + "spacing") is { } spacing && spacing.Attribute(W + "lineRule")?.Value == "exact"
        && int.TryParse(spacing.Attribute(W + "line")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var line) && line <= 20 && string.IsNullOrEmpty(p.Value);

    private static XElement[] Bookmark(ref int count, string name)
    {
        var id = new XAttribute(W + "id", 1000 + count++);
        return [new XElement(W + "bookmarkStart", id, new XAttribute(W + "name", name)), new XElement(W + "bookmarkEnd", id)];
    }

    // Marked text is a TC or TA field, as Word marks it.
    private static void AddMark(XElement para, MarkData mark, ref int bookmarks)
    {
        if (mark.Kind is MarkKind.TableStart or MarkKind.TableEnd)
        {
            // A bookmark name must be the only one of its kind in the document.
            para.Add(Bookmark(ref bookmarks, TableBookmark + (mark.Kind == MarkKind.TableStart ? "start" : "end") + mark.Category.ToString(CultureInfo.InvariantCulture) + "_" + bookmarks.ToString(CultureInfo.InvariantCulture)));
            return;
        }

        static string Quote(string s) => "\"" + Clean(s).Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
        var category = mark.Category.ToString(CultureInfo.InvariantCulture);
        var code = mark.Kind == MarkKind.Contents ? " TC " + Quote(mark.Text) + " \\l " + category + " "
            : " TA \\l " + Quote(mark.Text) + (mark.ShortForm.Length > 0 ? " \\s " + Quote(mark.ShortForm) : "") + " \\c " + category + " ";
        XElement Part(string type) => new(W + "r", new XElement(W + "fldChar", new XAttribute(W + "fldCharType", type)));
        para.Add(Part("begin"), new XElement(W + "r", new XElement(W + "instrText", new XAttribute(XNamespace.Xml + "space", "preserve"), code)), Part("end"));
    }

    // Reads the instruction of a TC or TA field.
    private static MarkData? ReadMark(string code)
    {
        var words = new List<string>();
        for (var i = 0; i < code.Length;)
        {
            if (char.IsWhiteSpace(code[i])) { i++; continue; }
            var word = new StringBuilder();
            if (code[i] == '"')
            {
                for (i++; i < code.Length && code[i] != '"'; i++) word.Append(code[i] == '\\' && i + 1 < code.Length ? code[++i] : code[i]);
                i++;
            }
            else for (; i < code.Length && !char.IsWhiteSpace(code[i]); i++) word.Append(code[i]);
            words.Add(word.ToString());
        }

        string Switch(string name) => words.IndexOf(name) is >= 0 and var at && at + 1 < words.Count ? words[at + 1] : "";
        int Number(string name) => int.TryParse(Switch(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? Math.Clamp(n, 1, 16) : 1;
        return words.FirstOrDefault()?.ToUpperInvariant() switch
        {
            "TC" when words.Count > 1 => new MarkData(MarkKind.Contents, words[1], Category: Number("\\l")),
            "TA" when (Switch("\\l") is { Length: > 0 } l ? l : Switch("\\s")) is { Length: > 0 } text => new MarkData(MarkKind.Authority, text, Switch("\\s"), Number("\\c")),
            _ => null,
        };
    }

    internal static string ImageExtension(byte[] b)
        => b.Length > 3 && b[0] == 0x89 ? "png" : b.Length > 3 && b[0] == 0xFF ? "jpeg" : b.Length > 3 && b[0] == 'G' ? "gif" : "bmp";

    internal static string ImageMime(string ext) => ext switch { "png" => "image/png", "jpeg" => "image/jpeg", "gif" => "image/gif", _ => "image/bmp" };

    private static void AddBytes(ZipArchive zip, string name, byte[] content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var s = entry.Open();
        s.Write(content);
    }

    private static XElement EquationRun(TextState s)
    {
        var rPr = new XElement(W + "rPr", new XElement(W + "rFonts", new XAttribute(W + "ascii", "Cambria Math"), new XAttribute(W + "hAnsi", "Cambria Math")));
        if (s.Color != 0) rPr.Add(new XElement(W + "color", new XAttribute(W + "val", (s.Color & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture))));
        rPr.Add(new XElement(W + "sz", new XAttribute(W + "val", (int)Math.Round(s.EffectiveSize * 2))));
        return rPr;
    }

    private static XElement DrawingRun(PictureData pic, int n)
    {
        XNamespace wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
        XNamespace a = "http://schemas.openxmlformats.org/drawingml/2006/main";
        XNamespace pc = "http://schemas.openxmlformats.org/drawingml/2006/picture";
        XNamespace r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var cx = (long)Math.Round(pic.Width * 12700);
        var cy = (long)Math.Round(pic.Height * 12700);
        return new XElement(W + "r", new XElement(W + "drawing",
            new XElement(wp + "inline", new XAttribute("distT", 0), new XAttribute("distB", 0), new XAttribute("distL", 0), new XAttribute("distR", 0),
                new XElement(wp + "extent", new XAttribute("cx", cx), new XAttribute("cy", cy)),
                new XElement(wp + "docPr", new XAttribute("id", n), new XAttribute("name", "Picture " + n)),
                new XElement(a + "graphic", new XAttribute(XNamespace.Xmlns + "a", a),
                    new XElement(a + "graphicData", new XAttribute("uri", pc.NamespaceName),
                        new XElement(pc + "pic", new XAttribute(XNamespace.Xmlns + "pic", pc),
                            new XElement(pc + "nvPicPr", new XElement(pc + "cNvPr", new XAttribute("id", n), new XAttribute("name", "img" + n)), new XElement(pc + "cNvPicPr")),
                            new XElement(pc + "blipFill", new XElement(a + "blip", new XAttribute(r + "embed", "rIdImg" + n)), new XElement(a + "stretch", new XElement(a + "fillRect"))),
                            new XElement(pc + "spPr", new XElement(a + "xfrm", new XElement(a + "off", new XAttribute("x", 0), new XAttribute("y", 0)), new XElement(a + "ext", new XAttribute("cx", cx), new XAttribute("cy", cy))),
                                new XElement(a + "prstGeom", new XAttribute("prst", "rect"), new XElement(a + "avLst")))))))));
    }

    private static string FootnotesPart(List<string> notes, string kind)
    {
        var root = new XElement(W + kind + "s", new XAttribute(XNamespace.Xmlns + "w", W));
        root.Add(new XElement(W + kind, new XAttribute(W + "type", "separator"), new XAttribute(W + "id", 0), new XElement(W + "p", new XElement(W + "r", new XElement(W + "separator")))));
        root.Add(new XElement(W + kind, new XAttribute(W + "type", "continuationSeparator"), new XAttribute(W + "id", 1), new XElement(W + "p", new XElement(W + "r", new XElement(W + "continuationSeparator")))));
        for (var i = 0; i < notes.Count; i++)
        {
            root.Add(new XElement(W + kind, new XAttribute(W + "id", i + 2),
                new XElement(W + "p",
                    new XElement(W + "r", new XElement(W + "rPr", new XElement(W + "vertAlign", new XAttribute(W + "val", "superscript"))), new XElement(W + kind + "Ref")),
                    new XElement(W + "r", new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), " " + Clean(notes[i]))))));
        }

        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + root;
    }

    private static string HeaderFooterPart(string root, HeaderFooter hf)
    {
        var jc = hf.Alignment switch { Justification.Center => "center", Justification.Right => "right", _ => "left" };
        var element = new XElement(W + root, new XAttribute(XNamespace.Xmlns + "w", W));
        foreach (var line in hf.Text.Split('\n'))
        {
            var p = new XElement(W + "p", new XElement(W + "pPr", new XElement(W + "jc", new XAttribute(W + "val", jc))));
            var parts = line.Split(HeaderFooter.PageNumber);
            for (var i = 0; i < parts.Length; i++)
            {
                if (i > 0) p.Add(new XElement(W + "fldSimple", new XAttribute(W + "instr", "PAGE"), new XElement(W + "r", new XElement(W + "t", "1"))));
                if (parts[i].Length > 0) p.Add(new XElement(W + "r", new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), Clean(parts[i]))));
            }

            element.Add(p);
        }

        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + element;
    }

    private static HeaderFooter? ReadHeaderFooterPart(ZipArchive zip, XElement sect, string referenceName, string type = "default")
    {
        XNamespace r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var id = sect.Elements(W + referenceName).FirstOrDefault(e => (e.Attribute(W + "type")?.Value ?? "default") == type)?.Attribute(r + "id")?.Value;
        if (id is null) return null;
        var rels = zip.GetEntry("word/_rels/document.xml.rels");
        if (rels is null) return null;
        XDocument relDoc;
        using (var s = rels.Open()) relDoc = XDocument.Load(s);
        var target = relDoc.Descendants().FirstOrDefault(e => e.Attribute("Id")?.Value == id)?.Attribute("Target")?.Value;
        var entry = target is null ? null : zip.GetEntry("word/" + target.TrimStart('/').Replace("word/", "", StringComparison.Ordinal));
        if (entry is null) return null;
        XDocument part;
        using (var s = entry.Open()) part = XDocument.Load(s);
        var lines = new List<string>();
        var alignment = Justification.Left;
        foreach (var p in part.Root!.Elements(W + "p"))
        {
            var sb = new StringBuilder();
            var inField = false;
            var pageSeen = false;
            foreach (var e in p.Descendants())
            {
                if (e.Name == W + "fldSimple")
                {
                    if (e.Attribute(W + "instr")?.Value.Contains("PAGE", StringComparison.OrdinalIgnoreCase) == true) sb.Append(HeaderFooter.PageNumber);
                }
                else if (e.Name == W + "fldChar")
                {
                    var t = e.Attribute(W + "fldCharType")?.Value;
                    if (t == "begin") { inField = true; pageSeen = false; }
                    else if (t == "end") inField = false;
                }
                else if (e.Name == W + "instrText")
                {
                    if (e.Value.Contains("PAGE", StringComparison.OrdinalIgnoreCase) && !pageSeen) { sb.Append(HeaderFooter.PageNumber); pageSeen = true; }
                }
                else if (e.Name == W + "t" && !inField && !e.Ancestors(W + "fldSimple").Any()) sb.Append(e.Value);
                else if (e.Name == W + "tab") sb.Append(' ');
            }

            lines.Add(sb.ToString());
            alignment = p.Element(W + "pPr")?.Element(W + "jc")?.Attribute(W + "val")?.Value switch { "center" => Justification.Center, "right" => Justification.Right, _ => Justification.Left };
        }

        var text = string.Join("\n", lines).Trim('\n', ' ');
        return text.Length == 0 ? null : new HeaderFooter(text, alignment);
    }

    private static void AddRun(XElement para, ExportRun run)
    {
        var s = run.State;
        var rPr = new XElement(W + "rPr");
        if (s.FontName != TextState.DefaultFont) rPr.Add(new XElement(W + "rFonts", new XAttribute(W + "ascii", s.FontName), new XAttribute(W + "hAnsi", s.FontName)));
        if (s.Has(Attr.Bold)) rPr.Add(new XElement(W + "b"));
        if (s.Has(Attr.Italic)) rPr.Add(new XElement(W + "i"));
        if (s.Has(Attr.Strikeout)) rPr.Add(new XElement(W + "strike"));
        if (s.Has(Attr.SmallCaps)) rPr.Add(new XElement(W + "smallCaps"));
        if (s.Color != 0) rPr.Add(new XElement(W + "color", new XAttribute(W + "val", (s.Color & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture))));
        rPr.Add(new XElement(W + "sz", new XAttribute(W + "val", (int)Math.Round(s.EffectiveSize * 2))));
        if (s.Has(Attr.Underline) || s.Has(Attr.DoubleUnderline))
            rPr.Add(new XElement(W + "u", new XAttribute(W + "val", s.Has(Attr.DoubleUnderline) ? "double" : "single")));
        if (s.Has(Attr.Superscript)) rPr.Add(new XElement(W + "vertAlign", new XAttribute(W + "val", "superscript")));
        else if (s.Has(Attr.Subscript)) rPr.Add(new XElement(W + "vertAlign", new XAttribute(W + "val", "subscript")));

        var r = new XElement(W + "r", rPr);
        var sb = new StringBuilder();
        void FlushText()
        {
            if (sb.Length == 0) return;
            r.Add(new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), Clean(sb.ToString())));
            sb.Clear();
        }

        foreach (var c in run.Text)
        {
            if (c == '\t') { FlushText(); r.Add(new XElement(W + "tab")); }
            else sb.Append(c);
        }

        FlushText();
        para.Add(r);
    }

    // XML 1.0 cannot hold most control characters.
    internal static string Clean(string s) => new(s.Where(c => c >= ' ' || c is '\t' or '\n' or '\r').ToArray());

    private static void Add(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var s = entry.Open();
        s.Write(new UTF8Encoding(false).GetBytes(content));
    }

    // A paragraph whose one stop is a right one at the margin: how a flush right is written.
    private static bool IsFlushRight(XElement? pPr, PageSetup page)
        => pPr?.Element(W + "tabs")?.Elements(W + "tab").ToList() is [var tab] && tab.Attribute(W + "val")?.Value is "right"
            && double.TryParse(tab.Attribute(W + "pos")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var twips) && twips / 1440 >= page.TextWidth - 0.05;

    /// <summary>Reads a .docx. Text, character formatting, tabs, justification, page breaks and page setup are kept; everything else (tables, pictures, styles) is not.</summary>
    public static WpDocument Read(byte[] data)
    {
        using var zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        var entry = zip.GetEntry("word/document.xml") ?? throw new InvalidDataException("Not a Word document: word/document.xml is missing.");
        XDocument xml;
        using (var s = entry.Open())
            xml = XDocument.Load(s);
        var body = xml.Root?.Element(W + "body") ?? throw new InvalidDataException("The document has no body.");

        var doc = new WpDocument();
        var items = new List<Element>();
        var state = new TextState();
        var first = true;
        var footnoteTexts = new Dictionary<string, string>();
        if (zip.GetEntry("word/styles.xml") is { } styleEntry)
        {
            XDocument styleDoc;
            using (var ss = styleEntry.Open()) styleDoc = XDocument.Load(ss);
            if (StyleXml.ReadDocx(styleDoc) is { } named) { doc.Styles.Clear(); foreach (var (k, v) in named) doc.Styles[k] = v; }
        }

        if (zip.GetEntry("word/footnotes.xml") is { } fnEntry)
        {
            XDocument fnDoc;
            using (var s = fnEntry.Open()) fnDoc = XDocument.Load(s);
            foreach (var fn in fnDoc.Descendants(W + "footnote"))
            {
                var id = fn.Attribute(W + "id")?.Value;
                if (id is null || fn.Attribute(W + "type") is not null) continue;
                footnoteTexts[id] = string.Concat(fn.Descendants(W + "t").Select(t => t.Value)).Trim();
            }
        }

        var relTargets = new Dictionary<string, string>();
        if (zip.GetEntry("word/_rels/document.xml.rels") is { } relEntry)
        {
            XDocument relDoc;
            using (var s = relEntry.Open()) relDoc = XDocument.Load(s);
            foreach (var rel in relDoc.Descendants())
                if (rel.Attribute("Id")?.Value is { } rid && rel.Attribute("Target")?.Value is { } target) relTargets[rid] = target;
        }

        var fields = new Stack<StringBuilder>();
        var endnoteTexts = new Dictionary<string, string>();
        if (zip.GetEntry("word/endnotes.xml") is { } enEntry)
        {
            XDocument enDoc;
            using (var s = enEntry.Open()) enDoc = XDocument.Load(s);
            foreach (var en in enDoc.Descendants(W + "endnote"))
            {
                var id = en.Attribute(W + "id")?.Value;
                if (id is null || en.Attribute(W + "type") is not null) continue;
                endnoteTexts[id] = string.Concat(en.Descendants(W + "t").Select(t => t.Value)).Trim();
            }
        }

        if (body.Element(W + "sectPr") is { } sect)
        {
            double Inches(XElement? e, string a, double dflt) => e?.Attribute(W + a)?.Value is { } v && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var t) ? t / 1440 : dflt;
            var sz = sect.Element(W + "pgSz");
            var mar = sect.Element(W + "pgMar");
            doc.Page.Width = Inches(sz, "w", 8.5);
            doc.Page.Height = Inches(sz, "h", 11);
            doc.Page.Left = Inches(mar, "left", 1);
            doc.Page.Right = Inches(mar, "right", 1);
            doc.Page.Top = Inches(mar, "top", 1);
            doc.Page.Bottom = Inches(mar, "bottom", 1);
            doc.Page.Header = ReadHeaderFooterPart(zip, sect, "headerReference");
            doc.Page.Footer = ReadHeaderFooterPart(zip, sect, "footerReference");
            doc.Page.HeaderB = ReadHeaderFooterPart(zip, sect, "headerReference", "even");
            doc.Page.FooterB = ReadHeaderFooterPart(zip, sect, "footerReference", "even");
        }

        if (zip.GetEntry("word/settings.xml") is { } settingsEntry)
        {
            using var s = settingsEntry.Open();
            if (double.TryParse(XDocument.Load(s).Root?.Element(W + "defaultTabStop")?.Attribute(W + "val")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var distance) && distance > 0) doc.Page.TabInterval = Math.Clamp(distance / 1440, 0.1, 4);
        }

        // A section's settings come with its last paragraph; they are used where it starts.
        var codes = new LayoutCodes(doc, items);
        var sectionSettings = new Queue<XElement>(Blocks(body).Where(b => b.Name == W + "p").Select(b => b.Element(W + "pPr")?.Element(W + "sectPr")).OfType<XElement>());
        if (body.Element(W + "sectPr") is { } lastSection) sectionSettings.Enqueue(lastSection);
        var inCell = false;
        XElement? starts = null;   // the section the next paragraph or table starts
        void NextSection() => starts = sectionSettings.TryDequeue(out var next) ? next : null;
        NextSection();

        void StartSection(XElement section)
        {
            var type = section.Element(W + "type")?.Attribute(W + "val")?.Value ?? "nextPage";
            if (type != "continuous") codes.Break(type == "nextColumn" ? CodeKind.ColumnBreak : CodeKind.HardPage);
        }

        void SetColumns(XElement section)
        {
            starts = null;
            var cols = section.Element(W + "cols");
            double Of(XElement? e, string name, double otherwise) => double.TryParse(e?.Attribute(W + name)?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var twips) ? twips / 1440 : otherwise;
            var own = cols?.Attribute(W + "equalWidth")?.Value is "0" or "false" or "off" ? cols.Elements(W + "col").ToList() : [];
            var count = own.Count > 0 ? own.Count : int.TryParse(cols?.Attribute(W + "num")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : 1;
            codes.Columns(count, Of(cols, "space", 0.5), own.Count > 0 ? [.. own.Select(c => Of(c, "w", 0))] : null, own.Count > 0 ? [.. own.SkipLast(1).Select(c => Of(c, "space", 0))] : null);
        }

        void SwitchFont(XElement? rPr, bool name)
        {
            SwitchAttributes(items, state, Attributes(rPr));
            var size = rPr?.Element(W + "sz")?.Attribute(W + "val")?.Value;
            if (size is not null && double.TryParse(size, NumberStyles.Float, CultureInfo.InvariantCulture, out var half) && half > 0 && Math.Abs(half / 2 - state.FontSize) > 0.01)
            {
                items.Add(new Element(CodeKind.FontSize, (int)Math.Round(half * 50)));
                state.FontSize = half / 2;
            }

            if (name && rPr?.Element(W + "rFonts")?.Attribute(W + "ascii")?.Value is { } font && font != state.FontName)
            {
                items.Add(new Element(CodeKind.Font, 0, font));
                state.FontName = font;
            }
        }

        void ReadPara(XElement p)
        {
            if (!first) items.Add(Element.HRt);
            first = false;
            var began = items.Count;
            var pPr = p.Element(W + "pPr");
            if (starts is not null && !inCell) StartSection(starts);
            if (pPr?.Element(W + "pageBreakBefore") is { } breaks && breaks.Attribute(W + "val")?.Value is not ("0" or "false") && !inCell) codes.Break(CodeKind.HardPage);
            if (starts is not null && !inCell) SetColumns(starts);
            if (pPr?.Element(W + "pBdr")?.Element(W + "bottom") is not null && !p.Elements(W + "r").Any()) items.Add(new Element(CodeKind.HorizontalLine));
            var ind = pPr?.Element(W + "pBdr") is null ? pPr?.Element(W + "ind") : null;
            double Twips(params string[] names) => names.Select(n => ind?.Attribute(W + n)?.Value).FirstOrDefault(v => v is not null) is { } v && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var t) ? t / 1440 : 0;
            var (indent, firstLine, indentRight) = (Twips("left", "start"), Twips("firstLine") - Twips("hanging"), Twips("right", "end"));
            var stops = new List<TabStop>();
            // A lone right stop at the margin is how a flush right is written, not a stop of the user's.
            var flush = IsFlushRight(pPr, codes.Page);
            foreach (var t in flush ? [] : pPr?.Element(W + "tabs")?.Elements(W + "tab") ?? [])
            {
                TabKind? kind = t.Attribute(W + "val")?.Value switch { "left" or "start" or null => TabKind.Left, "center" => TabKind.Center, "right" or "end" => TabKind.Right, "decimal" => TabKind.DecimalPoint, _ => null };
                if (kind is { } k && int.TryParse(t.Attribute(W + "pos")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var twips) && twips > 0) stops.Add(new TabStop(twips / 1440.0, k));
            }
            codes.Tabs(stops, indent != 0 || firstLine != 0 || p.Descendants(W + "tab").Any(t => t.Parent?.Name == W + "r"));
            IndentCodes(items, codes.Page, indent, firstLine, indentRight);

            var jc = pPr?.Element(W + "jc")?.Attribute(W + "val")?.Value;
            var just = jc switch { "center" => Justification.Center, "right" => Justification.Right, "both" => Justification.Full, _ => Justification.Left };
            if (just != state.Justification)
            {
                items.Add(new Element(CodeKind.Justification, (int)just));
                state.Justification = just;
            }

            var line = pPr?.Element(W + "spacing")?.Attribute(W + "line")?.Value;
            if (line is not null && int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l240) && l240 > 0)
            {
                var spacing = Math.Round(l240 / 240.0 * 100);
                if (Math.Abs(spacing - state.LineSpacing * 100) > 0.5)
                {
                    items.Add(new Element(CodeKind.LineSpacing, (int)spacing));
                    state.LineSpacing = spacing / 100;
                }
            }

            var toMargin = IsFlushRight(pPr, codes.Page);
            foreach (var r in p.Descendants().Where(x => FormFieldXml.IsField(x) || x.Name == W + "r" || x.Name == W + "bookmarkStart" || x.Name == EquationXml.M + "oMath"))
            {
                if (r.Ancestors().TakeWhile(a => a != p).Any(a => FormFieldXml.IsField(a) || a.Name == W + "txbxContent")) continue;   // the field or box has its text
                if (r.Name == W + "r" && TextBoxXml.FromWord(r, doc.Page, inCell) is { } box)
                {
                    SwitchFont(box.Font, true);
                    items.Add(box.Box);
                    continue;
                }

                if (r.Name == EquationXml.M + "oMath")
                {
                    var source = Equation.ToSource(EquationXml.FromOffice(r));
                    if (source.Length == 0) continue;
                    if (double.TryParse(r.Descendants(W + "sz").FirstOrDefault()?.Attribute(W + "val")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var halves) && halves > 0 && Math.Abs(halves / 2 - state.FontSize) > 0.01)
                    {
                        items.Add(new Element(CodeKind.FontSize, (int)Math.Round(halves * 50)));
                        state.FontSize = halves / 2;
                    }

                    items.Add(new Element(CodeKind.Equation, 0, new EquationData(source, r.Parent?.Name == EquationXml.M + "oMathPara")));
                    continue;
                }

                if (r.Name == W + "bookmarkStart")
                {
                    if (r.Attribute(W + "name")?.Value is { } mark && mark.StartsWith(TableBookmark, StringComparison.Ordinal))
                        items.Add(new Element(CodeKind.Mark, 0, new MarkData(mark.Contains("start", StringComparison.Ordinal) ? MarkKind.TableStart : MarkKind.TableEnd, Category: mark.Contains("1_", StringComparison.Ordinal) ? 1 : 0)));
                    continue;
                }

                if (r.Element(W + "footnoteReference") is { } fref)
                {
                    var key = fref.Attribute(W + "id")?.Value;
                    items.Add(new Element(CodeKind.Footnote, 0, key is not null && footnoteTexts.TryGetValue(key, out var note) ? note : ""));
                    continue;
                }

                if (r.Descendants().FirstOrDefault(x => x.Name.LocalName == "blip") is { } blip)
                {
                    var embed = blip.Attributes().FirstOrDefault(x => x.Name.LocalName == "embed")?.Value;
                    var extent = r.Descendants().FirstOrDefault(x => x.Name.LocalName == "extent");
                    if (embed is not null && relTargets.TryGetValue(embed, out var mediaPath) && zip.GetEntry("word/" + mediaPath.TrimStart('/').Replace("word/", "", StringComparison.Ordinal)) is { } media)
                    {
                        using var ms = new MemoryStream();
                        using (var s = media.Open()) s.CopyTo(ms);
                        var bytes = ms.ToArray();
                        double Pt(string attr) => double.TryParse(extent?.Attribute(attr)?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var emu) ? emu / 12700 : 0;
                        var pic = PictureData.FromBytes(bytes, double.MaxValue);
                        if (pic is not null)
                        {
                            if (Pt("cx") > 0 && Pt("cy") > 0) pic = pic with { Width = Pt("cx"), Height = Pt("cy") };
                            var place = inCell ? default : FloatXml.FromWord(r, pic.Height, doc.Page);
                            items.Add(new Element(CodeKind.Picture, place.Side, pic.At(place)));
                        }
                    }

                    continue;
                }

                if (r.Element(W + "endnoteReference") is { } eref)
                {
                    var key = eref.Attribute(W + "id")?.Value;
                    items.Add(new Element(CodeKind.Footnote, 1, key is not null && endnoteTexts.TryGetValue(key, out var enote) ? enote : ""));
                    continue;
                }

                var field = r.Name == W + "sdt" ? FormFieldXml.FromWord(r) : null;
                var rPr = field is null ? r.Element(W + "rPr") : r.Element(W + "sdtContent")?.Descendants(W + "r").FirstOrDefault()?.Element(W + "rPr");
                SwitchFont(rPr, field?.Kind != FormFieldKind.CheckBox);
                if (field is not null) { items.Add(new Element(CodeKind.FormField, 0, field)); continue; }
                foreach (var part in r.Elements())
                {
                    if (part.Name == W + "fldChar")
                    {
                        var type = part.Attribute(W + "fldCharType")?.Value;
                        if (type == "begin") fields.Push(new StringBuilder());
                        else if (type == "end" && fields.TryPop(out var code) && ReadMark(code.ToString()) is { } marked) items.Add(new Element(CodeKind.Mark, 0, marked));
                    }
                    else if (part.Name == W + "instrText" && fields.TryPeek(out var open)) open.Append(part.Value);
                    else if (part.Name == W + "t") items.AddRange(WpDocument.ToElements(part.Value.Replace("\n", " ", StringComparison.Ordinal)));
                    else if (part.Name == W + "tab") items.Add(toMargin ? new Element(CodeKind.FlushRight) : Element.Tab);
                    else if (part.Name == W + "br" && part.Attribute(W + "type")?.Value == "page") items.Add(Element.HPg);
                    else if (part.Name == W + "br" && part.Attribute(W + "type")?.Value == "column" && !inCell)
                    {
                        // At the start of a paragraph the break stands for the end of the one before.
                        if (began > 0 && items[began - 1].Kind == CodeKind.HardReturn && items.Skip(began).All(e => e.Kind is CodeKind.Columns or CodeKind.TabSet or CodeKind.Justification or CodeKind.LineSpacing or CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.Font or CodeKind.FontSize or CodeKind.Color)) items[began - 1] = new Element(CodeKind.ColumnBreak);
                        else items.Add(new Element(CodeKind.ColumnBreak));
                    }
                }
            }
        }

        // A content control may hold whole paragraphs and tables.
        static IEnumerable<XElement> Blocks(XElement parent) => parent.Elements().SelectMany(e => e.Name == W + "sdt" ? e.Element(W + "sdtContent") is { } content ? Blocks(content) : [] : [e]);
        foreach (var child in Blocks(body))
        {
            if (child.Name == W + "p")
            {
                if (IsLow(child) && child.Descendants(W + "br").SingleOrDefault()?.Attribute(W + "type")?.Value == "column")
                {
                    if (!first) items.Add(Element.HRt);
                    codes.Break(CodeKind.ColumnBreak);
                    first = true;   // the table takes its place
                }
                else if (!first || !IsLow(child) || child.Element(W + "pPr")?.Element(W + "sectPr") is null) ReadPara(child);

                if (child.Element(W + "pPr")?.Element(W + "sectPr") is not null) NextSection();
            }
            else if (child.Name == W + "tbl")
            {
                var rows = child.Elements(W + "tr").ToList();
                static int SpanOfTc(XElement tc) => int.TryParse(tc.Element(W + "tcPr")?.Element(W + "gridSpan")?.Attribute(W + "val")?.Value, out var g) ? Math.Max(1, g) : 1;
                var cols = rows.Count == 0 ? 0 : rows.Max(r => r.Elements(W + "tc").Sum(SpanOfTc));
                if (cols == 0) continue;
                if (!first) items.Add(Element.HRt);
                if (starts is not null) StartSection(starts);
                if (rows[0].Elements(W + "tc").FirstOrDefault()?.Element(W + "p")?.Element(W + "pPr")?.Element(W + "pageBreakBefore") is { } breaks && breaks.Attribute(W + "val")?.Value is not ("0" or "false")) codes.Break(CodeKind.HardPage);
                if (starts is not null) SetColumns(starts);
                var grid = child.Element(W + "tblGrid")?.Elements(W + "gridCol").Select(g => double.TryParse(g.Attribute(W + "w")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var tw) ? tw / 1440 : 0).ToArray();
                var tableWidths = grid is { Length: > 0 } && grid.Length == Math.Min(cols, 12) && grid.All(w => w > 0.05) ? grid : null;
                var edges = child.Element(W + "tblPr")?.Element(W + "tblBorders");
                bool Edge(string n) => edges?.Element(W + n)?.Attribute(W + "val")?.Value is { } v && v is not ("nil" or "none");
                var tableBorders = Edge("insideV") || Edge("insideH") ? TableBorders.Grid : Edge("top") || Edge("left") || Edge("bottom") || Edge("right") ? TableBorders.Outside : TableBorders.None;
                var ncols = Math.Min(cols, 12);
                var spans = Enumerable.Repeat(1, rows.Count * ncols).ToArray();
                var fills = Enumerable.Repeat(-1, rows.Count * ncols).ToArray();
                var slots = new List<List<XElement?>>();
                var rowSpans = Enumerable.Repeat(1, rows.Count * ncols).ToArray();
                var joinedDown = new Dictionary<int, int>();   // column: the cell a vertical join started in
                for (var r = 0; r < rows.Count; r++)
                {
                    var rowSlots = new List<XElement?>();
                    foreach (var tc in rows[r].Elements(W + "tc"))
                    {
                        var s = SpanOfTc(tc);
                        var at = rowSlots.Count;
                        rowSlots.Add(tc);
                        for (var k = 1; k < s; k++) rowSlots.Add(null);
                        if (at < ncols) spans[r * ncols + at] = Math.Min(s, ncols - at);
                        for (var k = 1; k < s && at + k < ncols; k++) spans[r * ncols + at + k] = 0;
                        var merge = tc.Element(W + "tcPr")?.Element(W + "vMerge");
                        if (at < ncols && merge is not null && merge.Attribute(W + "val")?.Value != "restart" && joinedDown.TryGetValue(at, out var top) && spans[top] == spans[r * ncols + at])
                        {
                            TableData.JoinDown(spans, rowSpans, ncols, top, r - (top / ncols) + 1);
                            rowSlots[at] = null;   // its text is the joined cell's, which is the first one's
                        }
                        else if (at < ncols && merge is not null) joinedDown[at] = r * ncols + at;
                        else joinedDown.Remove(at);
                        var fillText = tc.Element(W + "tcPr")?.Element(W + "shd")?.Attribute(W + "fill")?.Value;
                        if (at < ncols && fillText is { Length: 6 } && int.TryParse(fillText, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) fills[r * ncols + at] = rgb;
                    }

                    slots.Add(rowSlots);
                }

                var headerRows = rows.TakeWhile(r => r.Element(W + "trPr")?.Element(W + "tblHeader") is not null).Count();
                items.Add(new Element(CodeKind.TableStart, ncols, new TableData(rows.Count, null, tableWidths, tableBorders,
                    spans.All(x => x == 1) ? null : spans, fills.All(x => x < 0) ? null : fills, Math.Min(headerRows, Math.Max(0, rows.Count - 1)),
                    rowSpans.All(x => x == 1) ? null : rowSpans)));
                inCell = true;
                foreach (var rowSlots in slots)
                {
                    for (var c = 0; c < ncols; c++)
                    {
                        first = true;
                        if (c < rowSlots.Count && rowSlots[c] is { } tcEl) foreach (var cp in Blocks(tcEl).Where(b => b.Name == W + "p")) ReadPara(cp);
                        items.Add(new Element(CodeKind.Cell));
                    }
                }

                first = true;
                inCell = false;
            }
        }

        SwitchAttributes(items, state, 0);
        foreach (var name in body.Elements(W + "bookmarkStart").Select(b => b.Attribute(W + "name")?.Value ?? "").Where(n => n.StartsWith(PleadingBookmark, StringComparison.Ordinal)))
            if (int.TryParse(name[PleadingBookmark.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var numbered)) doc.Page.PleadingLines = Math.Min(numbered, 60);
        doc.Load(items);
        return doc;
    }

    private static uint Attributes(XElement? rPr)
    {
        uint a = 0;
        if (rPr is null) return a;
        bool On(string n) => rPr.Element(W + n) is { } e && e.Attribute(W + "val")?.Value is not ("0" or "false");
        if (On("b")) a |= 1u << Attr.Bold;
        if (On("i")) a |= 1u << Attr.Italic;
        if (On("strike")) a |= 1u << Attr.Strikeout;
        if (On("smallCaps")) a |= 1u << Attr.SmallCaps;
        var u = rPr.Element(W + "u")?.Attribute(W + "val")?.Value;
        if (u is not null and not "none") a |= u == "double" ? 1u << Attr.DoubleUnderline : 1u << Attr.Underline;
        var va = rPr.Element(W + "vertAlign")?.Attribute(W + "val")?.Value;
        if (va == "superscript") a |= 1u << Attr.Superscript;
        else if (va == "subscript") a |= 1u << Attr.Subscript;
        return a;
    }

    // Indents as WordPerfect types them: [->Indent] to the stop nearest the indent, then [Back Tab] or [Tab] for the first line.
    internal static void IndentCodes(List<Element> items, PageSetup page, double left, double first, double right)
    {
        var half = Math.Clamp(page.TabInterval, 0.1, 4) / 2;
        double Next(double at) => page.NextTabStop(at * 72) / 72;
        var at = 0.0;
        for (var i = 0; i < 20 && Next(at) <= left + half; i++)
        {
            at = Next(at);
            items.Add(new Element(right > half ? CodeKind.IndentBoth : CodeKind.Indent));
        }

        for (var i = 0; i < 20 && first < 0 && at > Math.Max(0, left + first) + half; i++)
        {
            var back = 0.0;
            for (var stop = Next(0); stop < at - 0.001; stop = Next(stop)) back = stop;
            at = back;
            items.Add(new Element(CodeKind.BackTab));
        }

        for (var i = 0; i < 20 && first > 0 && Next(at) <= left + first + half; i++)
        {
            at = Next(at);
            items.Add(Element.Tab);
        }
    }

    internal static void SwitchAttributes(List<Element> items, TextState state, uint wanted)
    {
        for (var attr = 0; attr < Attr.Count; attr++)
        {
            var has = state.Has(attr);
            var want = (wanted & (1u << attr)) != 0;
            if (has == want) continue;
            items.Add(want ? Element.On(attr) : Element.Off(attr));
            state.Apply(items[^1]);
        }
    }
}

/// <summary>Writes and reads OpenDocument text (.odt) documents with the same coverage as <see cref="DocxFormat"/>.</summary>
public static class OdtFormat
{
    private static string OdtTabType(TabKind kind) => kind switch
    {
        TabKind.Center => " style:type=\"center\"",
        TabKind.Right => " style:type=\"right\"",
        TabKind.DecimalPoint => " style:type=\"char\" style:char=\".\"",
        _ => "",
    };

    private const string Office = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
    private const string Text = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
    private const string Style = "urn:oasis:names:tc:opendocument:xmlns:style:1.0";
    private const string Fo = "urn:oasis:names:tc:opendocument:xmlns:xsl-fo-compatible:1.0";
    private const string Svg = "urn:oasis:names:tc:opendocument:xmlns:svg-compatible:1.0";
    private const string Table = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
    private const string Draw = "urn:oasis:names:tc:opendocument:xmlns:drawing:1.0";
    private const string XLink = "http://www.w3.org/1999/xlink";

    /// <summary>Writes a document as .odt.</summary>
    /// <param name="doc">The document.</param>
    /// <param name="rasterize">Turns a picture that is a drawing into a PNG file; without it such pictures are left out.</param>
    /// <param name="drawEquation">Draws an equation, for its size and for programs that only show its picture.</param>
    public static byte[] Write(WpDocument doc, Func<PictureData, byte[]?>? rasterize = null, EquationDrawer? drawEquation = null)
    {
        var inv = CultureInfo.InvariantCulture;
        var styles = new List<string>();
        var runStyles = new Dictionary<string, string>();
        var body = new StringBuilder();

        string RunStyle(TextState s)
        {
            var props = new StringBuilder();
            props.Append(CultureInfo.InvariantCulture, $" style:font-name=\"{Esc(s.FontName)}\" fo:font-size=\"{s.EffectiveSize.ToString("0.##", inv)}pt\"");
            if (s.Has(Attr.Bold)) props.Append(" fo:font-weight=\"bold\"");
            if (s.Has(Attr.Italic)) props.Append(" fo:font-style=\"italic\"");
            if (s.Has(Attr.Underline)) props.Append(" style:text-underline-style=\"solid\" style:text-underline-type=\"single\"");
            if (s.Has(Attr.DoubleUnderline)) props.Append(" style:text-underline-style=\"solid\" style:text-underline-type=\"double\"");
            if (s.Has(Attr.Strikeout)) props.Append(" style:text-line-through-style=\"solid\"");
            if (s.Has(Attr.SmallCaps)) props.Append(" fo:font-variant=\"small-caps\"");
            if (s.Has(Attr.Superscript)) props.Append(" style:text-position=\"super 58%\"");
            else if (s.Has(Attr.Subscript)) props.Append(" style:text-position=\"sub 58%\"");
            if (s.Color != 0) props.Append(CultureInfo.InvariantCulture, $" fo:color=\"#{s.Color & 0xFFFFFF:X6}\"");
            var key = props.ToString();
            if (!runStyles.TryGetValue(key, out var name))
            {
                name = "T" + (runStyles.Count + 1);
                runStyles[key] = name;
                styles.Add($"<style:style style:name=\"{name}\" style:family=\"text\"><style:text-properties{key}/></style:style>");
            }

            return name;
        }

        var paraStyles = new Dictionary<string, string>();
        string In(double v) => v.ToString("0.####", inv) + "in";
        string ParaStyle(ExportParagraph p)
        {
            var align = p.Justification switch { Justification.Center => "center", Justification.Right => "end", Justification.Full or Justification.FullAllLines => "justify", _ => "start" };
            var attrs = $" fo:text-align=\"{align}\" fo:line-height=\"{(p.LineSpacing * 100).ToString("0.##", inv)}%\"" + (p.PageBreakBefore ? " fo:break-before=\"page\"" : p.ColumnBreakBefore ? " fo:break-before=\"column\"" : "") + (p.Rule ? " fo:border-bottom=\"0.5pt solid #000000\"" : "") + (p.Box is { } bx ? $" fo:border=\"0.5pt solid #000000\" fo:padding=\"0.04in\" fo:margin-left=\"{In(bx.Left)}\" fo:margin-right=\"{In(bx.Right)}\"" : "");
            var left = 0.0;
            if (p.Box is null && (p.IndentLeft != 0 || p.IndentRight != 0 || p.FirstLine != 0))
            {
                left = p.IndentLeft;
                attrs += $" fo:margin-left=\"{In(p.IndentLeft)}\" fo:margin-right=\"{In(p.IndentRight)}\" fo:text-indent=\"{In(p.FirstLine)}\"";
            }

            // OpenDocument counts tab stops from the paragraph's indent, not from the margin.
            var stops = (p.TabStops ?? doc.Page.TabStops).Select(t => t with { At = t.At - (p.Box?.Left ?? left) }).ToList();
            var tabStopsXml = stops.Count == 0 && p.RightTab ? $"<style:tab-stops><style:tab-stop style:position=\"{In(doc.Page.TextWidth - left)}\" style:type=\"right\"/></style:tab-stops>" : stops.Count == 0 ? "" : "<style:tab-stops>" + string.Concat(stops.Select(t => $"<style:tab-stop style:position=\"{In(t.At)}\"{OdtTabType(t.Kind)}/>")) + "</style:tab-stops>";
            var key = attrs + tabStopsXml;
            if (!paraStyles.TryGetValue(key, out var name))
            {
                name = "P" + (paraStyles.Count + 1);
                paraStyles[key] = name;
                styles.Add($"<style:style style:name=\"{name}\" style:family=\"paragraph\"><style:paragraph-properties{attrs}>{tabStopsXml}</style:paragraph-properties></style:style>");
            }

            return name;
        }

        var noteNumber = 0;
        var boxCount = 0;
        var images = new List<PictureData>();
        var equations = new List<EquationData>();
        var controls = new List<XElement>();
        void WriteParagraph(ExportParagraph p)
        {
            body.Append(CultureInfo.InvariantCulture, $"<text:p text:style-name=\"{ParaStyle(p)}\">");
            foreach (var run in p.Runs)
            {
                if (run.Picture is { } shown)
                {
                    if (shown.ForExport(rasterize) is not { } picture) continue;
                    images.Add(picture);
                    var (placing, anchoring) = ("", "text:anchor-type=\"as-char\"");
                    if (run.Side > 0)
                    {
                        (var properties, anchoring) = FloatXml.ToOpenDocument(picture, picture.Width, run.Side, p, doc.Page);
                        placing = $"draw:style-name=\"Fl{images.Count}\" ";
                        styles.Add($"<style:style style:name=\"Fl{images.Count}\" style:family=\"graphic\">{properties}</style:style>");
                    }

                    body.Append(CultureInfo.InvariantCulture, $"<draw:frame {placing}draw:name=\"Image{images.Count}\" {anchoring} svg:width=\"{(picture.Width / 72).ToString("0.####", inv)}in\" svg:height=\"{(picture.Height / 72).ToString("0.####", inv)}in\"><draw:image xlink:href=\"Pictures/img{images.Count}.{DocxFormat.ImageExtension(picture.Bytes)}\" xlink:type=\"simple\" xlink:show=\"embed\" xlink:actuate=\"onLoad\"/></draw:frame>");
                    continue;
                }

                if (run.Box is { } box)
                {
                    var (properties, anchoring) = FloatXml.ToOpenDocument(box, box.Width * 72, run.Side, p, doc.Page);
                    var n = ++boxCount;
                    styles.Add($"<style:style style:name=\"Bx{n}\" style:family=\"graphic\">{properties.Replace("<style:graphic-properties ", "<style:graphic-properties fo:border=\"0.5pt solid #000000\" fo:padding=\"0.05in\" ", StringComparison.Ordinal)}</style:style>");
                    var lines = string.Concat(box.Text.Split('\n').Select(line => $"<text:p><text:span text:style-name=\"{RunStyle(run.State)}\">{SpaceEscape(Esc(DocxFormat.Clean(line)))}</text:span></text:p>"));
                    body.Append(CultureInfo.InvariantCulture, $"<draw:frame draw:style-name=\"Bx{n}\" draw:name=\"Box{n}\" {anchoring} svg:width=\"{In(box.Width)}\"><draw:text-box fo:min-height=\"0.2in\">{lines}</draw:text-box></draw:frame>");
                    continue;
                }

                if (run.Mark is not null) continue;
                if (run.Field is { } field)
                {
                    controls.Add(FormFieldXml.ToOpenDocument(field, controls.Count + 1));
                    var size = run.State.EffectiveSize;
                    var (across, high) = field.Kind == FormFieldKind.CheckBox ? (size, size) : (field.Width * 72, field.Lines * size * 1.2 + 4);
                    if (controls.Count == 1) styles.Add("<style:style style:name=\"FormField\" style:family=\"graphic\"><style:graphic-properties style:vertical-pos=\"from-top\" style:vertical-rel=\"baseline\"/></style:style>");
                    body.Append(CultureInfo.InvariantCulture, $"<text:span text:style-name=\"{RunStyle(run.State)}\"><draw:control draw:style-name=\"FormField\" text:anchor-type=\"as-char\" svg:y=\"{In((0.25 * size - high) / 72)}\" svg:width=\"{In(across / 72)}\" svg:height=\"{In(high / 72)}\" draw:control=\"{FormFieldXml.ControlId(controls.Count)}\"/></text:span>");
                    continue;
                }

                if (run.Equation is { } equation)
                {
                    // An object of its own within the file, with a picture for programs that do not draw formulas themselves.
                    equations.Add(equation);
                    var n = equations.Count;
                    var drawn = drawEquation?.Invoke(equation, run.State);
                    var (width, height) = drawn is null ? (1.0, 0.4) : (drawn.Picture.Width / 72, drawn.Picture.Height / 72);
                    styles.Add($"<style:style style:name=\"Eq{n}\" style:family=\"graphic\"><style:graphic-properties style:vertical-pos=\"from-top\" style:vertical-rel=\"baseline\"/></style:style>");
                    var image = "";
                    if (drawn is not null)
                    {
                        images.Add(drawn.Picture);
                        image = $"<draw:image xlink:href=\"Pictures/img{images.Count}.png\" xlink:type=\"simple\" xlink:show=\"embed\" xlink:actuate=\"onLoad\"/>";
                    }

                    body.Append(CultureInfo.InvariantCulture, $"<draw:frame draw:style-name=\"Eq{n}\" draw:name=\"Equation{n}\" text:anchor-type=\"as-char\" svg:y=\"{In((drawn?.Depth ?? 0) / 72 - height)}\" svg:width=\"{In(width)}\" svg:height=\"{In(height)}\"><draw:object xlink:href=\"./Object {n}\" xlink:type=\"simple\" xlink:show=\"embed\" xlink:actuate=\"onLoad\"/>{image}</draw:frame>");
                    continue;
                }

                if (run.Note is not null)
                {
                    noteNumber++;
                    var noteClass = run.Endnote ? "endnote" : "footnote";
                    body.Append(CultureInfo.InvariantCulture, $"<text:note text:id=\"{(run.Endnote ? "edn" : "ftn")}{noteNumber}\" text:note-class=\"{noteClass}\"><text:note-citation>{noteNumber}</text:note-citation><text:note-body><text:p>{SpaceEscape(Esc(DocxFormat.Clean(run.Note)))}</text:p></text:note-body></text:note>");
                    continue;
                }

                body.Append(CultureInfo.InvariantCulture, $"<text:span text:style-name=\"{RunStyle(run.State)}\">");
                var sb = new StringBuilder();
                foreach (var c in DocxFormat.Clean(run.Text))
                {
                    if (c == '\t') { body.Append(Esc(sb.ToString())); sb.Clear(); body.Append("<text:tab/>"); }
                    else if (c == ' ') { sb.Append(' '); }
                    else sb.Append(c);
                }

                body.Append(SpaceEscape(Esc(sb.ToString())));
                body.Append("</text:span>");
            }

            body.Append("</text:p>");
        }

        string ColumnXml(double width, double before, double after) => $"<style:column style:rel-width=\"{Math.Max(1, (int)Math.Round((width + before + after) * 1440))}*\" fo:start-indent=\"{In(before)}\" fo:end-indent=\"{In(after)}\"/>";

        var tableNumber = 0;
        var cellStyles = new HashSet<string>();
        var all = ExportModel.Build(doc, floatBoxes: true);
        // One number of columns throughout is a page setting; where it changes, each stretch of columns is a section.
        var changing = all.Any(x => x.Columns != Math.Clamp(doc.Page.Columns, 1, 6) || x.ColumnSettings is not null);
        ColumnSettings? openOwn = null;
        var open = 1;
        var sections = 0;
        for (var i = 0; i < all.Count; i++)
        {
            var p = all[i];
            if (changing && (p.Columns != open || p.ColumnSettings != openOwn))
            {
                if (open > 1) body.Append("</text:section>");
                (open, openOwn) = (p.Columns, p.ColumnSettings);
                if (open > 1)
                {
                    sections++;
                    styles.Add($"<style:style style:name=\"Sect{sections}\" style:family=\"section\"><style:section-properties{(openOwn is not null && doc.Page.TextWidth - openOwn.Widths.Sum() - openOwn.Gaps.Sum() is > 0.02 and var spare ? $" fo:margin-right=\"{In(spare)}\"" : "")}><style:columns fo:column-count=\"{open}\"{(openOwn is null ? $" fo:column-gap=\"{In(doc.Page.ColumnGap)}\"" : "")}>{(openOwn is null ? "" : string.Concat(openOwn.Widths.Select((w, k) => ColumnXml(w, k == 0 ? 0 : openOwn.Gaps[k - 1] / 2, k == open - 1 ? 0 : openOwn.Gaps[k] / 2))))}</style:columns></style:section-properties></style:style>");
                    body.Append(CultureInfo.InvariantCulture, $"<text:section text:style-name=\"Sect{sections}\" text:name=\"Section{sections}\">");
                }
            }

            if (p.TableId < 0) { WriteParagraph(p); continue; }
            var group = all.Skip(i).TakeWhile(x => x.TableId == p.TableId).ToList();
            i += group.Count - 1;
            tableNumber++;
            // A break before the table is the table's, not its first cell's.
            var tableBreak = p.PageBreakBefore ? "page" : p.ColumnBreakBefore ? "column" : null;
            (p.PageBreakBefore, p.ColumnBreakBefore) = (false, false);
            if (tableBreak is not null) styles.Add($"<style:style style:name=\"TBreak{tableNumber}\" style:family=\"table\"><style:table-properties fo:break-before=\"{tableBreak}\" table:align=\"margins\"/></style:style>");
            body.Append(CultureInfo.InvariantCulture, $"<table:table table:name=\"Table{tableNumber}\"{(tableBreak is null ? "" : $" table:style-name=\"TBreak{tableNumber}\"")}>");
            for (var c = 0; c < p.TableCols; c++)
            {
                var widthIn = (p.TableWidths?[c] ?? doc.Page.TextWidth / p.TableCols).ToString("0.####", inv) + "in";
                styles.Add($"<style:style style:name=\"TCol{tableNumber}_{c}\" style:family=\"table-column\"><style:table-column-properties style:column-width=\"{widthIn}\"/></style:style>");
                body.Append(CultureInfo.InvariantCulture, $"<table:table-column table:style-name=\"TCol{tableNumber}_{c}\"/>");
            }

            for (var row = 0; row < p.TableRows; row++)
            {
                var headerRows = p.TableDef?.HeaderRows ?? 0;
                if (headerRows > 0 && row == 0) body.Append("<table:table-header-rows>");
                body.Append("<table:table-row>");
                for (var c = 0; c < p.TableCols; c++)
                {
                    var span = p.TableDef?.SpanOf(row * p.TableCols + c) ?? 1;
                    var rowSpan = p.TableDef?.RowSpanOf(row * p.TableCols + c) ?? 1;
                    if (span == 0 || rowSpan == 0)
                    {
                        // One for each column covered; a cell under a joined one says its width, the rest of it follows as 0.
                        body.Append("<table:covered-table-cell/>");
                        continue;
                    }

                    span = Math.Min(span, p.TableCols - c);
                    var fill = p.TableDef?.FillOf(row * p.TableCols + c) ?? -1;
                    var edgeFlags = p.TableBorders switch
                    {
                        TableBorders.Grid => "1111",
                        TableBorders.None => "0000",
                        _ => (c == 0 ? "1" : "0") + (row == 0 ? "1" : "0") + (c + span == p.TableCols ? "1" : "0") + (row + rowSpan >= p.TableRows ? "1" : "0"),
                    };
                    var cellStyle = edgeFlags + (fill >= 0 ? "F" + fill.ToString("X6", CultureInfo.InvariantCulture) : "");
                    if (cellStyles.Add(cellStyle))
                    {
                        string Side(string n, int k) => $" fo:border-{n}=\"{(edgeFlags[k] == '1' ? "0.5pt solid #000000" : "none")}\"";
                        var background = fill >= 0 ? $" fo:background-color=\"#{fill.ToString("X6", CultureInfo.InvariantCulture)}\"" : "";
                        styles.Add($"<style:style style:name=\"TCell{cellStyle}\" style:family=\"table-cell\"><style:table-cell-properties{Side("left", 0)}{Side("top", 1)}{Side("right", 2)}{Side("bottom", 3)}{background} fo:padding=\"0.04in\"/></style:style>");
                    }

                    body.Append(CultureInfo.InvariantCulture, $"<table:table-cell table:style-name=\"TCell{cellStyle}\" office:value-type=\"string\"{(span > 1 ? $" table:number-columns-spanned=\"{span}\"" : "")}{(rowSpan > 1 ? $" table:number-rows-spanned=\"{rowSpan}\"" : "")}>");
                    var cellParas = group.Where(x => x.Cell == row * p.TableCols + c).ToList();
                    foreach (var cp in cellParas) WriteParagraph(cp);
                    if (cellParas.Count == 0) body.Append("<text:p/>");
                    body.Append("</table:table-cell>");
                }

                body.Append("</table:table-row>");
                if (headerRows > 0 && row == Math.Min(headerRows, p.TableRows) - 1) body.Append("</table:table-header-rows>");
            }

            body.Append("</table:table>");
        }

        if (changing && open > 1) body.Append("</text:section>");
        var pg = doc.Page;
        // These formats are written with one of each: a header first defined partway through is used for the whole.
        var (header, headerB, footer, footerB) = (pg.Header ?? HeaderChange.First(doc, 0), pg.HeaderB ?? HeaderChange.First(doc, 1), pg.Footer ?? HeaderChange.First(doc, 2), pg.FooterB ?? HeaderChange.First(doc, 3));
        var forms = controls.Count == 0 ? "" : new XElement(XName.Get("forms", Office), new XElement(FormFieldXml.Form + "form", new XAttribute(FormFieldXml.Form + "name", "Form"), controls)).ToString(SaveOptions.DisableFormatting);
        var content = $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><office:document-content xmlns:office=\"{Office}\" xmlns:text=\"{Text}\" xmlns:style=\"{Style}\" xmlns:fo=\"{Fo}\" xmlns:svg=\"{Svg}\" xmlns:table=\"{Table}\" xmlns:draw=\"{Draw}\" xmlns:xlink=\"{XLink}\" office:version=\"1.2\"><office:automatic-styles>{string.Concat(styles)}</office:automatic-styles><office:body><office:text>{forms}{body}</office:text></office:body></office:document-content>";
        string HeaderFooterXml(string tag, HeaderFooter? hf)
        {
            if (hf is null) return "";
            var style = hf.Alignment switch { Justification.Center => "HFC", Justification.Right => "HFR", _ => "HFL" };
            var sb = new StringBuilder("<style:" + tag + ">");
            foreach (var line in hf.Text.Split('\n'))
            {
                sb.Append(CultureInfo.InvariantCulture, $"<text:p text:style-name=\"{style}\">");
                var parts = line.Split(HeaderFooter.PageNumber);
                for (var i = 0; i < parts.Length; i++)
                {
                    if (i > 0) sb.Append("<text:page-number text:select-page=\"current\">1</text:page-number>");
                    sb.Append(SpaceEscape(Esc(DocxFormat.Clean(parts[i]))));
                }

                sb.Append("</text:p>");
            }

            return sb.Append("</style:" + tag + ">").ToString();
        }

        var stylesXml = $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><office:document-styles xmlns:office=\"{Office}\" xmlns:style=\"{Style}\" xmlns:text=\"{Text}\" xmlns:fo=\"{Fo}\" office:version=\"1.2\"><office:automatic-styles><style:page-layout style:name=\"pm1\"><style:page-layout-properties fo:page-width=\"{In(pg.Width)}\" fo:page-height=\"{In(pg.Height)}\" fo:margin-top=\"{In(pg.Top)}\" fo:margin-bottom=\"{In(pg.Bottom)}\" fo:margin-left=\"{In(pg.Left)}\" fo:margin-right=\"{In(pg.Right)}\">{(pg.Columns > 1 && !changing ? $"<style:columns fo:column-count=\"{Math.Clamp(pg.Columns, 1, 6)}\" fo:column-gap=\"{In(pg.ColumnGap)}\"/>" : "")}</style:page-layout-properties></style:page-layout><style:style style:name=\"HFL\" style:family=\"paragraph\"><style:paragraph-properties fo:text-align=\"start\"/></style:style><style:style style:name=\"HFC\" style:family=\"paragraph\"><style:paragraph-properties fo:text-align=\"center\"/></style:style><style:style style:name=\"HFR\" style:family=\"paragraph\"><style:paragraph-properties fo:text-align=\"end\"/></style:style></office:automatic-styles>{StyleXml.OdtStyles(doc.Styles, pg.TabInterval)}<office:master-styles><style:master-page style:name=\"Standard\" style:page-layout-name=\"pm1\">{HeaderFooterXml("header", header)}{HeaderFooterXml("header-left", headerB)}{HeaderFooterXml("footer", footer)}{HeaderFooterXml("footer-left", footerB)}</style:master-page></office:master-styles></office:document-styles>";

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            // The mimetype entry comes first and is stored, as the format requires.
            var mime = zip.CreateEntry("mimetype", CompressionLevel.NoCompression);
            using (var s = mime.Open()) s.Write(Encoding.ASCII.GetBytes("application/vnd.oasis.opendocument.text"));
            Add(zip, "content.xml", content);
            Add(zip, "styles.xml", stylesXml);
            for (var k = 0; k < equations.Count; k++) Add(zip, $"Object {k + 1}/content.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" + EquationXml.ToMathMl(equations[k]).ToString(SaveOptions.DisableFormatting));
            for (var k = 0; k < images.Count; k++)
            {
                var entry = zip.CreateEntry($"Pictures/img{k + 1}.{DocxFormat.ImageExtension(images[k].Bytes)}", CompressionLevel.Optimal);
                using var es = entry.Open();
                es.Write(images[k].Bytes);
            }
            Add(zip, "META-INF/manifest.xml", $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><manifest:manifest xmlns:manifest=\"urn:oasis:names:tc:opendocument:xmlns:manifest:1.0\" manifest:version=\"1.2\"><manifest:file-entry manifest:full-path=\"/\" manifest:media-type=\"application/vnd.oasis.opendocument.text\"/><manifest:file-entry manifest:full-path=\"content.xml\" manifest:media-type=\"text/xml\"/><manifest:file-entry manifest:full-path=\"styles.xml\" manifest:media-type=\"text/xml\"/>" + string.Concat(images.Select((x, k) => $"<manifest:file-entry manifest:full-path=\"Pictures/img{k + 1}.{DocxFormat.ImageExtension(x.Bytes)}\" manifest:media-type=\"{DocxFormat.ImageMime(DocxFormat.ImageExtension(x.Bytes))}\"/>"))
                + string.Concat(equations.Select((_, k) => $"<manifest:file-entry manifest:full-path=\"Object {k + 1}/\" manifest:version=\"1.2\" manifest:media-type=\"application/vnd.oasis.opendocument.formula\"/><manifest:file-entry manifest:full-path=\"Object {k + 1}/content.xml\" manifest:media-type=\"text/xml\"/>")) + "</manifest:manifest>");
        }

        return ms.ToArray();
    }

    private static string Esc(string s) => System.Security.SecurityElement.Escape(s) ?? "";

    // Runs of spaces must be written as text:s, or ODF collapses them.
    private static string SpaceEscape(string s)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == ' ' && (i == 0 || s[i - 1] == ' ' || i == s.Length - 1))
            {
                var j = i;
                while (j < s.Length && s[j] == ' ') j++;
                sb.Append(CultureInfo.InvariantCulture, $"<text:s text:c=\"{j - i}\"/>");
                i = j - 1;
            }
            else sb.Append(s[i]);
        }

        return sb.ToString();
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var s = entry.Open();
        s.Write(new UTF8Encoding(false).GetBytes(content));
    }

    private static HeaderFooter? ReadOdtHeaderFooter(XDocument stylesDoc, XElement? container, XNamespace styleNs, XNamespace textNs, XNamespace foNs)
    {
        if (container is null) return null;
        var lines = new List<string>();
        var alignment = Justification.Left;
        foreach (var p in container.Elements(textNs + "p"))
        {
            var sb = new StringBuilder();
            foreach (var node in p.DescendantNodes())
            {
                if (node is XText t && t.Parent is { } parent && parent.Name != textNs + "page-number") sb.Append(t.Value);
                else if (node is XElement e && e.Name == textNs + "page-number") sb.Append(HeaderFooter.PageNumber);
                else if (node is XElement tab && tab.Name == textNs + "tab") sb.Append(' ');
                else if (node is XElement sp && sp.Name == textNs + "s") sb.Append(' ', int.TryParse(sp.Attribute(textNs + "c")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 1);
            }

            lines.Add(sb.ToString());
            var styleName = p.Attribute(textNs + "style-name")?.Value;
            var align = stylesDoc.Descendants(styleNs + "style").FirstOrDefault(x => x.Attribute(styleNs + "name")?.Value == styleName)
                ?.Element(styleNs + "paragraph-properties")?.Attribute(foNs + "text-align")?.Value;
            alignment = align switch { "center" => Justification.Center, "end" or "right" => Justification.Right, _ => Justification.Left };
        }

        var text = string.Join("\n", lines).Trim('\n', ' ');
        return text.Length == 0 ? null : new HeaderFooter(text, alignment);
    }

    /// <summary>Reads an .odt: paragraphs, spans with character formatting, tabs, justification and page setup.</summary>
    public static WpDocument Read(byte[] data)
    {
        using var zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        var contentEntry = zip.GetEntry("content.xml") ?? throw new InvalidDataException("Not an OpenDocument file: content.xml is missing.");
        XDocument content;
        using (var s = contentEntry.Open()) content = XDocument.Load(s);
        XDocument? stylesDoc = null;
        if (zip.GetEntry("styles.xml") is { } se)
            using (var s = se.Open()) stylesDoc = XDocument.Load(s);

        XNamespace officeNs = Office, textNs = Text, styleNs = Style, foNs = Fo;
        var namedStyles = stylesDoc is null ? null : StyleXml.ReadOdt(stylesDoc);
        var textStyles = new Dictionary<string, (uint Attrs, double Size, string? Font, int Color)>();
        var paraStyles = new Dictionary<string, (Justification J, double Spacing, CodeKind? Break, bool Rule)>();
        var paraIndents = new Dictionary<string, (double Left, double First, double Right)>();
        var paraStops = new Dictionary<string, (List<TabStop> Left, bool ToMargin)>();
        var sectionColumns = new Dictionary<string, XElement>();
        var tableBreaks = new Dictionary<string, CodeKind>();
        // Tab stops count from the paragraph's indent unless the file says otherwise.
        var fromIndent = true;
        if (zip.GetEntry("settings.xml") is { } settingsEntry)
            using (var s = settingsEntry.Open())
                fromIndent = !XDocument.Load(s).Descendants().Any(e => e.Name.LocalName == "config-item" && e.Attributes().Any(a => a.Value == "TabsRelativeToIndent") && e.Value.Trim() == "false");
        static bool TryInches(string? v, out double inches)
        {
            inches = 0;
            if (v is null) return false;
            var unit = v.EndsWith("in", StringComparison.Ordinal) ? 1.0 : v.EndsWith("cm", StringComparison.Ordinal) ? 1 / 2.54 : v.EndsWith("mm", StringComparison.Ordinal) ? 1 / 25.4 : 0;
            if (unit <= 0 || !double.TryParse(v[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return false;
            inches = d * unit;
            return true;
        }
        // The width of the text, to know a right tab stop at the margin by.
        var pageProperties = stylesDoc?.Descendants(styleNs + "page-layout-properties").FirstOrDefault();
        double PageInches(string a, double otherwise) => TryInches(pageProperties?.Attribute(foNs + a)?.Value, out var v) ? v : otherwise;
        var textWidth = PageInches("page-width", 8.5) - PageInches("margin-left", 1) - PageInches("margin-right", 1);
        foreach (var st in content.Descendants(styleNs + "style"))
        {
            var name = st.Attribute(styleNs + "name")?.Value;
            if (name is null) continue;
            if (st.Element(styleNs + "section-properties")?.Element(styleNs + "columns") is { } sectionCols) sectionColumns[name] = sectionCols;
            if (st.Elements().FirstOrDefault(e => e.Name.LocalName == "table-properties")?.Attribute(foNs + "break-before")?.Value is ("page" or "column") and var broken) tableBreaks[name] = broken == "page" ? CodeKind.HardPage : CodeKind.ColumnBreak;
            if (st.Element(styleNs + "text-properties") is { } tp)
            {
                uint a = 0;
                if (tp.Attribute(foNs + "font-weight")?.Value == "bold") a |= 1u << Attr.Bold;
                if (tp.Attribute(foNs + "font-style")?.Value == "italic") a |= 1u << Attr.Italic;
                var ut = tp.Attribute(styleNs + "text-underline-style")?.Value;
                if (ut is not null and not "none") a |= tp.Attribute(styleNs + "text-underline-type")?.Value == "double" ? 1u << Attr.DoubleUnderline : 1u << Attr.Underline;
                if (tp.Attribute(styleNs + "text-line-through-style")?.Value is not null and not "none") a |= 1u << Attr.Strikeout;
                if (tp.Attribute(foNs + "font-variant")?.Value == "small-caps") a |= 1u << Attr.SmallCaps;
                var pos = tp.Attribute(styleNs + "text-position")?.Value;
                if (pos is not null && pos.StartsWith("super", StringComparison.Ordinal)) a |= 1u << Attr.Superscript;
                else if (pos is not null && pos.StartsWith("sub", StringComparison.Ordinal)) a |= 1u << Attr.Subscript;
                var size = 0.0;
                var fs = tp.Attribute(foNs + "font-size")?.Value;
                if (fs is not null && fs.EndsWith("pt", StringComparison.Ordinal)) double.TryParse(fs[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out size);
                var color = 0;
                var col = tp.Attribute(foNs + "color")?.Value;
                if (col is { Length: 7 } && col[0] == '#') int.TryParse(col.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color);
                textStyles[name] = (a, size, tp.Attribute(styleNs + "font-name")?.Value, color);
            }

            if (st.Element(styleNs + "paragraph-properties") is { } pp)
            {
                var j = pp.Attribute(foNs + "text-align")?.Value switch { "center" => Justification.Center, "end" or "right" => Justification.Right, "justify" => Justification.Full, _ => Justification.Left };
                var sp = 1.0;
                var lh = pp.Attribute(foNs + "line-height")?.Value;
                if (lh is not null && lh.EndsWith('%')) double.TryParse(lh[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out sp);
                double Indent(string a) => TryInches(pp.Attribute(foNs + a)?.Value, out var v) ? v : 0;
                var marginLeft = Indent("margin-left");
                if (pp.Attribute(foNs + "border") is null && (marginLeft != 0 || Indent("text-indent") != 0 || Indent("margin-right") != 0))
                    paraIndents[name] = (marginLeft, Indent("text-indent"), Indent("margin-right"));
                if (pp.Element(styleNs + "tab-stops") is { } stopsEl)
                {
                    var stops = new List<TabStop>();
                    var listed = new List<(string? Type, double At)>();
                    foreach (var ts in stopsEl.Elements(styleNs + "tab-stop"))
                    {
                        if (!TryInches(ts.Attribute(styleNs + "position")?.Value, out var inches) || inches + (fromIndent ? marginLeft : 0) is not (> 0.001 and var at)) continue;
                        var type = ts.Attribute(styleNs + "type")?.Value;
                        listed.Add((type, at));
                        stops.Add(new TabStop(at, type switch { "center" => TabKind.Center, "right" => TabKind.Right, "char" => TabKind.DecimalPoint, _ => TabKind.Left }));
                    }

                    // A lone right stop at the margin is how a flush right is written, not a stop of the user's.
                    var flush = listed is [("right", var end)] && end >= textWidth - 0.05 - (fromIndent ? 0 : marginLeft);
                    paraStops[name] = (flush ? [] : stops, flush);
                }

                paraStyles[name] = (j, sp is > 0 ? sp / 100 : 1, pp.Attribute(foNs + "break-before")?.Value switch { "page" => CodeKind.HardPage, "column" => CodeKind.ColumnBreak, _ => null }, pp.Attribute(foNs + "border-bottom")?.Value is { } bb && !bb.StartsWith("none", StringComparison.Ordinal));
            }
        }

        var doc = new WpDocument();
        var items = new List<Element>();
        var state = new TextState();
        var textEl = content.Descendants(officeNs + "text").FirstOrDefault() ?? throw new InvalidDataException("The document has no text.");
        var layout = stylesDoc?.Descendants(styleNs + "page-layout-properties").FirstOrDefault();
        if (layout is not null)
        {
            double Inches(string a, double dflt)
            {
                var v = layout.Attribute(foNs + a)?.Value;
                if (v is null) return dflt;
                var unit = v.EndsWith("in", StringComparison.Ordinal) ? 1.0 : v.EndsWith("cm", StringComparison.Ordinal) ? 1 / 2.54 : v.EndsWith("mm", StringComparison.Ordinal) ? 1 / 25.4 : 0;
                return unit > 0 && double.TryParse(v[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d * unit : dflt;
            }

            doc.Page.Width = Inches("page-width", 8.5);
            doc.Page.Height = Inches("page-height", 11);
            doc.Page.Left = Inches("margin-left", 1);
            doc.Page.Right = Inches("margin-right", 1);
            doc.Page.Top = Inches("margin-top", 1);
            doc.Page.Bottom = Inches("margin-bottom", 1);
        }

        if (stylesDoc?.Descendants(styleNs + "default-style").FirstOrDefault(e => e.Attribute(styleNs + "family")?.Value == "paragraph")?.Element(styleNs + "paragraph-properties") is { } ordinary
            && TryInches(ordinary.Attribute(styleNs + "tab-stop-distance")?.Value, out var distance) && distance > 0) doc.Page.TabInterval = Math.Clamp(distance, 0.1, 4);
        var codes = new LayoutCodes(doc, items);
        var pageColumns = layout?.Element(styleNs + "columns");
        var inCell = false;

        // The columns of the innermost section that has any, or else of the page.
        void SetColumns(XElement? cols)
        {
            var count = int.TryParse(cols?.Attribute(foNs + "column-count")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : 1;
            var parts = cols?.Elements(styleNs + "column").Select(c => (
                Share: double.TryParse(c.Attribute(styleNs + "rel-width")?.Value.TrimEnd('*'), NumberStyles.Float, CultureInfo.InvariantCulture, out var share) ? share : 0,
                Before: TryInches(c.Attribute(foNs + "start-indent")?.Value, out var before) ? before : 0, After: TryInches(c.Attribute(foNs + "end-indent")?.Value, out var after) ? after : 0)).ToList() ?? [];
            var own = parts.Count == count && count > 1 && parts.All(c => c.Share > 0);
            var total = parts.Sum(c => c.Share);
            double Margin(string side) => cols?.Parent?.Name == styleNs + "section-properties" && TryInches(cols.Parent.Attribute(foNs + "margin-" + side)?.Value, out var margin) ? margin : 0;
            var room = doc.Page.TextWidth - Margin("left") - Margin("right");
            codes.Columns(count, TryInches(cols?.Attribute(foNs + "column-gap")?.Value, out var gap) ? gap : 0.5,
                own ? [.. parts.Select(c => c.Share / total * room - c.Before - c.After)] : null, own ? [.. parts.Skip(1).Select((c, k) => parts[k].After + c.Before)] : null);
        }

        var formControls = new Dictionary<string, XElement>();
        foreach (var control in textEl.Descendants().Where(e => e.Name.Namespace == FormFieldXml.Form))
            foreach (var id in control.Attributes().Where(a => a.Name.LocalName == "id")) formControls.TryAdd(id.Value, control);
        var first = true;
        XNamespace tableNs = Table;
        XElement? columnsHere = null;
        void ReadPara(XElement p)
        {
            if (!first) items.Add(Element.HRt);
            first = false;
            if (p.Attribute(textNs + "style-name")?.Value is { } pn && paraStyles.TryGetValue(pn, out var ps))
            {
                if (ps.Break is { } kind && !inCell) codes.Break(kind);
                if (!inCell) SetColumns(columnsHere);
                if (ps.J != state.Justification) { items.Add(new Element(CodeKind.Justification, (int)ps.J)); state.Justification = ps.J; }
                if (Math.Abs(ps.Spacing - state.LineSpacing) > 0.001) { items.Add(new Element(CodeKind.LineSpacing, (int)Math.Round(ps.Spacing * 100))); state.LineSpacing = ps.Spacing; }
                if (ps.Rule && !p.Nodes().Any()) items.Add(new Element(CodeKind.HorizontalLine));
                var indented = paraIndents.TryGetValue(pn, out var indent);
                codes.Tabs(paraStops.TryGetValue(pn, out var listed) ? listed.Left : [], indented || p.Descendants(textNs + "tab").Any());
                if (indented) DocxFormat.IndentCodes(items, codes.Page, indent.Left, indent.First, indent.Right);
            }
            else
            {
                if (!inCell) SetColumns(columnsHere);
                codes.Tabs([], p.Descendants(textNs + "tab").Any());
            }

            var toMargin = p.Attribute(textNs + "style-name")?.Value is { } styled && paraStops.TryGetValue(styled, out var only) && only.ToMargin;

            // A property of a frame's style, or of the styles that one is based on.
            string? GraphicProperty(XElement frame, XName property)
            {
                var name = frame.Attributes().FirstOrDefault(x => x.Name.LocalName == "style-name")?.Value;
                for (var depth = 0; name is not null && depth < 10; depth++)
                {
                    bool Named(XElement x) => x.Attribute(styleNs + "name")?.Value == name && x.Attribute(styleNs + "family")?.Value == "graphic";
                    var style = content.Descendants(styleNs + "style").FirstOrDefault(Named) ?? stylesDoc?.Descendants(styleNs + "style").FirstOrDefault(Named);
                    if (style?.Element(styleNs + "graphic-properties")?.Attribute(property)?.Value is { } value) return value;
                    name = style?.Attribute(styleNs + "parent-style-name")?.Value;
                }

                return null;
            }

            // A formula object, in the frame itself or as a file of its own.
            EquationData? ReadObject(XElement frame)
            {
                if (frame.Elements().FirstOrDefault(x => x.Name.LocalName == "object") is not { } part) return null;
                if (part.Descendants(EquationXml.Ml + "math").FirstOrDefault() is { } inside) return EquationXml.FromMathMl(inside);
                var path = part.Attributes().FirstOrDefault(x => x.Name.LocalName == "href")?.Value;
                if (path is null || zip.GetEntry((path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : path).TrimEnd('/') + "/content.xml") is not { } file) return null;
                using var s = file.Open();
                try { return XDocument.Load(s).Root is { } math && math.Name == EquationXml.Ml + "math" ? EquationXml.FromMathMl(math) : null; }
                catch (System.Xml.XmlException) { return null; }
            }

            void SwitchFont(XElement? span)
            {
                if (span?.Attribute(textNs + "style-name")?.Value is not { } style || !textStyles.TryGetValue(style, out var ts)) return;
                DocxFormat.SwitchAttributes(items, state, ts.Attrs);
                if (ts.Size > 0 && Math.Abs(ts.Size - state.FontSize) > 0.01) { items.Add(new Element(CodeKind.FontSize, (int)Math.Round(ts.Size * 100))); state.FontSize = ts.Size; }
                if (ts.Font is not null && ts.Font != state.FontName) { items.Add(new Element(CodeKind.Font, 0, ts.Font)); state.FontName = ts.Font; }
                if (ts.Color != state.Color) { items.Add(new Element(CodeKind.Color, ts.Color)); state.Color = ts.Color; }
            }

            void Walk(XNode node)
            {
                switch (node)
                {
                    case XElement e when TextBoxXml.IsOpenDocumentBox(e):
                    {
                        double Size(string name) => TryInches(e.Attributes().FirstOrDefault(a => a.Name.LocalName == name)?.Value, out var inches) ? inches * 72 : 0;
                        SwitchFont(e.Descendants(textNs + "span").FirstOrDefault());
                        items.Add(TextBoxXml.FromOpenDocument(e, doc.Page, inCell, property => GraphicProperty(e, property), Size));
                        break;
                    }
                    case XText t:
                        items.AddRange(WpDocument.ToElements(t.Value.Replace("\n", " ", StringComparison.Ordinal)));
                        break;
                    case XElement e when e.Name == textNs + "tab":
                        items.Add(toMargin ? new Element(CodeKind.FlushRight) : Element.Tab);
                        break;
                    case XElement e when e.Name == textNs + "s":
                        var c = int.TryParse(e.Attribute(textNs + "c")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 1;
                        for (var i = 0; i < c; i++) items.Add(Element.Char(' '));
                        break;
                    case XElement e when e.Name.NamespaceName == Draw && e.Name.LocalName == "control":
                    {
                        double Points(string name) => TryInches(e.Attributes().FirstOrDefault(a => a.Name.LocalName == name)?.Value, out var inches) ? inches * 72 : 0;
                        var id = e.Attributes().FirstOrDefault(a => a.Name.LocalName == "control")?.Value;
                        if (id is not null && formControls.TryGetValue(id, out var control) && FormFieldXml.FromOpenDocument(control, Points("width"), Points("height"), state.FontSize) is { } field) items.Add(new Element(CodeKind.FormField, 0, field));
                        break;
                    }
                    case XElement e when e.Name.NamespaceName == Draw && e.Name.LocalName == "frame":
                    {
                        if (ReadObject(e) is { Source.Length: > 0 } equation) { items.Add(new Element(CodeKind.Equation, 0, equation)); break; }
                        var href = e.Descendants().FirstOrDefault(x => x.Name.LocalName == "image")?.Attributes().FirstOrDefault(x => x.Name.LocalName == "href")?.Value;
                        if (href is not null && zip.GetEntry(href) is { } media)
                        {
                            using var ms = new MemoryStream();
                            using (var s = media.Open()) s.CopyTo(ms);
                            double Pt(string a)
                            {
                                var v = e.Attributes().FirstOrDefault(x => x.Name.LocalName == a)?.Value;
                                if (v is null) return 0;
                                var unit = v.EndsWith("in", StringComparison.Ordinal) ? 72.0 : v.EndsWith("cm", StringComparison.Ordinal) ? 72 / 2.54 : v.EndsWith("mm", StringComparison.Ordinal) ? 72 / 25.4 : v.EndsWith("pt", StringComparison.Ordinal) ? 1 : 0;
                                return unit > 0 && double.TryParse(v[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d * unit : 0;
                            }

                            var pic = PictureData.FromBytes(ms.ToArray(), double.MaxValue);
                            if (pic is not null)
                            {
                                if (Pt("width") > 0 && Pt("height") > 0) pic = pic with { Width = Pt("width"), Height = Pt("height") };
                                var place = inCell ? default : FloatXml.FromOpenDocument(e, pic.Height, doc.Page, property => GraphicProperty(e, property), Pt);
                                items.Add(new Element(CodeKind.Picture, place.Side, pic.At(place)));
                            }
                        }

                        break;
                    }
                    case XElement e when e.Name == textNs + "note":
                        items.Add(new Element(CodeKind.Footnote, e.Attribute(textNs + "note-class")?.Value == "endnote" ? 1 : 0, string.Join(" ", e.Descendants(textNs + "note-body").Descendants(textNs + "p").Select(x => x.Value)).Trim()));
                        break;
                    case XElement e when e.Name == textNs + "span":
                        SwitchFont(e);
                        foreach (var child in e.Nodes()) Walk(child);
                        break;
                    case XElement e:
                        foreach (var child in e.Nodes()) Walk(child);
                        break;
                }
            }

            foreach (var n in p.Nodes()) Walk(n);
        }

        // Sections are read through; only their columns count.
        IEnumerable<(XElement Block, XElement? Columns)> Blocks(XElement parent, XElement? inherited)
            => parent.Elements().SelectMany(e => e.Name == textNs + "section"
                ? Blocks(e, e.Attribute(textNs + "style-name")?.Value is { } named && sectionColumns.TryGetValue(named, out var its) && its.Attribute(foNs + "column-count")?.Value is not (null or "0" or "1") ? its : inherited)
                : [(e, inherited)]);

        foreach (var (child, itsColumns) in Blocks(textEl, pageColumns))
        {
            columnsHere = itsColumns;
            if (child.Name == textNs + "p") ReadPara(child);
            else if (child.Name == tableNs + "table")
            {
                var rows = child.Descendants(tableNs + "table-row").ToList();
                var cols = rows.Count == 0 ? 0 : rows.Max(r => r.Elements().Count(x => x.Name == tableNs + "table-cell" || x.Name == tableNs + "covered-table-cell"));
                if (cols == 0) continue;
                if (!first) items.Add(Element.HRt);
                if (child.Attribute(tableNs + "style-name")?.Value is { } tableStyle && tableBreaks.TryGetValue(tableStyle, out var before)) codes.Break(before);
                SetColumns(columnsHere);
                var colWidths = new List<double>();
                foreach (var colEl in child.Elements(tableNs + "table-column"))
                {
                    var repeat = int.TryParse(colEl.Attribute(tableNs + "number-columns-repeated")?.Value, out var rep) ? Math.Clamp(rep, 1, 64) : 1;
                    var cst = colEl.Attribute(tableNs + "style-name")?.Value;
                    var wEl = content.Descendants(styleNs + "style").FirstOrDefault(x => x.Attribute(styleNs + "name")?.Value == cst)?.Element(styleNs + "table-column-properties");
                    var ok = TryInches(wEl?.Attribute(styleNs + "column-width")?.Value, out var wIn);
                    for (var k = 0; k < repeat; k++) colWidths.Add(ok ? wIn : 0);
                }

                var odtWidths = colWidths.Count == Math.Min(cols, 12) && colWidths.All(w => w > 0.05) ? colWidths.ToArray() : null;
                var firstCell = rows[0].Elements().FirstOrDefault(x => x.Name == tableNs + "table-cell");
                var cellProps = content.Descendants(styleNs + "style").FirstOrDefault(x => x.Attribute(styleNs + "name")?.Value == firstCell?.Attribute(tableNs + "style-name")?.Value)?.Element(styleNs + "table-cell-properties");
                bool Side(string n) => (cellProps?.Attribute(foNs + "border-" + n) ?? cellProps?.Attribute(foNs + "border"))?.Value is { } v && !v.StartsWith("none", StringComparison.Ordinal) && !v.StartsWith("0pt", StringComparison.Ordinal);
                var odtBorders = (cols > 1 ? Side("right") : Side("bottom")) && (rows.Count > 1 ? Side("bottom") : true) ? TableBorders.Grid : Side("left") || Side("top") ? TableBorders.Outside : TableBorders.None;
                var ocols = Math.Min(cols, 12);
                var oSpans = Enumerable.Repeat(1, rows.Count * ocols).ToArray();
                var oFill = Enumerable.Repeat(-1, rows.Count * ocols).ToArray();
                var oRowSpans = Enumerable.Repeat(1, rows.Count * ocols).ToArray();
                for (var r = 0; r < rows.Count; r++)
                {
                    var rowCells = rows[r].Elements().Where(x => x.Name == tableNs + "table-cell" || x.Name == tableNs + "covered-table-cell").ToList();
                    for (var c = 0; c < Math.Min(ocols, rowCells.Count); c++)
                    {
                        if (rowCells[c].Name == tableNs + "covered-table-cell")
                        {
                            if (oRowSpans[r * ocols + c] != 0) oSpans[r * ocols + c] = 0;   // not already covered from above
                            continue;
                        }
                        if (int.TryParse(rowCells[c].Attribute(tableNs + "number-columns-spanned")?.Value, out var sp) && sp > 1) oSpans[r * ocols + c] = Math.Min(sp, ocols - c);
                        if (int.TryParse(rowCells[c].Attribute(tableNs + "number-rows-spanned")?.Value, out var down) && down > 1) TableData.JoinDown(oSpans, oRowSpans, ocols, r * ocols + c, down);
                        var cprops = content.Descendants(styleNs + "style").FirstOrDefault(x => x.Attribute(styleNs + "name")?.Value == rowCells[c].Attribute(tableNs + "style-name")?.Value)?.Element(styleNs + "table-cell-properties");
                        var bg = cprops?.Attribute(foNs + "background-color")?.Value;
                        if (bg is { Length: 7 } && bg[0] == '#' && int.TryParse(bg.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) oFill[r * ocols + c] = rgb;
                    }
                }

                var oHeader = child.Element(tableNs + "table-header-rows")?.Elements(tableNs + "table-row").Count() ?? 0;
                items.Add(new Element(CodeKind.TableStart, ocols, new TableData(rows.Count, null, odtWidths, odtBorders,
                    oSpans.All(x => x == 1) ? null : oSpans, oFill.All(x => x < 0) ? null : oFill, Math.Min(oHeader, Math.Max(0, rows.Count - 1)),
                    oRowSpans.All(x => x == 1) ? null : oRowSpans)));
                inCell = true;
                foreach (var row in rows)
                {
                    var cells = row.Elements().Where(x => x.Name == tableNs + "table-cell" || x.Name == tableNs + "covered-table-cell").ToList();
                    for (var c = 0; c < Math.Min(cols, 12); c++)
                    {
                        first = true;
                        if (c < cells.Count) foreach (var cp in cells[c].Elements(textNs + "p")) ReadPara(cp);
                        items.Add(new Element(CodeKind.Cell));
                    }
                }

                first = true;
                inCell = false;
            }
        }

        DocxFormat.SwitchAttributes(items, state, 0);
        if (stylesDoc is not null)
        {
            var master = stylesDoc.Descendants(styleNs + "master-page").FirstOrDefault();
            doc.Page.Header = ReadOdtHeaderFooter(stylesDoc, master?.Element(styleNs + "header"), styleNs, textNs, foNs);
            doc.Page.Footer = ReadOdtHeaderFooter(stylesDoc, master?.Element(styleNs + "footer"), styleNs, textNs, foNs);
            doc.Page.HeaderB = ReadOdtHeaderFooter(stylesDoc, master?.Element(styleNs + "header-left"), styleNs, textNs, foNs);
            doc.Page.FooterB = ReadOdtHeaderFooter(stylesDoc, master?.Element(styleNs + "footer-left"), styleNs, textNs, foNs);
        }

        doc.Load(items);
        if (namedStyles is not null) { doc.Styles.Clear(); foreach (var (k, v) in namedStyles) doc.Styles[k] = v; }
        return doc;
    }
}
