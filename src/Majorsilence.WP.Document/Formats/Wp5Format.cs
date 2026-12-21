// Reader for WordPerfect 5.0 and 5.1 documents. The byte-level facts (group framing, group layouts, the prefix packets that
// name fonts, the margin and justification codes) come from libwpd's WP5 parser (src/lib/WP5*.cpp), https://sourceforge.net/p/libwpd/code,
// MPL 2.0 / LGPL 2.1+, used here under the LGPL 2.1 or later option; see NOTICE. It reads into this project's code stream
// rather than emitting librevenge events, so there is no WP5 writer: a WP5 document is saved as WordPerfect 6.
using System.Buffers.Binary;
using System.Text;
using Majorsilence.Wpd.Wp6;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Reads WordPerfect 5.0 and 5.1 documents.</summary>
public static class Wp5Format
{
    private static readonly int[] FixedSizes = [4, 9, 11, 3, 3, 5, 6, 7, 4, 5, 6, 6, 8, 10, 10, 12];

    /// <summary>Returns whether the bytes look like an unencrypted WordPerfect 5.x document.</summary>
    public static bool CanRead(ReadOnlySpan<byte> data)
        => data.Length > 32 && data[0] == 0xFF && data[1] == 'W' && data[2] == 'P' && data[3] == 'C' && data[9] == 0x0A
           && data[10] == 0 && data[12] == 0 && data[13] == 0 && BinaryPrimitives.ReadUInt32LittleEndian(data[4..]) is >= 16 and var off && off <= data.Length;

