using System.Globalization;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;

namespace Majorsilence.WP.Pdf;

/// <summary>Works out lines, columns, tables and paragraphs from letters at places.</summary>
internal sealed class PdfRebuilder(IReadOnlyList<PdfPage> pages)
{
    // Distances, in ems of the text they are in.
    private const double WordSpace = 0.18, Apart = 1.25;

    /// <summary>Letters that follow each other on a line, without a wide space.</summary>
    private sealed class Segment(List<Glyph> glyphs)
    {
        public List<Glyph> Glyphs { get; } = glyphs;
        public double Left => Glyphs[0].X;
        public double Right => Glyphs[^1].Right;
        public double Y { get; init; }
        public double Size { get; init; }
        public string Text => string.Concat(Glyphs.Select((g, i) => (i > 0 && g.SpaceBefore ? " " : "") + g.Text));
    }

    /// <summary>A line of a column, of one segment or of several with wide spaces between them.</summary>
    private sealed record Line(List<Segment> Parts, int Page, int Column, double ColumnLeft, double ColumnRight)
    {
        public double Left => Parts[0].Left;
        public double Right => Parts[^1].Right;
        public double Y => Parts[0].Y;
        public double Size => Parts.Max(p => p.Size);
        public PictureData? Picture { get; init; }
    }

    private readonly WpDocument doc = new();
    private readonly List<Element> items = [];
    private TextState state = new();
    private double left, right, top, bottom;

    public PdfImportResult Build()
    {
        var segments = pages.Select(p => Segments(Rows(p))).ToList();
        SetPage(segments);
        TakeLineNumbers(segments);
        TakeHeaders(segments);
        SetMargins(segments);

        var lines = new List<Line>();
        for (var n = 0; n < pages.Count; n++)
        {
            var column = 0;
            var onPage = new List<Line>();
            Order(segments[n], left, right, n, ref column, onPage);
            foreach (var picture in pages[n].Pictures.OrderBy(p => p.Y))
            {
                var at = onPage.FindIndex(l => l.Picture is null && l.Y > picture.Y + picture.Picture.Height / 2 && l.Left < picture.X + picture.Picture.Width && l.Right > picture.X);
                if (at < 0) at = onPage.Count;
                // A line of its own; Y puts it in order with the text around it.
                onPage.Insert(at, new Line([new Segment([new Glyph("", picture.X, picture.X + picture.Picture.Width, picture.Y, default, false)]) { Y = picture.Y + picture.Picture.Height, Size = 12 }], n, -1 - at, left, right) { Picture = Fitted(picture.Picture) });
            }

            lines.AddRange(onPage);
        }

        Write(lines);
        doc.Load(items);
        return new PdfImportResult(doc, Notes());
    }

    private PictureData Fitted(PictureData p)
    {
        var scale = Math.Min(1, Math.Min(doc.Page.TextWidth * 72 / p.Width, (doc.Page.TextHeight * 72 - 24) / p.Height));
        return p with { Width = p.Width * scale, Height = p.Height * scale };
    }

    private List<string> Notes()
    {
        var notes = new List<string>();
        void Say(int n, string one, string many) { if (n > 0) notes.Add(n == 1 ? one : string.Format(CultureInfo.CurrentCulture, many, n)); }
        Say(pages.Count(p => p.Scanned), "One page is only a picture, probably a scan: there is no text in it to edit.", "{0} pages are only pictures, probably scans: there is no text in them to edit.");
        Say(pages.Sum(p => p.Unknown), "One letter has no known character and was left out.", "{0} letters have no known character and were left out.");
        Say(pages.Sum(p => p.Turned), "One letter of turned text was left out.", "{0} letters of turned text were left out.");
        Say(pages.Sum(p => p.LostPictures), "One picture could not be read.", "{0} pictures could not be read.");
        return notes;
    }

    // ---- letters to rows and segments ----------------------------------------------------------------------------------

