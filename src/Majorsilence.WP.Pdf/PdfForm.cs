using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Majorsilence.WP.Document;

namespace Majorsilence.WP.Pdf;

/// <summary>A form field to put on a page of a PDF. Places and sizes are in points, down from the top-left corner.</summary>
/// <param name="Page">The page, from 0.</param>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Field">What the field is.</param>
/// <param name="FontSize">The size of its text.</param>
/// <param name="Color">The colour of its text (0xRRGGBB).</param>
/// <param name="Lines">The text shown in it at first, with the baseline of each line below the top edge.</param>
/// <param name="CheckMark">The strokes of a check mark, from the top-left corner.</param>
public sealed record PdfFormField(int Page, double X, double Y, double Width, double Height, FormFieldData Field, double FontSize, int Color, IReadOnlyList<(string Text, double Baseline)> Lines,
    IReadOnlyList<((double X, double Y) From, (double X, double Y) To)> CheckMark);

/// <summary>
/// Adds fields to fill in to a PDF file made by the drawing library of this program. That library writes plain objects and a
/// plain cross-reference table, so what is new can go after the end of the file as an update, as the PDF format provides for.
/// This does not read PDF files of any other kind.
/// </summary>
public static partial class PdfForm
{
    private const int Required = 1 << 1, Multiline = 1 << 12, Combo = 1 << 17;

    /// <summary>Returns the file with the fields added. Their outlines are not: the pages should have them, so that every program shows them.</summary>
    public static byte[] AddFields(byte[] pdf, IReadOnlyList<PdfFormField> fields)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(fields);
        if (fields.Count == 0) return pdf;
        var update = new Update(pdf);
        var pages = update.Pages();
        var helvetica = update.Add("<</Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding>>");
        var dingbats = update.Add("<</Type /Font /Subtype /Type1 /BaseFont /ZapfDingbats>>");
        var fonts = $"/Font <</Helv {helvetica} 0 R /ZaDb {dingbats} 0 R>>";
        var names = new HashSet<string>(StringComparer.Ordinal);
        var all = new List<int>();
        var onPage = new Dictionary<int, List<int>>();
        foreach (var f in fields)
        {
            var page = pages[f.Page];
            var number = update.Add(Widget(update, f, page.Number, page.Height, UniqueName(f.Field.Name, names), fonts));
            all.Add(number);
            if (!onPage.TryGetValue(page.Number, out var list)) onPage[page.Number] = list = [];
            list.Add(number);
        }

