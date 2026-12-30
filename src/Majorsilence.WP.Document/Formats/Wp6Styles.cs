using System.Buffers.Binary;
using Majorsilence.Wpd.Wp6;

using Majorsilence.Wpd;

namespace Majorsilence.WP.Document.Formats;

// Named styles. WordPerfect keeps each in a prefix packet of its own: a short header, a name and a description as (character,
// set) pairs, and up to four blocks of ordinary codes, of which the first turns the style on and the last turns it off. The
// text carries its own copy of the codes, so a style can be defined without anything naming it.
public static partial class Wp6Format
{
    private const int StylePacketType = 0x30;
    private const byte StylePacketFlags = 0x0B;
    private const byte ParagraphStyle = 3;

    // WordPerfect's names stop at this length. The description holds the whole of a longer one.
    private const int ShortStyleName = 12;

    private const int LongStyleName = 64;

    /// <summary>A style packet of a file: its prefix id, how many refer to it, and what it sets when it is one this editor lists.</summary>
    private sealed record FileStyle(int Id, int Uses, TextState? Look);

    // The named styles of a file's packets. WordPerfect's own system styles have codes for names, and the names starting with
    // an underscore belong to its library; neither is for the user's list.
    private static Dictionary<string, FileStyle> ReadStyles(byte[] data, Dictionary<int, string> fonts, string fontName, double fontSize)
    {
        var styles = new Dictionary<string, FileStyle>(StringComparer.OrdinalIgnoreCase);
        var indexHeader = IndexHeader(data);
        if (indexHeader + 14 > data.Length) return styles;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(indexHeader + 2));
        for (var i = 1; i < count; i++)
        {
            var p = indexHeader + 14 + (i - 1) * 14;
            if (p + 14 > data.Length) break;
            if (data[p + 1] != StylePacketType) continue;
            int uses = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(p + 2));
            var size = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 6));
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 10));
            if (size > int.MaxValue || offset + (long)size > data.Length) continue;
            var packet = data.AsSpan((int)offset, (int)size).ToArray();

            // The ids of the packets this one uses come first, when its flags say it has any.
            var start = 0;
            if ((data[p] & 1) != 0)
            {
                if (packet.Length < 2) continue;
                start = 2 + 2 * BinaryPrimitives.ReadUInt16LittleEndian(packet);
            }

            if (start + 28 > packet.Length || BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(start)) != 4) continue;
            var first = BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(start + 2));
            var on = BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(start + 6));
            var type = packet[start + 22];
            int descriptionAt = BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(start + 26));
            var nameAt = start + 28;
            if (first > packet.Length || descriptionAt < nameAt || descriptionAt > first) continue;
            var name = StyleText(packet.AsSpan(nameAt, descriptionAt - nameAt));
            if (name.Length == 0 || name[0] == '_' || char.IsControl(name[0]) || packet[nameAt + 1] == 0 && packet[nameAt] >= 0x80) continue;
            name = FullStyleName(name, StyleText(packet.AsSpan(descriptionAt, (int)first - descriptionAt)));

            TextState? look = null;
            if (type == ParagraphStyle && on > 0 && first + (long)on <= packet.Length)
                look = StyleLook(packet.AsSpan((int)first, (int)on).ToArray(), fonts, fontName, fontSize);
            styles.TryAdd(name, new FileStyle(i, uses, look));
        }

        return styles;
    }

    private static string FullStyleName(string name, string description)
    {
        // A name cut short, perhaps with a number to tell it from another cut the same way.
        if (name.Length != ShortStyleName || description.Length <= ShortStyleName) return name;
        var kept = name[ShortStyleName - 2] == '~' ? name[..(ShortStyleName - 2)] : name;
        return description.StartsWith(kept, StringComparison.Ordinal) && description.Length <= LongStyleName ? description : name;
    }

    private static string StyleText(ReadOnlySpan<byte> pairs)
    {
        var text = new System.Text.StringBuilder();
        for (var i = 0; i + 1 < pairs.Length; i += 2)
        {
            if (pairs[i] == 0 && pairs[i + 1] == 0) break;
            if (Wp6Charsets.ToUnicode(pairs[i], pairs[i + 1]) is { } cp) text.Append(char.ConvertFromUtf32(cp));
        }

        return text.ToString().Trim();
    }

    // What the codes that turn a style on add up to; null when they set nothing a style of this editor holds.
    private static TextState? StyleLook(byte[] codes, Dictionary<int, string> fonts, string fontName, double fontSize)
    {
        var items = new List<Element>();
        var was = inSubDocument;
        inSubDocument = true;
        try { DecodeBody(codes, 0, items, fonts, new WpDocument()); }
        finally { inSubDocument = was; }

        var look = new TextState(fontName, fontSize);
        var sets = false;
        foreach (var e in items)
        {
            if (e.Kind is not (CodeKind.AttrOn or CodeKind.Font or CodeKind.FontSize or CodeKind.Color or CodeKind.Justification or CodeKind.LineSpacing)) continue;
            look.Apply(e);
            sets = true;
        }

        return sets ? look : null;
    }

    private static bool SameStyle(TextState a, TextState b)
        => string.Equals(a.FontName, b.FontName, StringComparison.OrdinalIgnoreCase) && Math.Abs(a.FontSize - b.FontSize) < 0.02
           && a.Attributes == b.Attributes && a.Color == b.Color && a.Justification == b.Justification && Math.Abs(a.LineSpacing - b.LineSpacing) < 0.006;

    // The styles to write and the file's to take out, comparing the document's list with what reading the file would give.
    private static (List<(string Name, TextState Style, FileStyle? File)> Changed, List<FileStyle> Removed) StyleChanges(WpDocument doc, byte[] pre)
    {
        var file = ReadStyles(pre, ReadFontNames(pre), doc.InitialFontName, doc.InitialFontSize);
        var defaults = StyleSheet.Defaults();
        var changed = new List<(string, TextState, FileStyle?)>();
        foreach (var (name, style) in doc.Styles)
        {
            var kept = file.GetValueOrDefault(name);
            var was = kept?.Look ?? defaults.GetValueOrDefault(name);
            if (was is null || !SameStyle(was, style)) changed.Add((name, style, kept));
        }

        // One that something in the text refers to stays.
        var removed = file.Where(s => s.Value.Look is not null && s.Value.Uses <= 1 && !doc.Styles.ContainsKey(s.Key)).Select(s => s.Value).ToList();
        return (changed, removed);
    }

    /// <summary>Gets whether <see cref="Write"/> would lose changes to the named styles: the file's index cannot take new packets.</summary>
    public static bool WouldLoseStyles(WpDocument doc)
    {
        if (!NoRoomForPackets(doc)) return false;
        var (changed, removed) = StyleChanges(doc, doc.Preserved!);
        return changed.Count > 0 || removed.Count > 0;
    }

    private static void WriteStyles(WpDocument doc, byte[] pre, PacketPlan plan)
    {
        if (!plan.CanAdd) return;
        var (changed, removed) = StyleChanges(doc, pre);
        foreach (var style in removed) plan.Remove(style.Id);

        // Cut names must still differ from each other.
        var taken = new HashSet<string>(doc.Styles.Keys.Where(n => n.Length <= ShortStyleName), StringComparer.OrdinalIgnoreCase);
        var shortNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in doc.Styles.Keys)
        {
            var cut = name.Length <= ShortStyleName ? name : name[..ShortStyleName];
            for (var i = 2; name.Length > ShortStyleName && !taken.Add(cut) && i <= 9; i++)
                cut = name[..(ShortStyleName - 2)] + "~" + (char)('0' + i);
            shortNames[name] = cut;
        }

        foreach (var (name, style, file) in changed)
        {
            var packet = StylePacket(doc, shortNames[name], name, style, plan);
            if (file is null) plan.AddStyle(packet);
            else plan.Replace(file.Id, packet);
        }
    }

    private static byte[] StylePacket(WpDocument doc, string shortName, string fullName, TextState style, PacketPlan plan)
    {
        byte[] Codes(IEnumerable<Element> elements)
        {
            using var codes = new MemoryStream();
            var font = new CurrentFont(doc.InitialFontName, doc.InitialFontSize * 100, -1);
            foreach (var e in elements) WriteElement(codes, e, plan, font);
            return codes.ToArray();
        }

        var attributes = Enumerable.Range(0, Attr.Count).Where(style.Has).ToList();
        var on = new List<Element>
        {
            new(CodeKind.Justification, (int)style.Justification),
            new(CodeKind.LineSpacing, (int)Math.Round(style.LineSpacing * 100)),
            new(CodeKind.Font, (int)Math.Round(style.FontSize * 100), style.FontName),
        };
        if (style.Color != 0) on.Add(new Element(CodeKind.Color, style.Color));
        on.AddRange(attributes.Select(Element.On));

        var off = attributes.AsEnumerable().Reverse().Select(Element.Off).ToList();
        if (style.Color != 0) off.Add(new Element(CodeKind.Color, 0));
        off.Add(new Element(CodeKind.Font, (int)Math.Round(doc.InitialFontSize * 100), doc.InitialFontName));
        off.Add(new Element(CodeKind.LineSpacing, 100));
        off.Add(new Element(CodeKind.Justification, (int)Justification.Left));

        var name = StylePairs(shortName);
        var description = StylePairs(fullName);
        var begin = Codes(on);
        var end = Codes(off);
        var first = 32 + name.Length + description.Length;
        var data = new byte[first + begin.Length + end.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(data, 1);                                        // one packet id: none
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(4), 4);                              // four blocks
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(6), (uint)first);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(10), (uint)begin.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(22), (uint)end.Length);
        data[26] = ParagraphStyle;
        // What Enter does, as far as the samples show: after a heading the style ends, otherwise it carries on.
        data[27] = (byte)(fullName.StartsWith("Heading", StringComparison.OrdinalIgnoreCase) || fullName.Equals("Title", StringComparison.OrdinalIgnoreCase) ? 0x04 : 0x0C);
        data[28] = data[29] = 0xFF;                                                               // no hash
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(30), (ushort)(32 + name.Length));    // where the description is
        name.CopyTo(data, 32);
        description.CopyTo(data, 32 + name.Length);
        begin.CopyTo(data, first);
        end.CopyTo(data, first + begin.Length);
        return data;
    }

    // Text as (character, set) pairs with a pair of zeros after it.
    private static byte[] StylePairs(string text)
    {
        var pairs = new List<byte>();
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is >= 0x20 and <= 0x7E) pairs.AddRange([(byte)rune.Value, 0]);
            else if (Wp6Charsets.FromUnicode(rune.Value) is { } extended) pairs.AddRange([extended.Character, extended.Set]);
        }

        pairs.AddRange([0, 0]);
        return [.. pairs];
    }
}
