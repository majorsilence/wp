// Reader for WordPerfect 4.2 (DOS) documents, from libwpd's WP42 parser and heuristics (src/lib/WP42*.cpp),
// https://sourceforge.net/p/libwpd/code, MPL 2.0 / LGPL 2.1+, used here under the LGPL 2.1 or later option; see NOTICE.
// A WP4.2 file has no signature: it is text with single-byte codes and function groups that begin and end with the same byte.
using Majorsilence.WP.Document;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Reads WordPerfect 4.2 documents.</summary>
public static class Wp42Format
{
    // Size of each function group 0xC0..0xFE as the heuristics use it; -1 means "scan to the next byte equal to the group ID".
    private static readonly int[] GroupSizes =
    [
        6, 4, 3, 5, 5, 6, 4, 6, 8, 42, 3, 6, 4, 3, 4, 3,
        6, -1, -1, 4, 4, 4, 6, -1, 4, 4, 4, 4, -1, 24, 4, -1,
        4, 3, -1, 150, 6, 23, 11, 3, 3, -1, -1, -1, 4, -1, 44, 18,
        6, 106, -1, 100, 4, -1, 5, -1, -1, -1, -1, -1, -1, -1, -1,
    ];

    // The extended characters of the DOS code page, 0xE1 groups and the 0x80-0xFF range.
    private static readonly char[] Extended = BuildExtended();