        foreach (var (page, widgets) in onPage) update.AddEntry(page, "/Annots [" + References(widgets) + "]");
        update.AddEntry(update.Root, $"/AcroForm <</Fields [{References(all)}] /DR <<{fonts}>> /DA (/Helv 0 Tf 0 g)>>");
        return update.Write();
    }

    /// <summary>Gets whether every PDF program can show a text in a field: the font they all have holds only Western European letters.</summary>
    public static bool CanShow(string text) => text.All(c => c == '\n' || WinAnsi(c) >= 0);

    private static string References(IEnumerable<int> objects) => string.Join(' ', objects.Select(o => Invariant($"{o} 0 R")));

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);

    // Two fields of one name are one field to a PDF program, and a full stop divides a name into levels.
    private static string UniqueName(string name, HashSet<string> taken)
    {
        name = name.Replace('.', '_');
        var unique = name;
        for (var n = 2; !taken.Add(unique); n++) unique = Invariant($"{name}_{n}");
        return unique;
    }

    private static string Widget(Update update, PdfFormField f, int page, double pageHeight, string name, string fonts)
    {
        var bottom = pageHeight - f.Y - f.Height;
        var color = Invariant($"{(f.Color >> 16 & 255) / 255.0:0.###} {(f.Color >> 8 & 255) / 255.0:0.###} {(f.Color & 255) / 255.0:0.###}");
        var o = new StringBuilder(Invariant($"<</Type /Annot /Subtype /Widget /F 4 /P {page} 0 R /Rect [{f.X:0.###} {bottom:0.###} {f.X + f.Width:0.###} {bottom + f.Height:0.###}] /T {Text(name)} /TU {Text(f.Field.Name)}"));
        var flags = f.Field.Required ? Required : 0;

        int Appearance(string content)
        {
            var bytes = Encoding.Latin1.GetBytes(content);
            return update.Add(Invariant($"<</Type /XObject /Subtype /Form /BBox [0 0 {f.Width:0.###} {f.Height:0.###}] /Resources <<{fonts}>> /Length {bytes.Length}>>\nstream\n{content}\nendstream"));
        }

        if (f.Field.Kind == FormFieldKind.CheckBox)
        {
            var mark = new StringBuilder(Invariant($"q {color} RG 1 w\n"));
            foreach (var (from, to) in f.CheckMark) mark.Append(Invariant($"{from.X:0.###} {f.Height - from.Y:0.###} m {to.X:0.###} {f.Height - to.Y:0.###} l S\n"));
            var state = f.Field.IsChecked ? "/Yes" : "/Off";
            o.Append(Invariant($" /MK <</CA (8)>> /FT /Btn /Ff {flags} /V {state} /AS {state} /DA (/ZaDb 0 Tf {color} rg) /AP <</N <</Yes {Appearance(mark + "Q\n")} 0 R /Off {Appearance("")} 0 R>>>>>>"));
            return o.ToString();
        }

        var text = new StringBuilder();
        text.Append(Invariant($"/Tx BMC\nq 1 1 {f.Width - 2:0.###} {f.Height - 2:0.###} re W n BT /Helv {f.FontSize:0.###} Tf {color} rg\n"));
        foreach (var (line, baseline) in f.Lines) text.Append(Invariant($"1 0 0 1 2 {f.Height - baseline:0.###} Tm ")).Append(Shown(line)).Append(" Tj\n");
        text.Append("ET Q\nEMC\n");
        if (f.Field.Kind == FormFieldKind.List) flags |= Combo;
        else if (f.Field.Lines > 1) flags |= Multiline;
        o.Append(Invariant($" /FT {(f.Field.Kind == FormFieldKind.List ? "/Ch" : "/Tx")} /Ff {flags} /V {Text(f.Field.Value)} /DV {Text(f.Field.Value)} /DA (/Helv {f.FontSize:0.###} Tf {color} rg)"));
        if (f.Field.Kind == FormFieldKind.List) o.Append(" /Opt [").AppendJoin(' ', f.Field.ChoiceList.Select(Text)).Append(']');
        // Text the standard font has no letters for is left to the program that shows the form.
        if (CanShow(f.Field.Value)) o.Append(Invariant($" /AP <</N {Appearance(text.ToString())} 0 R>>"));
        return o.Append(">>").ToString();
    }

    // ---- strings -------------------------------------------------------------------------------------------------------

    // A string of the file: plain letters as they are, anything else in UTF-16.
    private static string Text(string text)
    {
        text = text.Replace('\n', '\r');
        return text.All(c => c is '\r' or (>= ' ' and <= '~')) ? Escaped(text) : "<FEFF" + Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(text)) + ">";
    }

    // A string to draw with the standard font.
    private static string Shown(string text) => Escaped(string.Concat(text.Select(c => (char)(WinAnsi(c) is >= 0 and var code ? code : '?'))));

    private static string Escaped(string text)
        => "(" + string.Concat(text.Select(c => c is '(' or ')' or '\\' ? "\\" + c : c is < ' ' or > '~' ? "\\" + Convert.ToString(c, 8).PadLeft(3, '0') : c.ToString())) + ")";

    private const string From80 = "\u20AC\0\u201A\u0192\u201E\u2026\u2020\u2021\u02C6\u2030\u0160\u2039\u0152\0\u017D\0\0\u2018\u2019\u201C\u201D\u2022\u2013\u2014\u02DC\u2122\u0161\u203A\u0153\0\u017E\u0178";

    private static int WinAnsi(char c) => c is (>= ' ' and <= '~') or (>= '\u00A0' and <= '\u00FF') ? c : c == 0 ? -1 : From80.IndexOf(c, StringComparison.Ordinal) is >= 0 and var at ? 0x80 + at : -1;

    // ---- the file ------------------------------------------------------------------------------------------------------

    /// <summary>A file with objects to add or change after its end.</summary>
    private sealed partial class Update
    {
        private readonly byte[] original;
        private readonly string text;
        private readonly Dictionary<int, int> offsets = [];
        private readonly SortedDictionary<int, string> changed = [];
        private readonly int start;
        private readonly string trailer;
        private int size;

        public int Root { get; }

        public Update(byte[] pdf)
        {
            original = pdf;
            text = Encoding.Latin1.GetString(pdf);
            var last = text.LastIndexOf("startxref", StringComparison.Ordinal);
            if (last < 0 || StartPattern().Match(text, last) is not { Success: true } where) throw Unknown();
            start = Number(where.Groups[1].Value);
            if (start >= text.Length || TablePattern().Match(text, start) is not { Success: true } head || head.Index != start) throw Unknown();
            var at = head.Index + head.Length;
            while (SectionPattern().Match(text, at) is { Success: true } section && section.Index == at)
            {
                var (first, count) = (Number(section.Groups[1].Value), Number(section.Groups[2].Value));
                at += section.Length;
                if (count > (text.Length - at) / 20) throw Unknown();
                for (var n = 0; n < count; n++, at += 20)
                    if (text[at + 17] == 'n') offsets[first + n] = Number(text.Substring(at, 10));
            }

            trailer = text[at..last].Trim();
            if (!trailer.StartsWith("trailer", StringComparison.Ordinal) || trailer.Contains("/Prev", StringComparison.Ordinal)) throw Unknown();
            size = Number(SizePattern().Match(trailer).Groups[1].Value);
            Root = Number(RootPattern().Match(trailer).Groups[1].Value);
        }

        private static InvalidDataException Unknown() => new("The PDF is not laid out as expected, so fields cannot be added to it.");

        private static int Number(string digits) => int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : throw Unknown();

        /// <summary>Gets the pages in order, with their heights.</summary>
        public List<(int Number, double Height)> Pages()
        {
            var result = new List<(int, double)>();
            Walk(Number(PagesPattern().Match(Object(Root)).Groups[1].Value), 0);
            return result;

            void Walk(int number, int depth)
            {
                if (depth > 40) throw Unknown();
                var node = Object(number);
                if (KidsPattern().Match(node) is { Success: true } kids)
                {
                    foreach (Match kid in ReferencePattern().Matches(kids.Groups[1].Value)) Walk(Number(kid.Groups[1].Value), depth + 1);
                    return;
                }

                if (BoxPattern().Match(node) is not { Success: true } box || !double.TryParse(box.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var height)) throw Unknown();
                result.Add((number, height));
            }
        }

        private string Object(int number)
        {
            if (changed.TryGetValue(number, out var now)) return now;
            if (!offsets.TryGetValue(number, out var offset) || offset >= text.Length) throw Unknown();
            var head = Invariant($"{number} 0 obj");
            var end = text.IndexOf("endobj", offset, StringComparison.Ordinal);
            if (end < 0 || string.CompareOrdinal(text, offset, head, 0, head.Length) != 0) throw Unknown();
            return text[(offset + head.Length)..end].Trim();
        }

        public int Add(string body)
        {
            changed[size] = body;
            return size++;
        }

        /// <summary>Adds an entry to a dictionary.</summary>
        public void AddEntry(int number, string entry)
        {
            var body = Object(number);
            if (!body.StartsWith("<<", StringComparison.Ordinal) || body.Contains(entry[..entry.IndexOf(' ', StringComparison.Ordinal)], StringComparison.Ordinal)) throw Unknown();
            changed[number] = "<<" + entry + " " + body[2..];
        }

        public byte[] Write()
        {
            var o = new MemoryStream();
            void Put(string s) => o.Write(Encoding.Latin1.GetBytes(s));
            o.Write(original);
            Put("\n");
            var table = new StringBuilder("xref\n");
            foreach (var (number, body) in changed)
            {
                table.Append(Invariant($"{number} 1\n{o.Position:D10} 00000 n \n"));
                Put(Invariant($"{number} 0 obj\n{body}\nendobj\n"));
            }

            var at = o.Position;
            Put(table.ToString());
            var last = SizePattern().Replace(trailer, Invariant($"/Size {size}"), 1);
            Put(last[..last.LastIndexOf(">>", StringComparison.Ordinal)] + Invariant($" /Prev {start}>>\nstartxref\n{at}\n%%EOF\n"));
            return o.ToArray();
        }

        [GeneratedRegex(@"startxref\s+(\d+)")] private static partial Regex StartPattern();
        [GeneratedRegex(@"xref\r?\n")] private static partial Regex TablePattern();
        [GeneratedRegex(@"(\d+) (\d+) ?\r?\n")] private static partial Regex SectionPattern();
        [GeneratedRegex(@"/Size\s+(\d+)")] private static partial Regex SizePattern();
        [GeneratedRegex(@"/Root\s+(\d+) 0 R")] private static partial Regex RootPattern();
        [GeneratedRegex(@"/Pages\s+(\d+) 0 R")] private static partial Regex PagesPattern();
        [GeneratedRegex(@"/Kids\s*\[([^\]]*)\]")] private static partial Regex KidsPattern();
        [GeneratedRegex(@"(\d+) 0 R")] private static partial Regex ReferencePattern();
        [GeneratedRegex(@"/MediaBox\s*\[\s*0\s+0\s+[\d.]+\s+([\d.]+)\s*\]")] private static partial Regex BoxPattern();
    }
}