    private static List<List<Glyph>> Rows(PdfPage page)
    {
        // Bold made by printing twice comes as two letters in one place.
        var seen = new HashSet<(string, int, int)>();
        var rows = new List<List<Glyph>>();
        foreach (var g in page.Glyphs.Where(g => seen.Add((g.Text, (int)Math.Round(g.X), (int)Math.Round(g.Y)))).OrderBy(g => g.Y))
        {
            if (rows.Count > 0 && g.Y - rows[^1][0].Y < 0.12 * Math.Min(g.Look.Size, rows[^1][0].Look.Size)) rows[^1].Add(g);
            else rows.Add([g]);
        }

        // Small raised or lowered letters beside larger ones belong to their row.
        for (var i = 0; i < rows.Count; i++)
        {
            for (var k = rows[i].Count - 1; k >= 0; k--)
            {
                var g = rows[i][k];
                for (var j = Math.Max(0, i - 3); j < Math.Min(rows.Count, i + 4); j++)
                {
                    if (j == i || rows[j].Count == 0) continue;
                    // Up is positive.
                    var host = Nearest(rows[j], g);
                    if (host.Text is null) continue;
                    var up = (host.Y - g.Y) / host.Look.Size;
                    var near = rows[i].Count(x => x.Look.Size <= g.Look.Size + 0.1 && Math.Abs(x.X - g.X) < 2 * host.Look.Size);
                    if (up is < -0.35 or > 0.6 || Math.Min(Math.Abs(host.Right - g.X), Math.Abs(host.X - g.Right)) > 0.3 * g.Look.Size * Math.Max(1, near)) continue;
                    rows[j].Add(g with { Y = host.Y, Look = g.Look with { Attributes = g.Look.Attributes | 1u << (up > 0 ? Attr.Superscript : Attr.Subscript), Size = host.Look.Size } });
                    rows[i].RemoveAt(k);
                    break;
                }
            }
        }

        rows.RemoveAll(r => r.Count == 0);
        return rows;
    }

    // The nearest letter of a row that is clearly larger, or none.
    private static Glyph Nearest(List<Glyph> row, Glyph g)
    {
        var best = default(Glyph);
        var least = double.MaxValue;
        foreach (var h in row)
        {
            if (h.Look.Size < 1.25 * g.Look.Size || (h.Look.Attributes & (1u << Attr.Superscript | 1u << Attr.Subscript)) != 0) continue;
            var distance = Math.Min(Math.Abs(h.Right - g.X), Math.Abs(h.X - g.Right));
            if (distance < least) (best, least) = (h, distance);
        }

        return best;
    }

    private static List<Segment> Segments(List<List<Glyph>> rows)
    {
        var result = new List<Segment>();
        foreach (var row in rows)
        {
            row.Sort((a, b) => a.X.CompareTo(b.X));
            var part = new List<Glyph>();
            void Done()
            {
                if (part.Count > 0) result.Add(new Segment(part) { Y = part.GroupBy(g => g.Y).MaxBy(g => g.Count())!.Key, Size = part.GroupBy(g => g.Look.Size).MaxBy(g => g.Count())!.Key });
                part = [];
            }

            foreach (var g in row)
            {
                if (part.Count == 0) { part.Add(g with { SpaceBefore = false }); continue; }
                var gap = g.X - part[^1].Right;
                var em = Math.Min(g.Look.Size, part[^1].Look.Size);
                if (gap > Apart * em) { Done(); part.Add(g with { SpaceBefore = false }); }
                else part.Add(g with { SpaceBefore = g.SpaceBefore && gap > 0.05 * em || gap > WordSpace * em });
            }

            Done();
        }

        return result;
    }

    // ---- the page ------------------------------------------------------------------------------------------------------

    private void SetPage(List<List<Segment>> segments)
    {
        if (pages.Count == 0) return;
        doc.Page.Width = Inches(pages[0].Width);
        doc.Page.Height = Inches(pages[0].Height);
        doc.Page.Edited = true;
        var common = segments.SelectMany(s => s).SelectMany(s => s.Glyphs).GroupBy(g => (g.Look.Font, g.Look.Size)).MaxBy(g => g.Count());
        if (common is null) return;
        doc.InitialFontName = common.Key.Font;
        doc.InitialFontSize = common.Key.Size;
        state = new TextState(doc.InitialFontName, doc.InitialFontSize);
    }

