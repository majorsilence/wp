// Reader for WordPerfect 1 (Macintosh) documents, from libwpd's WP1 parser and heuristics (src/lib/WP1*.cpp),
// https://sourceforge.net/p/libwpd/code, MPL 2.0 / LGPL 2.1+, used here under the LGPL 2.1 or later option; see NOTICE.
// There is no signature: the body is text with single-byte codes and function groups 0xC0..0xFE, fixed length or (size -1)
// framed as ID, u32 big-endian size, contents, the size again, ID.
using System.Buffers.Binary;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Reads WordPerfect 1 (Macintosh) documents.</summary>
public static class Wp1Format
{
    /// <summary>Returns whether the bytes look like a WordPerfect 1 document (see <see cref="Wp42Format.CanRead"/> for the idea).</summary>
    public static bool CanRead(ReadOnlySpan<byte> d)
    {
        if (d.Length < 4) return false;
        if (d[0] == 0xFE && d[1] == 0xFF && d[2] == 0x61 && d[3] == 0x61) return false;
        var sawGroup = false;
        var pos = 0;
        while (pos < d.Length)
        {
            var b = d[pos++];
            if (b < 0xC0) continue;
            if (b == 0xFF) return false;
            if (!sawGroup && Wp42Format.Utf8Length(d, pos - 1) is var n && n > 1) { pos += n - 1; continue; }
            sawGroup = true;
            var size = MacTables.Wp1GroupSizes[b - 0xC0];
            if (size == -1)
            {
                if (pos + 4 > d.Length) return false;
                var len = BinaryPrimitives.ReadUInt32BigEndian(d[pos..]);
                if (len == 0 || len > int.MaxValue / 2 || (long)pos + 4 + len + 5 > d.Length) return false;
                var end = pos + 4 + (int)len;
                if (BinaryPrimitives.ReadUInt32BigEndian(d[end..]) != len || d[end + 4] != b) return false;
                pos = end + 5;
            }
            else
            {
                pos += size - 2;
                if (pos >= d.Length || d[pos] != b) return false;
                pos++;
            }
        }

        return sawGroup;
    }

    /// <summary>Reads a document. Throws <see cref="InvalidDataException"/> when the bytes are not WordPerfect 1.</summary>
    public static WpDocument Read(byte[] d)
    {
        if (!CanRead(d)) throw new InvalidDataException("Not a WordPerfect 1 document.");
        var doc = new WpDocument { InitialFontName = "Geneva", InitialFontSize = 12 };
        var items = new List<Element>(d.Length);
        var pos = 0;
        while (pos < d.Length)
        {
            var b = d[pos++];
            if (b < 0x20)
            {
                switch (b)
                {
                    case 0x09: items.Add(Element.Tab); break;
                    case 0x0A: items.Add(Element.HRt); break;
                    case 0x0C: items.Add(Element.HPg); break;
                    case 0x0D: items.Add(Element.Char(' ')); break;
                }

                continue;
            }

            if (b <= 0x7E) { items.Add(Element.Char(b)); continue; }
            if (b <= 0xBF)
            {
                Element? e = b switch
                {
                    0x90 => Element.On(Attr.Redline), 0x91 => Element.Off(Attr.Redline),
                    0x92 => Element.On(Attr.Strikeout), 0x93 => Element.Off(Attr.Strikeout),
                    0x94 => Element.On(Attr.Underline), 0x95 => Element.Off(Attr.Underline),
                    0x9D => Element.On(Attr.Bold), 0x9C => Element.Off(Attr.Bold),
                    0xB2 => Element.On(Attr.Italic), 0xB3 => Element.Off(Attr.Italic),
                    0xB4 => Element.On(Attr.Shadow), 0xB5 => Element.Off(Attr.Shadow),
                    0xB6 => Element.On(Attr.Outline), 0xB7 => Element.Off(Attr.Outline),
                    0xBC => Element.On(Attr.Superscript), 0xB9 => Element.Off(Attr.Superscript),
                    0xBD => Element.On(Attr.Subscript), 0xB8 => Element.Off(Attr.Subscript),
                    _ => null,
                };
                if (e is { } el) items.Add(el);
                continue;
            }

            if (b == 0xFF) continue;
            var g = pos - 1;
            var size = MacTables.Wp1GroupSizes[b - 0xC0];
            if (size == -1)
            {
                if (g + 5 > d.Length) break;
                var len = BinaryPrimitives.ReadUInt32BigEndian(d.AsSpan(g + 1));
                if (len > int.MaxValue / 2 || (long)g + 10 + len > d.Length) continue;
                var end = g + 5 + (int)len;
                if (BinaryPrimitives.ReadUInt32BigEndian(d.AsSpan(end)) != len || d[end + 4] != b) continue;
                items.Add(Raw(b, d, g, end + 5 - g));
                pos = end + 5;
                continue;
            }

            if (g + size > d.Length || d[g + size - 1] != b) break;   // libwpd stops (FileException) on a broken fixed group
            items.Add(Fixed(d, g, b, size) ?? Raw(b, d, g, size));
            pos = g + size;
        }

        doc.Load(items);
        return doc;
    }

    private static Element? Fixed(byte[] d, int g, byte id, int size)
    {
        var c = g + 1;
        switch (id)
        {
            case 0xE1:
                var ch = d[c];
                return Element.Char(ch <= 0x20 ? ' ' : MacTables.MacRoman[ch - 0x20]);
            case 0xFB when size >= 4:
                return new Element(CodeKind.Justification, d[c + 1] switch { 1 => (int)Justification.Center, 2 => (int)Justification.Right, 3 => (int)Justification.Full, _ => (int)Justification.Left });
            case 0xF4 when size >= 4:
                return d[c + 1] > 0 ? new Element(CodeKind.FontSize, d[c + 1] * 100) : Raw(id, d, g, size);
            case 0xCB when size >= 6:
            {
                var old = BinaryPrimitives.ReadUInt16BigEndian(d.AsSpan(c));
                var now = BinaryPrimitives.ReadUInt16BigEndian(d.AsSpan(c + 2));
                if (old == now) return Raw(id, d, g, size);
                return new Element(CodeKind.Font, 0, MacTables.Wp1Fonts.GetValueOrDefault(now, "Geneva"));
            }

            case 0xCC when size >= 6:
                return new Element(CodeKind.Indent);
            case 0xE0 when size >= 4:
                return new Element(CodeKind.IndentBoth);
            default:
                return null;
        }
    }

    private static Element Raw(byte id, byte[] d, int g, int len)
        => new(CodeKind.Unknown, 0, new RawCode(id switch
        {
            0xC0 => "Mar Reset", 0xC1 => "Spacing", 0xC9 => "Tab Set", 0xCE => "Top Mar", 0xD0 => "Bot Mar", 0xD1 => "Hdr/Ftr", 0xE2 => "Ftn/Endn", 0xF5 => "Picture",
            _ => "Code " + id.ToString("X2", System.Globalization.CultureInfo.InvariantCulture),
        }, d.AsSpan(g, len).ToArray()));
}