    /// <summary>Reads a document. Throws <see cref="InvalidDataException"/> when the bytes are not a readable WordPerfect 5 file.</summary>
    public static WpDocument Read(byte[] data)
    {
        if (!CanRead(data)) throw new InvalidDataException("Not a WordPerfect 5 document, or it is encrypted.");
        var docOffset = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4));
        var doc = new WpDocument();
        var fonts = ReadFonts(data);
        if (fonts.Count > 0)
        {
            doc.InitialFontName = fonts[0].Name;
            if (fonts[0].Size > 0) doc.InitialFontSize = fonts[0].Size;
        }

        var items = new List<Element>(data.Length - docOffset);
        Decode(data, docOffset, items, fonts, doc);
        doc.Load(items);
        return doc;
    }

    private sealed record FontInfo(string Name, double Size);

    // ---- prefix packets ------------------------------------------------------------------------------------------------

    private static List<FontInfo> ReadFonts(byte[] d)
    {
        var result = new List<FontInfo>();
        var packets = new Dictionary<int, (int Offset, int Size)>();
        var seen = new HashSet<int>();
        var pos = 16;
        while (pos + 10 <= d.Length && seen.Add(pos))
        {
            var type = U16(d, pos);
            var count = U16(d, pos + 2);
            var blockSize = U16(d, pos + 4);
            var next = (int)U32(d, pos + 6);
            if (type != 0xFFFB || count != 5 || blockSize != 50) break;
            var corrupt = false;
            for (var i = 0; i < count - 1; i++)
            {
                var p = pos + 10 + i * 10;
                if (p + 10 > d.Length) { corrupt = true; break; }
                var t = U16(d, p);
                if (t is > 0x02FF and < 0xFFFB) { corrupt = true; break; }
                if (t is not (0 or 0xFFFF)) packets[t] = ((int)U32(d, p + 6), (int)U32(d, p + 2));
            }

            if (corrupt || next == 0 || next >= d.Length) break;
            pos = next;
        }

        var listType = packets.ContainsKey(15) ? 15 : packets.ContainsKey(2) ? 2 : 0;
        if (listType == 0) return result;
        var (lo, ls) = packets[listType];
        var names = new Dictionary<int, string>();
        if (packets.TryGetValue(7, out var pool) && pool.Offset >= 0 && pool.Offset + pool.Size <= d.Length)
        {
            var p = pool.Offset;
            var end = pool.Offset + pool.Size;
            while (p < end)
            {
                var start = p;
                while (p < end && d[p] != 0) p++;
                names[start - pool.Offset] = Encoding.Latin1.GetString(d, start, p - start);
                p++;
            }
        }

        for (var i = 0; i < ls / 86 && lo + (i + 1) * 86 <= d.Length; i++)
        {
            var e = lo + i * 86;
            var nameOffset = U16(d, e + 18);
            var size = (listType == 2 ? U16(d, e + 22) : U16(d, e + 47)) / 50;
            result.Add(new FontInfo(names.GetValueOrDefault(nameOffset, TextState.DefaultFont), size));
        }

        return result;
    }

    // ---- body ----------------------------------------------------------------------------------------------------------

    private static void Decode(byte[] d, int start, List<Element> items, List<FontInfo> fonts, WpDocument doc, bool inSubDocument = false)
    {
        var pos = start;
        var seenText = false;
        while (pos < d.Length)
        {
            var b = d[pos];
            pos++;
            if (b is 0 or 0x7F or 0xFF) continue;
            if (b <= 0x1F)
            {
                switch (b)
                {
                    case 0x0A: items.Add(Element.HRt); break;
                    case 0x0B or 0x0D: items.Add(Element.Char(' ')); break;
                    case 0x0C: items.Add(Element.HPg); break;
                }

                continue;
            }

            if (b <= 0x7E)
            {
                items.Add(Element.Char(b));
                seenText = true;
                continue;
            }

            if (b <= 0xBF)
            {
                var e = SingleByte(b);
                if (e is { } el)
                {
                    items.Add(el);
                    seenText |= el.Kind == CodeKind.Char;
                }

                continue;
            }

            var g = pos - 1;
            if (b <= 0xCF)
            {
                var size = FixedSizes[b - 0xC0];
                if (g + size > d.Length || d[g + size - 1] != b) continue;   // not a real group: libwpd drops the byte
                var e = Fixed(d, g, b);
                items.Add(e ?? Raw(b, d, g, size));
                if (e is { Kind: CodeKind.Char }) seenText = true;
                pos = g + size;
                continue;
            }

            // Variable-length group: sub (u8), size (u16, bytes minus 4), contents, then size (u16), sub, ID.
            if (g + 4 > d.Length) break;
            var sub = d[g + 1];
            var raw = U16(d, g + 2);
            var len = raw + 4;
            if (g + len > d.Length || len < 8 || U16(d, g + len - 4) != raw || d[g + len - 2] != sub || d[g + len - 1] != b) continue;
            items.Add(Variable(d, g, len, b, sub, fonts, doc, seenText, inSubDocument) ?? Raw(b, d, g, len));
            pos = g + len;
        }
    }

    private static Element? SingleByte(byte b) => b switch
    {
        0x8C or 0x90 or 0x99 => Element.HRt,
        0x93 or 0x94 or 0x95 => Element.Char(' '),
        0xA0 => Element.Char(0xA0),
        0xA9 or 0xAA or 0xAB => Element.Char('-'),
        0xAC or 0xAD or 0xAE => Element.Char(0xAD),
        _ => null,
    };

    private static Element? Fixed(byte[] d, int g, byte id)
    {
        switch (id)
        {
            case 0xC0:
                var cp = Wp6Charsets.ToUnicode(d[g + 1], d[g + 2]);
                return Element.Char(cp ?? '?');
            case 0xC1: return new Element(CodeKind.Tab, d[g + 1]);
            case 0xC2: return (d[g + 1] & 1) == 0 ? new Element(CodeKind.Indent) : new Element(CodeKind.IndentBoth);
            case 0xC3: return d[g + 1] <= 16 ? Element.On(d[g + 1]) : null;
            case 0xC4: return d[g + 1] <= 16 ? Element.Off(d[g + 1]) : null;
            default: return null;
        }
    }

    private static Element? Variable(byte[] d, int g, int len, byte id, byte sub, List<FontInfo> fonts, WpDocument doc, bool seenText, bool inSubDocument)
    {
        var c = g + 4;   // contents
        switch (id)
        {
            case 0xD0:
                switch (sub)
                {
                    case 1 when len >= 12:
                        if (!seenText)
                        {
                            var left = U16(d, c + 4) / 1200.0;
                            var right = U16(d, c + 6) / 1200.0;
                            if (left < doc.Page.Width / 2) doc.Page.Left = left;
                            if (right < doc.Page.Width / 2) doc.Page.Right = right;
                        }

                        return Raw(id, d, g, len, "Lft/Rgt Mar");
                    case 2 when len >= 12:
                    {
                        var v = U16(d, c + 2);
                        var spacing = (sbyte)(v >> 8) + (v & 0xFF) / 255.0;
                        return spacing is > 0 and < 10 ? new Element(CodeKind.LineSpacing, (int)Math.Round(spacing * 100)) : null;
                    }
                    case 5 when len >= 12:
                        if (!seenText)
                        {
                            var top = U16(d, c + 4) / 1200.0;
                            var bottom = U16(d, c + 6) / 1200.0;
                            if (top < doc.Page.Height / 2) doc.Page.Top = top;
                            if (bottom < doc.Page.Height / 2) doc.Page.Bottom = bottom;
                        }

                        return Raw(id, d, g, len, "Top/Bot Mar");
                    case 6 when len >= 9:
                        return new Element(CodeKind.Justification, Math.Min((int)d[c + 1], 4));
                    case 0x0B when len >= c + 190 - g:
                    {
                        var length = U16(d, c + 95) / 1200.0;
                        var width = U16(d, c + 97) / 1200.0;
                        var landscape = d[c + 189] == 1;
                        if (!seenText && length > 1 && width > 1)
                        {
                            doc.Page.Width = landscape ? length : width;
                            doc.Page.Height = landscape ? width : length;
                        }

                        return Raw(id, d, g, len, "Paper Sz/Typ");
                    }
                }

                return null;
            case 0xD1:
                if (sub == 0 && len >= 12) return new Element(CodeKind.Color, (d[c + 3] << 16) | (d[c + 4] << 8) | d[c + 5]);
                if (sub == 1 && len >= c + 26 - g)
                {
                    var number = d[c + 25];
                    var info = number < fonts.Count ? fonts[number] : new FontInfo(TextState.DefaultFont, 12);
                    var size = len >= 36 && c + 30 <= d.Length ? U16(d, c + 28) / 50 : info.Size;
                    return new Element(CodeKind.Font, (int)Math.Round((size > 0 ? size : 12) * 100), info.Name);
                }

                return null;
            case 0xD5 when !inSubDocument && sub is 0 or 2 && len >= 30 && d[c + 7] != 0:
            {
                // The header or footer text is a sub-document of the same kind of codes, after 18 bytes of description.
                var body = d.AsSpan(c + 18, g + len - 4 - (c + 18)).ToArray();
                var subItems = new List<Element>();
                Decode(body, 0, subItems, fonts, new WpDocument(), true);
                var text = new System.Text.StringBuilder();
                var alignment = Justification.Left;
                foreach (var e in subItems)
                {
                    switch (e.Kind)
                    {
                        case CodeKind.Char: text.Append(char.ConvertFromUtf32(e.Value)); break;
                        case CodeKind.HardReturn: text.Append('\n'); break;
                        case CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth: text.Append(' '); break;
                        case CodeKind.Justification: alignment = (Justification)e.Value; break;
                    }
                }

                var trimmed = text.ToString().Trim('\n', ' ');
                if (trimmed.Length > 0)
                {
                    var hf = new HeaderFooter(trimmed, alignment is Justification.Left or Justification.Center or Justification.Right ? alignment : Justification.Left);
                    if (sub == 0) doc.Page.Header ??= hf;
                    else doc.Page.Footer ??= hf;
                }

                return Raw(id, d, g, len, sub == 0 ? "Header A" : "Footer A");
            }

            // The page number inside a header or footer; this group (0xD8, subgroup 3) is assumed from the documents' structure.
            case 0xD8 when inSubDocument && sub == 3:
                return Element.Char(HeaderFooter.PageNumber);
            default:
                return null;
        }
    }

    private static string GroupName(byte id) => id switch
    {
        0xC1 => "Tab", 0xD0 => "Page Fmt", 0xD1 => "Font", 0xD2 => "Define", 0xD4 => "Format", 0xD5 => "Hdr/Ftr", 0xD6 => "Ftn/Endn",
        0xDA => "Box", 0xDC => "Tbl EOL", 0xDD => "Tbl EOP", _ => "Code " + id.ToString("X2", System.Globalization.CultureInfo.InvariantCulture),
    };

    private static Element Raw(byte id, byte[] d, int g, int len, string? label = null)
        => new(CodeKind.Unknown, 0, new RawCode(label ?? GroupName(id), d.AsSpan(g, len).ToArray()));

    private static int U16(byte[] d, int p) => p + 2 <= d.Length ? BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(p)) : 0;

    private static uint U32(byte[] d, int p) => p + 4 <= d.Length ? BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(p)) : 0;
}