    // Files often have whole points: 595 is the 8.27 inches of A4.
    private static double Inches(double points)
    {
        foreach (var side in (ReadOnlySpan<double>)[5.83, 8.27, 11.69, 16.54])
            if (Math.Abs(side * 72 - points) < 1) return side;
        return Math.Clamp(Math.Round(points / 72, 2), 2, 40);
    }

    private void SetMargins(List<List<Segment>> segments)
    {
        var all = segments.SelectMany(s => s).ToList();
        var (width, height) = (doc.Page.Width * 72, doc.Page.Height * 72);
        (left, right, top, bottom) = (72, width - 72, 72, height - 72);
        if (all.Count > 0)
        {
            // A few stray letters in the margin are not the margin.
            double Edge(IEnumerable<double> values, double part) { var v = values.Order().ToList(); return v[(int)Math.Clamp(part * v.Count, 0, v.Count - 1)]; }
            left = Edge(all.Select(s => s.Left), 0.01);
            right = Edge(all.Select(s => s.Right), 0.99);
            top = segments.Where(s => s.Count > 0).Min(s => s.Min(x => x.Y - x.Size));
            bottom = segments.Where(s => s.Count > 0).Max(s => s.Max(x => x.Y));
        }

        static double Margin(double points) => Math.Clamp(Math.Floor(points / 72 * 20) / 20, 0.25, 1.5);
        doc.Page.Left = Margin(left);
        // Text measured with another font may be a little wider: a line must not wrap for that.
        doc.Page.Right = Math.Max(0.25, Margin(width - right) - (width - right > 40 ? 0.05 : 0));
        doc.Page.Top = Margin(top);
        doc.Page.Bottom = Math.Min(1, Margin(height - bottom));
        if (doc.Page.TextWidth < 1 || doc.Page.TextHeight < 1) (doc.Page.Left, doc.Page.Right, doc.Page.Top, doc.Page.Bottom) = (0.25, 0.25, 0.25, 0.25);
    }

    // Pleading paper: the numbers 1, 2, 3... down the left margin are its own and not the text's.
    private void TakeLineNumbers(List<List<Segment>> segments)
    {
        var found = new List<(List<Segment> Page, List<Segment> Numbers)>();
        foreach (var page in segments.Where(p => p.Count > 0))
        {
            var numbers = new List<Segment>();
            foreach (var s in page.Where(s => s.Right < 0.25 * doc.Page.Width * 72).OrderBy(s => s.Y))
                if (s.Text == PdfPage.Number(numbers.Count + 1) && (numbers.Count == 0 || Math.Abs(s.Right - numbers[^1].Right) < 1.5 * s.Size)) numbers.Add(s);
            var textLeft = page.Except(numbers).Select(s => s.Left).DefaultIfEmpty(double.MaxValue).Min();
            if (numbers.Count < 15 || numbers.Max(n => n.Right) > textLeft) return;
            found.Add((page, numbers));
        }

        if (found.Count == 0) return;
        foreach (var (page, numbers) in found) page.RemoveAll(numbers.Contains);
        doc.Page.PleadingLines = Math.Clamp(found.Max(f => f.Numbers.Count), 0, 60);
    }

