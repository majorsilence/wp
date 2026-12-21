// Reader for WordPerfect for Macintosh 2.x to 3.5e documents, from libwpd's WP3 parser (src/lib/WP3*.cpp),
// https://sourceforge.net/p/libwpd/code, MPL 2.0 / LGPL 2.1+, used here under the LGPL 2.1 or later option; see NOTICE.
// Same family as WordPerfect 5: single-byte codes, fixed groups 0xC0-0xCF, variable groups 0xD0-0xEF (all numbers big-endian).
using System.Buffers.Binary;
using System.Text;
using Majorsilence.Wpd.Wp6;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Reads WordPerfect for Macintosh 2.x-3.5e documents.</summary>
public static class Wp3Format
{
    private static readonly int[] FixedSizes = [5, 8, 7, 4, 4, 7, 10, 7, 4, 5, 6, 6, 7, 9, 7, 4];

    // WP3 attribute number -> this project's attribute number.
    private static readonly Dictionary<int, int> Attributes = new()
    {
        [0] = Attr.Bold, [1] = Attr.Italic, [2] = Attr.Underline, [3] = Attr.Outline, [4] = Attr.Shadow, [8] = Attr.Redline,
        [9] = Attr.Strikeout, [10] = Attr.Subscript, [11] = Attr.Superscript, [12] = Attr.DoubleUnderline, [13] = Attr.ExtraLarge,
        [14] = Attr.VeryLarge, [15] = Attr.Large, [16] = Attr.Small, [17] = Attr.Fine, [18] = Attr.SmallCaps,
    };

    /// <summary>Returns whether the bytes look like an unencrypted WordPerfect Macintosh 2-4 document.</summary>
    public static bool CanRead(ReadOnlySpan<byte> data)
        => data.Length > 16 && data[0] == 0xFF && data[1] == 'W' && data[2] == 'P' && data[3] == 'C' && data[9] == 0x2C
           && data[10] is >= 2 and <= 4 && data[12] == 0 && data[13] == 0
           && BinaryPrimitives.ReadUInt32LittleEndian(data[4..]) is >= 16 and var off && off <= data.Length;

    /// <summary>Reads a document. Throws <see cref="InvalidDataException"/> when the bytes are not a readable WP3 file.</summary>
    public static WpDocument Read(byte[] d)
    {
        if (!CanRead(d)) throw new InvalidDataException("Not a WordPerfect for Macintosh document, or it is encrypted.");
        var doc = new WpDocument { InitialFontName = "Geneva", InitialFontSize = 12 };
        var items = new List<Element>(d.Length);
        var pos = (int)BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(4));
        var seenText = false;
        var undoStart = -1;   // text WordPerfect kept only for undo ("invalid text") is dropped, as libwpd does
        while (pos < d.Length)
        {
            var b = d[pos++];
            if (b is 0 or 0x7F or 0xFF || b <= 0x1F) continue;
            if (b <= 0x7E) { items.Add(Element.Char(b)); seenText = true; continue; }
            if (b <= 0xBF)
            {
                Element? e = b switch
                {
                    0x80 => Element.HRt, 0x81 => Element.HPg, 0x82 => Element.Tab, 0x84 => new Element(CodeKind.Indent), 0x85 => new Element(CodeKind.IndentBoth),
                    0x96 => Element.Char('-'), 0x97 => Element.Char(0xAD), 0xA0 => Element.Char(0xA0), _ => null,
                };
                if (e is { } el) { items.Add(el); seenText |= el.Kind == CodeKind.Char; }
                continue;
            }

            var g = pos - 1;
            if (b <= 0xCF)
            {
                var size = FixedSizes[b - 0xC0];
                if (g + size > d.Length || d[g + size - 1] != b) continue;
                if (b == 0xCD && d[g + 1] == 0 && undoStart < 0) undoStart = items.Count;
                else if (b == 0xCD && d[g + 1] == 1 && undoStart >= 0)
                {
                    items.RemoveRange(undoStart, items.Count - undoStart);
                    undoStart = -1;
                }

                var e = Fixed(d, g, b);
                items.Add(e ?? Raw(b, d, g, size));
                seenText |= e is { Kind: CodeKind.Char };
                pos = g + size;
                continue;
            }

            if (b > 0xEF || g + 4 > d.Length) continue;
            var sub = d[g + 1];
            var raw = BinaryPrimitives.ReadUInt16BigEndian(d.AsSpan(g + 2));
            var len = raw + 4;
            if (len < 8 || g + len > d.Length || BinaryPrimitives.ReadUInt16BigEndian(d.AsSpan(g + len - 4)) != raw || d[g + len - 2] != sub || d[g + len - 1] != b) continue;
            foreach (var e in Variable(d, g, len, b, sub, doc, seenText)) items.Add(e);
            pos = g + len;
        }