    /// <summary>
    /// Returns whether the bytes look like a WordPerfect 4.2 document: every function group is well formed and at least one
    /// high byte is not valid UTF-8 (so plain text files, including UTF-8 text, are not mistaken for it). Encrypted files are not read.
    /// </summary>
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
            var utf8 = Utf8Length(d, pos - 1);
            if (utf8 > 1 && !sawGroup) { pos += utf8 - 1; continue; }
            sawGroup = true;
            var size = GroupSizes[b - 0xC0];
            if (size == -1)
            {
                var found = false;
                while (pos < d.Length)
                {
                    var n = d[pos++];
                    if (n == b) { found = true; break; }
                    if (n == 0) return false;
                }

                if (!found) return false;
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

    internal static int Utf8Length(ReadOnlySpan<byte> d, int p)
    {
        var b = d[p];
        var n = b is >= 0xC2 and <= 0xDF ? 2 : b is >= 0xE0 and <= 0xEF ? 3 : b is >= 0xF0 and <= 0xF4 ? 4 : 1;
        if (n == 1 || p + n > d.Length) return 1;
        for (var i = 1; i < n; i++)
            if ((d[p + i] & 0xC0) != 0x80) return 1;
        return n;
    }

    /// <summary>Reads a document. Throws <see cref="InvalidDataException"/> when the bytes are not WordPerfect 4.2.</summary>
    public static WpDocument Read(byte[] data)
    {
        if (!CanRead(data)) throw new InvalidDataException("Not a WordPerfect 4.2 document.");
        var doc = new WpDocument { InitialFontName = "Courier New", InitialFontSize = 12 };
        var items = new List<Element>(data.Length);
        var pos = 0;
        while (pos < data.Length)
        {
            var b = data[pos++];
            if (b < 0x20)
            {
                switch (b)
                {
                    case 0x09: items.Add(Element.Tab); break;
                    case 0x0A: items.Add(Element.HRt); break;
                    case 0x0C: items.Add(Element.HPg); break;
                    case 0x0D: items.Add(Element.Char(' ')); break;
                }
            }
            else if (b <= 0x7E) items.Add(Element.Char(b));
            else if (b <= 0xBF)
            {
                Element? e = b switch
                {
                    0x92 => Element.On(Attr.Strikeout), 0x93 => Element.Off(Attr.Strikeout),
                    0x94 => Element.On(Attr.Underline), 0x95 => Element.Off(Attr.Underline),
                    0x90 => Element.On(Attr.Redline), 0x91 => Element.Off(Attr.Redline),
                    0x9D => Element.On(Attr.Bold), 0x9C => Element.Off(Attr.Bold),
                    0xB2 => Element.On(Attr.Italic), 0xB3 => Element.Off(Attr.Italic),
                    0xB4 => Element.On(Attr.Shadow), 0xB5 => Element.Off(Attr.Shadow),
                    _ => null,
                };
                if (e is { } el) items.Add(el);
            }
            else if (b <= 0xFE)
            {
                var start = pos;
                // A group ends at the next byte equal to its ID, whatever its size.
                while (pos < data.Length && data[pos] != b) pos++;
                var contentEnd = pos;
                pos = Math.Min(pos + 1, data.Length);
                if (b == 0xE1 && contentEnd > start) items.Add(Element.Char(Extended[data[start]]));
                else items.Add(new Element(CodeKind.Unknown, 0, new RawCode(GroupName(b), data.AsSpan(start - 1, Math.Min(pos, data.Length) - start + 1).ToArray())));
            }
        }

        doc.Load(items);
        return doc;
    }

    private static string GroupName(byte id) => id switch
    {
        0xC0 => "Mar Reset", 0xCF => "Suppress", 0xD1 => "Hdr/Ftr", 0xDD or 0xF3 => "Columns", _ => "Code " + id.ToString("X2", System.Globalization.CultureInfo.InvariantCulture),
    };

    private static char[] BuildExtended()
    {
        // libwpd's extendedCharactersWP42 (0..255, the IBM PC character set with graphic glyphs for the control range).
        ReadOnlySpan<ushort> t =
        [
            0x0020, 0x263a, 0x263b, 0x2665, 0x2666, 0x2663, 0x2660, 0x2022, 0x25d8, 0x25cb, 0x25d9, 0x2642, 0x2640, 0x266a, 0x266c, 0x263c,
            0x25b8, 0x25c2, 0x2195, 0x203c, 0x00b6, 0x00a7, 0x25ac, 0x21a8, 0x2191, 0x2193, 0x2192, 0x2190, 0x2319, 0x2194, 0x25b4, 0x25be,
        ];
        var r = new char[256];
        for (var i = 0; i < 32; i++) r[i] = (char)t[i];
        for (var i = 32; i < 127; i++) r[i] = (char)i;
        r[127] = '\u2302';
        ReadOnlySpan<ushort> high =
        [
            0x00c7, 0x00fc, 0x00eb, 0x00e2, 0x00e4, 0x00e0, 0x00e5, 0x00e7, 0x00ea, 0x00eb, 0x00e8, 0x00ef, 0x00ee, 0x00ec, 0x00c4, 0x00c5,
            0x00c9, 0x00e6, 0x00c6, 0x00f4, 0x00f6, 0x00f2, 0x00fb, 0x00f9, 0x00ff, 0x00d6, 0x00dc, 0x00a2, 0x00a3, 0x00a5, 0x20a7, 0x0192,
            0x00e1, 0x00ed, 0x00f3, 0x00f4, 0x00f1, 0x00d1, 0x00aa, 0x00ba, 0x00bf, 0x2310, 0x00ac, 0x00bd, 0x00bc, 0x00a1, 0x00ab, 0x00bb,
            0x2591, 0x2592, 0x2593, 0x2502, 0x2524, 0x2561, 0x2562, 0x2556, 0x2555, 0x2563, 0x2551, 0x2557, 0x255d, 0x255c, 0x255b, 0x2510,
            0x2514, 0x2534, 0x252c, 0x251c, 0x2500, 0x253c, 0x255e, 0x255f, 0x255a, 0x2554, 0x2569, 0x2566, 0x2560, 0x2550, 0x256c, 0x2567,
            0x2568, 0x2564, 0x2565, 0x2559, 0x2558, 0x2552, 0x2553, 0x256b, 0x256a, 0x2518, 0x250c, 0x2588, 0x2584, 0x258c, 0x2590, 0x2580,
            0x03b1, 0x00df, 0x0393, 0x03c0, 0x03a3, 0x03c3, 0x03bc, 0x03c4, 0x03a6, 0x0398, 0x03a9, 0x03b4, 0x221e, 0x03c6, 0x03b5, 0x22c2,
            0x2261, 0x00b1, 0x2265, 0x2264, 0x2320, 0x2321, 0x00f7, 0x2248, 0x00b0, 0x2022, 0x22c5, 0x221a, 0x207f, 0x00b2, 0x25fc, 0x0020,
        ];
        for (var i = 0; i < 128; i++) r[128 + i] = (char)high[i];
        return r;
    }
}