    // A line that is the same at the top or bottom of the pages, but for the page's number, is a header or footer.
    private void TakeHeaders(List<List<Segment>> segments)
    {
        if (pages.Count < 2) return;
        doc.Page.Header = Take(true);
        doc.Page.Footer = Take(false);

        HeaderFooter? Take(bool atTop)
        {
            var found = new List<(int Page, List<Segment> Row, string Text)>();
            for (var n = 0; n < segments.Count; n++)
            {
                if (segments[n].Count < 2) continue;
                var y = atTop ? segments[n].Min(s => s.Y) : segments[n].Max(s => s.Y);
                if (atTop ? y > 0.12 * pages[n].Height : y < 0.88 * pages[n].Height) continue;
                var row = segments[n].Where(s => Math.Abs(s.Y - y) < 3).OrderBy(s => s.Left).ToList();
                var words = string.Join("  ", row.Select(s => s.Text)).Split(' ');
                var number = PdfPage.Number(n + 1);
                found.Add((n, row, string.Join(' ', words.Select(w => w.Trim('-', '.', '\u2013') == number ? w.Replace(number, HeaderFooter.PageNumber.ToString(), StringComparison.Ordinal) : w))));
            }

            var common = found.GroupBy(f => f.Text).MaxBy(g => g.Count());
            if (common is null || common.Count() < 2 || common.Count() < 0.6 * pages.Count) return null;
            foreach (var (n, row, _) in common) segments[n].RemoveAll(row.Contains);
            var first = common.First().Row;
            var width = doc.Page.Width * 72;
            var middle = (first[0].Left + first[^1].Right) / 2;
            var place = Math.Abs(middle - width / 2) < 0.06 * width ? Justification.Center : middle > width / 2 ? Justification.Right : Justification.Left;
            return new HeaderFooter(common.Key, place);
        }
    }

    // ---- columns -------------------------------------------------------------------------------------------------------

    // Puts segments in reading order: what is above columns, each column from top to bottom, then what is below.
    private static void Order(List<Segment> segments, double from, double to, int page, ref int column, List<Line> lines)
    {
        if (segments.Count == 0) return;
        var rows = segments.OrderBy(s => s.Y).ThenBy(s => s.Left).ToList();
        if (FindColumns(rows) is var (start, end, x))
        {
            var inside = rows[start..end];
            Order(rows[..start], from, to, page, ref column, lines);
            var (first, second) = (inside.Where(s => s.Left < x).ToList(), inside.Where(s => s.Left >= x).ToList());
            Order(first, first.Min(s => s.Left), first.Max(s => s.Right), page, ref column, lines);
            Order(second, second.Min(s => s.Left), second.Max(s => s.Right), page, ref column, lines);
            Order(rows[end..], from, to, page, ref column, lines);
            return;
        }

        column++;
        for (var i = 0; i < rows.Count;)
        {
            var row = rows.Skip(i).TakeWhile(s => Math.Abs(s.Y - rows[i].Y) < 0.12 * s.Size).OrderBy(s => s.Left).ToList();
            i += row.Count;
            lines.Add(new Line(row, page, column, from, to));
        }
    }

    // The longest run of segments with an empty strip down it and prose on both sides.
    private static (int Start, int End, double X)? FindColumns(List<Segment> rows)
    {
        (int, int, double)? best = null;
        var most = 0;
        foreach (var x in rows.Select(s => Math.Round(s.Left) - 1).Distinct())
        {
            var start = 0;
            for (var i = 0; i <= rows.Count; i++)
            {
                if (i < rows.Count && (rows[i].Left >= x || rows[i].Right <= x)) continue;
                if (i - start > most && Prose(rows[start..i].Where(s => s.Left < x)) && Prose(rows[start..i].Where(s => s.Left >= x))) (best, most) = ((start, i, x), i - start);
                start = i + 1;
            }
        }

        return best;

        // Lines of some length, at least four of them: the columns of a table are narrower or have fewer.
        static bool Prose(IEnumerable<Segment> side)
        {
            var list = side.ToList();
            return list.Count >= 4 && list.Select(s => (s.Right - s.Left) / s.Size).Order().ElementAt(list.Count / 2) > 11;
        }
    }

    // ---- paragraphs ----------------------------------------------------------------------------------------------------