        if (undoStart >= 0) items.RemoveRange(undoStart, items.Count - undoStart);
        doc.Load(items);
        return doc;
    }

    private static Element? Fixed(byte[] d, int g, byte id)
    {
        var c = g + 1;
        switch (id)
        {
            case 0xC0:
            {
                var mac = d[c];
                if (mac >= 0x20) return Element.Char(MacTables.MacRoman[mac - 0x20]);
                if (d[c + 1] == 0xFF && d[c + 2] is 0xFE or 0xFF) return Raw(id, d, g, 5);
                return Element.Char(Wp6Charsets.ToUnicode(d[c + 2], d[c + 1]) ?? '?');
            }

            case 0xC1:
                return d[c] switch
                {
                    0 or 1 or 2 or 6 => Element.Tab,
                    4 => Element.Char(' '),
                    _ => null,
                };
            case 0xC2:
                return d[c] switch { 0 => new Element(CodeKind.Indent), 1 => new Element(CodeKind.IndentBoth), _ => null };
            case 0xC3:
                return Attributes.TryGetValue(d[c], out var attr) ? ((d[c + 1] & 1) == 1 ? Element.On(attr) : Element.Off(attr)) : null;
            default:
                return null;
        }
    }

    private static IEnumerable<Element> Variable(byte[] d, int g, int len, byte id, byte sub, WpDocument doc, bool seenText)
    {
        var c = g + 4;
        switch (id)
        {
            case 0xDC:
                switch (sub)
                {
                    case 0x00 or 0x01: yield return Element.Char(' '); yield break;
                    case 0x02 or 0x04 or 0x06 or 0x0A: yield return Element.HRt; yield break;
                    case 0x03 or 0x0B: yield return Element.HRt; yield break;
                    case 0x05 or 0x07: yield return Element.HPg; yield break;
                    case 0x0C or 0x0D: yield return Element.Char('-'); yield break;
                    case 0x0E or 0x0F: yield return Element.Char(0xAD); yield break;
                }

                break;
            case 0xD1 when sub == 0 && len >= 20:
                yield return new Element(CodeKind.Color, (d[c + 6] << 16) | (d[c + 8] << 8) | d[c + 10]);
                yield break;
            case 0xD1 when sub == 1 && len >= 20:
            {
                var n = d[c + 12];
                var sb = new StringBuilder();
                for (var i = 0; i < n && c + 13 + i < g + len - 4; i++)
                {
                    var ch = d[c + 13 + i];
                    sb.Append(ch <= 0x7F ? (char)ch : (char)MacTables.MacRoman[Math.Max(ch - 0x20, 0)]);
                }

                if (sb.Length > 0) { yield return new Element(CodeKind.Font, 0, sb.ToString()); yield break; }
                break;
            }

            case 0xD1 when sub == 2 && len >= 12:
            {
                var pt = BinaryPrimitives.ReadUInt16BigEndian(d.AsSpan(c + 2));
                if (pt is > 0 and < 1000) { yield return new Element(CodeKind.FontSize, pt * 100); yield break; }
                break;
            }

            case 0xD0 when sub == 2 && len >= 16:
            {
                var spacing = FixedPoint(BinaryPrimitives.ReadUInt32BigEndian(d.AsSpan(c + 4)));
                if (spacing is > 0 and < 10) { yield return new Element(CodeKind.LineSpacing, (int)Math.Round(spacing * 100)); yield break; }
                break;
            }

            case 0xD0 when sub == 6 && len >= 9:
                yield return new Element(CodeKind.Justification, d[c + 1] switch { 1 => (int)Justification.Center, 2 => (int)Justification.Right, 3 => (int)Justification.Full, 4 => (int)Justification.FullAllLines, _ => (int)Justification.Left });
                yield break;
            case 0xD0 when sub is 1 or 5 && len >= 24:
                if (!seenText)
                {
                    var first = BinaryPrimitives.ReadUInt32BigEndian(d.AsSpan(c + 8));
                    var second = BinaryPrimitives.ReadUInt32BigEndian(d.AsSpan(c + 12));
                    var a = first == 0x80000000 ? -1 : FixedPoint(first) / 72;
                    var b = second == 0x80000000 ? -1 : FixedPoint(second) / 72;
                    if (sub == 1)
                    {
                        if (a is >= 0 && a < doc.Page.Width / 2) doc.Page.Left = a;
                        if (b is >= 0 && b < doc.Page.Width / 2) doc.Page.Right = b;
                    }
                    else
                    {
                        if (a is >= 0 && a < doc.Page.Height / 2) doc.Page.Top = a;
                        if (b is >= 0 && b < doc.Page.Height / 2) doc.Page.Bottom = b;
                    }
                }

                break;
        }

        yield return Raw(id, d, g, len);
    }

    private static double FixedPoint(uint v) => (short)(v >> 16) + (v & 0xFFFF) / 65535.0;

    private static Element Raw(byte id, byte[] d, int g, int len)
        => new(CodeKind.Unknown, 0, new RawCode(id switch
        {
            0xC1 => "Tab", 0xC2 => "Indent", 0xD0 => "Page Fmt", 0xD1 => "Font", 0xD2 => "Define", 0xD5 => "Hdr/Ftr", 0xD6 => "Ftn/Endn",
            0xD8 => "Display", 0xD9 => "Misc", 0xDA => "Window", 0xDB => "Style", 0xDC => "EOL/EOP", 0xE2 => "Table",
            _ => "Code " + id.ToString("X2", System.Globalization.CultureInfo.InvariantCulture),
        }, d.AsSpan(g, len).ToArray()));
}