    private void Write(List<Line> lines)
    {
        var afterTable = false;   // a table ends its own paragraph
        for (var i = 0; i < lines.Count;)
        {
            var rows = Table(lines, i, out var used);
            var end = rows is null ? ParagraphEnd(lines, i) : i + used;
            var newPage = i > 0 && lines[i].Page != lines[i - 1].Page
                && (lines[i - 1].Y < top + 0.65 * (bottom - top) || pages[lines[i].Page].Scanned || pages[lines[i - 1].Page].Scanned);
            if (newPage) items.Add(Element.HPg);
            else if (i > 0 && !afterTable) items.Add(Element.HRt);
            // An empty line where the file has the room of one.
            if (i > 0 && !newPage && lines[i].Page == lines[i - 1].Page && lines[i].Column == lines[i - 1].Column && lines[i].Picture is null
                && lines[i].Y - lines[i - 1].Y > 1.9 * Math.Max(lines[i].Size, lines[i - 1].Size) && lines[i].Y - lines[i - 1].Y > 1.45 * Leading(lines, i)) items.Add(Element.HRt);
            if (rows is not null) WriteTable(rows, lines[i].Page);
            else if (lines[i].Picture is { } picture) items.Add(new Element(CodeKind.Picture, 0, picture));
            else WriteParagraph(lines[i..end]);
            afterTable = rows is not null;
            i = end;
        }

        Change(new TextState(doc.InitialFontName, doc.InitialFontSize));
    }

    // The usual distance between the lines of the column a line is in.
    private static double Leading(List<Line> lines, int i)
    {
        var gaps = new List<double>();
        for (var k = Math.Max(1, i - 30); k < Math.Min(lines.Count, i + 30); k++)
            if (lines[k].Page == lines[i].Page && lines[k].Column == lines[i].Column && lines[k - 1].Column == lines[i].Column && lines[k - 1].Page == lines[i].Page && Math.Abs(lines[k].Size - lines[i].Size) < 1)
                gaps.Add(lines[k].Y - lines[k - 1].Y);
        return gaps.Count < 3 ? 1.2 * lines[i].Size : gaps.Order().ElementAt(gaps.Count / 3);
    }

    private static bool Marker(Segment s) => s.Text is var t && (t is "\u2022" or "\u25cf" or "\u25aa" or "\u25e6" or "\u00b7" or "-" or "\u2013" or "\u2014" or "o" or "*" or "\uf0b7"
        || t.Length <= 6 && t[^1] is '.' or ')' && t.Trim('(', ')', '.') is { Length: > 0 and <= 4 } n && (n.All(char.IsAsciiDigit) || n.Length == 1 || n.All(c => "ivxIVX".Contains(c, StringComparison.Ordinal))));

    // Where text starts on a line, past the mark of a list.
    private static double TextLeft(Line l) => l.Parts.Count == 2 && Marker(l.Parts[0]) ? l.Parts[1].Left : l.Left;

    private static int ParagraphEnd(List<Line> lines, int start)
    {
        var first = lines[start];
        if (first.Picture is not null || (first.Parts.Count > 1 && !(first.Parts.Count == 2 && Marker(first.Parts[0])))) return start + 1;
        var i = start + 1;
        for (; i < lines.Count; i++)
        {
            var (before, line) = (lines[i - 1], lines[i]);
            if (line.Picture is not null || line.Parts.Count > 1 || Math.Abs(line.Size - before.Size) > 0.1 * before.Size) break;
            var together = line.Page == before.Page && line.Column == before.Column;
            if (together && line.Y - before.Y > 1.3 * Leading(lines, i)) break;
            // The first word would have had room on the line before: that line ended by itself.
            var word = line.Parts[0].Glyphs.Skip(1).TakeWhile(g => !g.SpaceBefore).Select(g => g.Right).LastOrDefault(line.Parts[0].Glyphs[0].Right) - line.Left;
            var centred = Math.Abs(before.Left - before.ColumnLeft - (before.ColumnRight - before.Right)) < 6 && before.Left - before.ColumnLeft > 12;
            var room = before.ColumnRight - before.Right + (centred ? before.Left - before.ColumnLeft : 0);
            if (room > word + 0.5 * line.Size) break;
            if (together)
            {
                // An indent starts a paragraph, except for the first line of one that hangs.
                var indent = line.Left - TextLeft(before);
                if (indent > 0.8 * line.Size && !(centred || i == start + 1 && i + 1 < lines.Count && Math.Abs(lines[i + 1].Left - line.Left) < 2 && lines[i + 1].Page == line.Page && lines[i + 1].Column == line.Column)) break;
            }
            else
            {
                // Over a column or page end, only a sentence that goes on.
                if (before.Parts[^1].Glyphs[^1].Text[^1] is '.' or '!' or '?' or ':' || !char.IsLower(line.Parts[0].Glyphs[0].Text[0])) break;
            }
        }

        return i;
    }

    private void WriteParagraph(List<Line> lines)
    {
        var (from, to) = (lines[0].ColumnLeft, lines[0].ColumnRight);
        var em = lines[0].Size;
        var marked = lines[0].Parts.Count == 2 && Marker(lines[0].Parts[0]);
        var inside = lines.All(l => l.Left - from > 1.5 * em && Math.Abs(l.Left - from - (to - l.Right)) < Math.Max(6, 0.04 * (to - from)));
        var just = lines.Count > 1 || lines[0].Parts.Count == 1 || marked
            ? inside ? Justification.Center
            : lines.All(l => l.Left - from > 6 * em && to - l.Right < 3) ? Justification.Right
            : lines.Count > 2 && lines.SkipLast(1).All(l => l.ColumnRight - l.Right < 2.5) ? Justification.Full : Justification.Left
            : Justification.Left;
        if (just != state.Justification)
        {
            items.Add(new Element(CodeKind.Justification, (int)just));
            state.Justification = just;
        }

        if (just is Justification.Left or Justification.Full)
        {
            // Half an inch to a tab stop, as a new document has.
            int Stops(double x) => (int)Math.Clamp(Math.Round((x - from) / 36), 0, 12);
            var body = lines.Count > 1 ? lines.Skip(1).Min(l => l.Left - l.ColumnLeft) + from : marked ? lines[0].Left : TextLeft(lines[0]);
            var start = lines[0].Left;
            var block = Stops(marked ? start : Math.Min(body, start));
            for (var k = 0; k < block; k++) items.Add(new Element(CodeKind.Indent));
            if (!marked && lines.Count > 1 && start - body > 0.8 * em) items.Add(Element.Tab);
        }

        for (var n = 0; n < lines.Count; n++)
        {
            var line = lines[n];
            for (var k = 0; k < line.Parts.Count; k++)
            {
                if (k > 0)
                {
                    var atRight = k == line.Parts.Count - 1 && !marked && line.ColumnRight - line.Right < 3;
                    items.Add(marked ? new Element(CodeKind.Indent) : atRight ? new Element(CodeKind.FlushRight) : Element.Tab);
                }

                Letters(line.Parts[k].Glyphs);
            }

            if (n + 1 == lines.Count) break;
            // A word broken over two lines is one word again.
            var next = lines[n + 1].Parts[0].Glyphs[0].Text[0];
            if (items[^1].IsChar && items[^1].Value is '-' or 0xAD or 0x2010 && char.IsLower(next) && items.Count > 1 && items[^2].IsChar && char.IsLetter((char)Math.Min(items[^2].Value, 0xFFFF))) items.RemoveAt(items.Count - 1);
            else if (!items[^1].IsChar || items[^1].Value is not ('-' or 0x2013 or 0x2014 or '/')) items.Add(Element.Char(' '));
        }
    }

    private void Letters(List<Glyph> glyphs)
    {
        foreach (var g in glyphs)
        {
            var wanted = new TextState(g.Look.Font, g.Look.Size) { Attributes = g.Look.Attributes, Color = g.Look.Color, Justification = state.Justification };
            // Not between a word and its space: codes stay beside the letters they are for.
            if (g.SpaceBefore) items.Add(Element.Char(' '));
            Change(wanted);
            items.AddRange(WpDocument.ToElements(g.Text));
        }
    }

    private void Change(TextState wanted)
    {
        items.AddRange(ClipboardFormats.Transition(state, wanted));
        state = wanted;
    }

    // ---- tables --------------------------------------------------------------------------------------------------------

    private sealed record Rebuilt(List<List<Segment>[]> Rows, double[] Widths);

    // Lines of three or more parts that stand under each other.
    private static Rebuilt? Table(List<Line> lines, int start, out int used)
    {
        used = 0;
        if (lines[start].Parts.Count < 3) return null;
        var columns = lines[start].Parts.Select(p => (p.Left, p.Right)).ToList();
        var end = start + 1;
        for (; end < lines.Count; end++)
        {
            var line = lines[end];
            if (line.Picture is not null || line.Page != lines[start].Page || line.Column != lines[start].Column || line.Y - lines[end - 1].Y > 3.2 * line.Size) break;
            var merged = new List<(double Left, double Right)>(columns);
            var fits = true;
            foreach (var p in line.Parts)
            {
                var over = merged.Where(c => p.Left < c.Right + 2 && p.Right > c.Left - 2).ToList();
                if (over.Count > 1) { fits = false; break; }
                if (over.Count == 1) merged[merged.IndexOf(over[0])] = (Math.Min(over[0].Left, p.Left), Math.Max(over[0].Right, p.Right));
                else if (line.Parts.Count >= 3) merged.Add((p.Left, p.Right));
                else { fits = false; break; }
            }

            merged.Sort();
            // Two of a line's parts may not be in one column, nor two columns run together.
            if (!fits || merged.Zip(merged.Skip(1)).Any(m => m.First.Right > m.Second.Left) || line.Parts.Select(p => merged.FindIndex(c => p.Left >= c.Left && p.Right <= c.Right)).Distinct().Count() < line.Parts.Count) break;
            // One part alone goes on with a cell above, unless it is in the first column.
            if (line.Parts.Count < 2 && line.Left < merged[1].Left) break;
            columns = merged;
        }

        if (end - start < 2 || lines[start..end].Count(l => l.Parts.Count >= 3) < 2 || columns.Count > 12) return null;
        var rows = new List<List<Segment>[]>();
        foreach (var line in lines[start..end])
        {
            var at = line.Parts.Select(p => columns.FindIndex(c => p.Left >= c.Left && p.Right <= c.Right)).ToList();
            // A line without a first cell, close under the last, is more of its text.
            if (rows.Count == 0 || at[0] == 0 || line.Y - lines[lines.IndexOf(line) - 1].Y > 1.5 * line.Size) rows.Add([.. columns.Select(_ => new List<Segment>())]);
            for (var k = 0; k < at.Count; k++) rows[^1][at[k]].Add(line.Parts[k]);
        }

        used = end - start;
        var edges = columns.Zip(columns.Skip(1), (a, b) => (a.Right + b.Left) / 2).ToList();
        edges.Insert(0, Math.Min(lines[start].ColumnLeft, columns[0].Left));
        edges.Add(Math.Max(lines[start].ColumnRight, columns[^1].Right));
        return new Rebuilt(rows, [.. edges.Zip(edges.Skip(1), (a, b) => Math.Max((b - a) / 72, 0.2))]);
    }

    private void WriteTable(Rebuilt table, int page)
    {
        var scale = Math.Min(1, doc.Page.TextWidth / table.Widths.Sum());
        items.Add(new Element(CodeKind.TableStart, table.Widths.Length, new TableData(table.Rows.Count, null, [.. table.Widths.Select(w => w * scale)], pages[page].Rules >= table.Rows.Count ? TableBorders.Grid : TableBorders.None)));
        foreach (var cell in table.Rows.SelectMany(r => r))
        {
            for (var k = 0; k < cell.Count; k++)
            {
                if (k > 0) items.Add(Element.Char(' '));
                Letters(cell[k].Glyphs);
            }

            items.Add(new Element(CodeKind.Cell));
        }
    }
}
