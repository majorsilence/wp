using System.Buffers.Binary;
using Majorsilence.Wpd.Wp6;

using Majorsilence.Wpd;

namespace Majorsilence.WP.Document.Formats;

/// <summary>
/// Reads and writes WordPerfect 6.x documents as a stream of <see cref="Element"/>s. Anything not interpreted is kept as
/// a <see cref="RawCode"/> with its original bytes, so reading a file and writing it back gives the same bytes. The group
/// layouts follow libwpd (src/lib/WP6*.cpp), the format reference for this port.
/// </summary>
public static partial class Wp6Format
{
    private static readonly byte[] FixedGroupSize = [4, 5, 3, 3, 3, 3, 4, 4, 4, 5, 5, 6, 6, 8, 8, 0];

    private static readonly ushort[] ControlMap =
    [
        229, 197, 230, 198, 228, 196, 225, 224, 226, 227, 195, 231, 199, 235, 233, 201,
        232, 234, 237, 241, 209, 248, 216, 245, 213, 246, 214, 252, 220, 250, 249, 223,
    ];

    private static readonly RawCode[] ControlCodes = Enumerable.Range(0, 32).Select(i => new RawCode(null, [(byte)(i + 1)])).ToArray();

    private const int ExtendedGroup = 0xF0;
    private const int PageGroupId = 0xD1;
    private const int ColumnGroupId = 0xD2;
    private const int ParagraphGroupId = 0xD3;
    private const int CharacterGroupId = 0xD4;
    private const int EolGroupId = 0xD0;
    private const int TabGroupId = 0xE0;
    // Tab sub-codes: the type in the upper five bits, as WordPerfect writes them.
    private const byte LeftTab = 0x11, LeftIndent = 0x30, BothIndent = 0x38;
    private const byte BackTabCode = 0x00, CenterCode = 0x40, FlushRightCode = 0x80;
    private const int HeaderFooterGroupId = 0xD6;
    private const int FootnoteGroupId = 0xD7;
    private const int DisplayNumberGroupId = 0xDA;
    private const int BoxGroupId = 0xDF;

    // The outline the app's own numbers belong to: its packet says how each level is numbered. Only numbers of this outline
    // are read back as live ones; those of outlines made in WordPerfect stay the text the file shows, numbered as it has them.
    private const ushort OwnOutline = 0x574D;
    private const int GeneralTextPacketType = 0x08;
    private const int InitialFontPacketType = 0x25;

    // The text packets of the document being read, by packet ID: (offset, size). Header and footer groups name the packet that
    // holds their text. Set only while Read runs.
    [ThreadStatic]
    private static Dictionary<int, (int Offset, int Size)>? textPackets;
    [ThreadStatic]
    private static bool pastFirstPage;

    [ThreadStatic]
    private static Wp6Pictures? pictures;

    [ThreadStatic]
    private static bool inSubDocument;

    [ThreadStatic]
    private static bool inSubBox;

    [ThreadStatic]
    private static byte[]? currentData;

    private static readonly string[] GroupNames =
    [
        "EOL", "Page", "Column", "Para", "Char", "XRef", "Hdr/Ftr", "Ftnote", "Set Num", "Num Method", "Disp Num", "Inc Num",
        "Dec Num", "Style", "Merge", "Box", "Tab", "Platform", "Format",
    ];

    /// <summary>Gets whether the bytes look like a WordPerfect 6.x document that this reader handles (not encrypted).</summary>
    public static bool CanRead(ReadOnlySpan<byte> data)
        => data.Length >= 30 && data[0] == 0xFF && data[1] == 'W' && data[2] == 'P' && data[3] == 'C' && data[9] == 0x0A
           && data[10] == 2 && data[12] == 0 && data[13] == 0;

    /// <summary>Reads a document. Throws <see cref="InvalidDataException"/> when the bytes are not a readable WordPerfect 6 file.</summary>
    public static WpDocument Read(byte[] data)
    {
        if (!CanRead(data)) throw new InvalidDataException("Not a WordPerfect 6 document, or it is encrypted.");
        var docOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4));
        if (docOffset < 16 || docOffset > data.Length) throw new InvalidDataException("The document offset is outside the file.");

        var doc = new WpDocument { Preserved = data.AsSpan(0, (int)docOffset).ToArray() };
        var fonts = ReadFontNames(data);
        ReadInitialFont(data, fonts, doc);
        foreach (var (name, style) in ReadStyles(data.AsSpan(0, (int)docOffset).ToArray(), fonts, doc.InitialFontName, doc.InitialFontSize))
            if (style.Look is { } look) doc.Styles[name] = look;
        var items = new List<Element>(data.Length - (int)docOffset);
        textPackets = ReadTextPackets(data);
        currentData = data;
        pictures = Wp6Pictures.Open(data);
        try { DecodeBody(data, (int)docOffset, items, fonts, doc); FoldTables(items); FoldNotes(items); FoldNumbers(items); }
        finally { textPackets = null; currentData = null; pictures = null; inSubDocument = false; pastFirstPage = false; }
        doc.Load(items);
        return doc;
    }

    // ---- prefix packets --------------------------------------------------------------------------------------------

    // Where the index of prefix packets starts. Some files say 0, which means the usual place, straight after the header.
    private static int IndexHeader(byte[] data) => Math.Max(16, (int)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(14)));

    // The font the text starts in, before any font code: a packet with a count, the id of the font's descriptor and the size in
    // fiftieths of a point.
    private static void ReadInitialFont(byte[] data, Dictionary<int, string> fonts, WpDocument doc)
    {
        var indexHeader = IndexHeader(data);
        if (indexHeader + 14 > data.Length) return;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(indexHeader + 2));
        for (var i = 1; i < count; i++)
        {
            var p = indexHeader + 14 + (i - 1) * 14;
            if (p + 14 > data.Length) return;
            if (data[p + 1] != InitialFontPacketType) continue;
            var size = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 6));
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 10));
            if (size < 6 || offset + (long)size > data.Length) return;
            if (fonts.TryGetValue(BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)offset + 2)), out var name)) doc.InitialFontName = name;
            var points = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)offset + 4)) / 50.0;
            if (points is >= 1 and <= 999) doc.InitialFontSize = points;
            return;
        }
    }

    private static Dictionary<int, string> ReadFontNames(byte[] data)
    {
        var fonts = new Dictionary<int, string>();
        var indexHeader = IndexHeader(data);
        if (indexHeader + 14 > data.Length) return fonts;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(indexHeader + 2));
        for (var i = 1; i < count; i++)
        {
            var p = indexHeader + 14 + (i - 1) * 14;
            if (p + 14 > data.Length) break;
            var type = data[p + 1];
            var size = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 6));
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 10));
            if (type != 0x55 || size < 26 || offset + size > data.Length) continue;
            // Font descriptor: 5 shorts, 12 bytes, then the name length and the name as (set, char) pairs.
            var nameLength = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)offset + 22));
            var sb = new System.Text.StringBuilder();
            for (var k = 0; k < nameLength / 2 && offset + 24 + (k + 1) * 2 <= offset + size; k++)
            {
                var ch = data[offset + 24 + k * 2];
                var set = data[offset + 25 + k * 2];
                if (ch == 0 && set == 0) break;
                if (Wp6Charsets.ToUnicode(ch, set) is { } cp) sb.Append(char.ConvertFromUtf32(cp));
            }

            if (FamilyName(sb.ToString()) is { Length: > 0 } name) fonts[i] = name;
        }

        return fonts;
    }

    // WordPerfect's names for fonts end in the kind of face ("Times New Roman Regular") or in "-WP", which no family is called.
    private static string FamilyName(string name)
    {
        name = name.Trim();
        foreach (var end in new[] { " Regular", " Normal", " Standard", " Standaard", "-WP" })
            if (name.Length > end.Length && name.EndsWith(end, StringComparison.OrdinalIgnoreCase)) return name[..^end.Length].TrimEnd();
        return name;
    }

    private static Dictionary<int, (int Offset, int Size)> ReadTextPackets(byte[] data)
    {
        var result = new Dictionary<int, (int, int)>();
        var indexHeader = IndexHeader(data);
        if (indexHeader + 14 > data.Length) return result;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(indexHeader + 2));
        for (var i = 1; i < count; i++)
        {
            var p = indexHeader + 14 + (i - 1) * 14;
            if (p + 14 > data.Length) break;
            var size = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 6));
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 10));
            if (data[p + 1] == GeneralTextPacketType && offset + size <= data.Length) result[i] = ((int)offset, (int)size);
        }

        return result;
    }

    // A general text packet is a count of blocks, 4 bytes, the block sizes, then the blocks: the bytes of a small document.
    private static byte[]? ReadTextPacket(byte[] data, (int Offset, int Size) packet)
    {
        if (packet.Size < 6) return null;
        var n = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(packet.Offset));
        var p = packet.Offset + 6;
        var sizes = new List<int>();
        for (var i = 0; i < n; i++, p += 4)
        {
            if (p + 4 > packet.Offset + packet.Size) return null;
            sizes.Add((int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p)));
        }

        var all = new List<byte>();
        foreach (var size in sizes)
        {
            if (size < 0 || p + size > packet.Offset + packet.Size) return null;
            all.AddRange(data.AsSpan(p, size).ToArray());
            p += size;
        }

        return all.ToArray();
    }

    // The text of a note: its text packet's characters, with a hard return as a line break and the note's own number left out.
    private static string ReadNoteText(byte[] data, (int Offset, int Size) packet, Dictionary<int, string> fonts)
        => ReadNote(data, packet, fonts).Text;

    private static (string Text, IReadOnlyList<Element>? Content) ReadNote(byte[] data, (int Offset, int Size) packet, Dictionary<int, string> fonts)
    {
        var bytes = ReadTextPacket(data, packet);
        if (bytes is null) return ("", null);
        var items = new List<Element>();
        var was = inSubDocument;
        inSubDocument = true;
        var docOffset = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4)), (uint)data.Length);
        try { DecodeBody(bytes, 0, items, fonts, new WpDocument { Preserved = data.AsSpan(0, docOffset).ToArray() }); }
        finally { inSubDocument = was; }
        var shown = new List<Element>(items.Count);
        var text = new System.Text.StringBuilder();
        var inNumber = false;
        var afterNumber = false;
        var cachedPage = false;
        foreach (var e in items)
        {
            // In a box of a header the page number is live, as in the header's own text: see ReadHeaderFooter.
            if (inSubBox)
            {
                if (LabelOf(e) == "Disp Num" && cachedPage) { cachedPage = false; continue; }
                if (cachedPage) continue;
                if (e.Kind == CodeKind.Char && e.Value == HeaderFooter.PageNumber)
                {
                    cachedPage = true;
                    text.Append(HeaderFooter.PageNumber);
                    continue;
                }
            }

            // The note's own number sits between two display-number codes.
            if (LabelOf(e) == "Disp Num") { inNumber = !inNumber; afterNumber = !inNumber; continue; }
            if (inNumber) continue;
            if (afterNumber) { afterNumber = false; if (e.Kind == CodeKind.Char && e.Value is '.' or ')') continue; }
            shown.Add(e);
            if (e.Kind == CodeKind.Char && e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) && e.Value != HeaderFooter.PageNumber) text.Append(char.ConvertFromUtf32(e.Value));
            else if (e.Kind == CodeKind.HardReturn) text.Append('\n');
            // A wrap stands where a space was.
            else if (e.Kind == CodeKind.SoftReturn && text.Length > 0 && text[^1] is not (' ' or '\n' or '-')) text.Append(' ');
            else if (e.Data is TextBoxData box) text.Append(box.Text).Append('\n');
            // Of a table only the words are kept, a line for each row.
            else if (LabelOf(e) is "Row" or "Tbl Off" && text.Length > 0 && text[^1] != '\n') text.Append('\n');
            else if (LabelOf(e) == "Cell") text.Append(' ');
            else if (e.Kind is CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.Center or CodeKind.FlushRight) text.Append(' ');
        }

        FoldTables(shown);
        return (text.ToString().Trim('\n', ' '), NoteContent.From(shown));
    }

    private static HeaderFooter? ReadHeaderFooter(byte[] data, (int Offset, int Size) packet, int sub, Dictionary<int, string> fonts, WpDocument doc, bool keep)
    {
        var bytes = ReadTextPacket(data, packet);
        if (bytes is null) return null;
        var items = new List<Element>();
        var was = inSubDocument;
        inSubDocument = true;
        try { DecodeBody(bytes, 0, items, fonts, new WpDocument { Preserved = doc.Preserved }); }
        finally { inSubDocument = was; }
        var text = new System.Text.StringBuilder();
        var alignment = Justification.Left;
        var cachedNumber = false;
        PictureData? picture = null;
        foreach (var e in items)
        {
            // The digits WordPerfect last showed for a page number sit between its two codes.
            if (LabelOf(e) == "Disp Num") cachedNumber = false;
            if (cachedNumber) continue;
            cachedNumber = e.Kind == CodeKind.Char && e.Value == HeaderFooter.PageNumber;
            switch (e.Kind)
            {
                case CodeKind.Char when e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF): text.Append(char.ConvertFromUtf32(e.Value)); break;
                case CodeKind.HardReturn: text.Append('\n'); break;
                case CodeKind.TextBox when e.Data is TextBoxData box: text.Append(box.Text).Append('\n'); break;
                case CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.Center or CodeKind.FlushRight: text.Append(' '); break;
                case CodeKind.Justification: alignment = (Justification)e.Value; break;
                case CodeKind.Picture when e.Data is PictureData found: picture ??= found with { Wp6 = null }; break;
            }
        }

        var trimmed = text.ToString().Trim('\n', ' ');
        if (trimmed.Length == 0 && picture is null) return null;
        var hf = new HeaderFooter(trimmed, alignment is Justification.Left or Justification.Center or Justification.Right ? alignment : Justification.Left) { Picture = picture };
        if (!keep) return hf;
        switch (sub)
        {
            case 0: doc.Page.Header = hf; break;
            case 1: doc.Page.HeaderB = hf; break;
            case 2: doc.Page.Footer = hf; break;
            default: doc.Page.FooterB = hf; break;
        }

        return hf;
    }

    // ---- reading the body ------------------------------------------------------------------------------------------

    private static void DecodeBody(byte[] d, int start, List<Element> items, Dictionary<int, string> fonts, WpDocument doc)
    {
        var pos = start;
        var seenText = false;
        while (pos < d.Length)
        {
            var b = d[pos];
            if (b == 0)
            {
                items.Add(Raw("Pad", d, pos, 1));
                pos++;
            }
            else if (b <= 0x20)
            {
                items.Add(new Element(CodeKind.Char, ControlMap[b - 1], ControlCodes[b - 1]));
                pos++;
                seenText = true;
            }
            else if (b <= 0x7F)
            {
                items.Add(Element.Char(b));
                pos++;
                seenText = true;
            }
            else if (b <= 0xCF)
            {
                items.Add(SingleByte(b, d, pos));
                if (items[^1].IsChar) seenText = true;
                pos++;
            }
            else if (b <= 0xEF)
            {
                var len = VariableGroupLength(d, pos);
                if (len == 0) { items.Add(Raw("?", d, pos, 1)); pos++; continue; }
                if (!inSubDocument && FindNoteNumberEnd(d, pos, len) is var numberEnd and > 0)
                {
                    // The digits of a note number as WordPerfect last showed them. The number comes from the note itself, and
                    // libwpd skips these, also where there is no note: one hidden code holding the bytes as they were.
                    items.Add(Raw("Note number", d, pos, numberEnd - pos));
                    pos = numberEnd;
                    continue;
                }

                items.Add(Variable(d, pos, len, fonts, doc, ref seenText));
                pos += len;
            }
            else if (b <= 0xFE)
            {
                var len = FixedGroup(d, pos);
                if (len == 0) { items.Add(Raw("?", d, pos, 1)); pos++; continue; }
                if (d[pos] == 0xF1 && d[pos + 1] == 0)
                {
                    // Text WordPerfect keeps for undo ("invalid text") runs up to the matching end group. libwpd skips it, and so
                    // do we: it is one hidden code holding the bytes as they were.
                    var endAt = FindUndoEnd(d, pos + len);
                    if (endAt > 0)
                    {
                        items.Add(Raw("Undo text", d, pos, endAt - pos));
                        pos = endAt;
                        continue;
                    }
                }

                var e = Fixed(d, pos, len);
                if (e.IsChar) seenText = true;
                items.Add(e);
                // A character that is a letter and marks: the code is kept with the first, the others have no bytes of their own.
                if (d[pos] == ExtendedGroup && Wp6Charsets.ToSequence(d[pos + 1], d[pos + 2]) is { Length: > 1 } more)
                {
                    items[^1] = new Element(CodeKind.Char, more[0], new RawCode(null, d.AsSpan(pos, len).ToArray()));
                    foreach (var mark in more.AsSpan(1)) items.Add(new Element(CodeKind.Char, mark, new RawCode(null, [])));
                    seenText = true;
                }
                pos += len;
            }
            else
            {
                items.Add(Raw("?", d, pos, 1));
                pos++;
            }
        }
    }

    // ---- tables ----------------------------------------------------------------------------------------------------

    // Where the footnote or endnote number that starts with this group ends, after its closing group; 0 when the group starts
    // no such number, or something other than its characters comes before the close.
    private static int FindNoteNumberEnd(byte[] d, int pos, int len)
    {
        var sub = d[pos + 1];
        if (d[pos] != DisplayNumberGroupId || sub is not (0x0E or 0x10)) return 0;
        for (var p = pos + len; p < d.Length; p++)
        {
            if (d[p] is > 0 and <= 0x80) continue;
            if (d[p] != DisplayNumberGroupId || p + 1 >= d.Length || d[p + 1] != sub + 1) return 0;
            return VariableGroupLength(d, p) is var close and > 0 ? p + close : 0;
        }

        return 0;
    }

    private static string? LabelOf(Element e) => (e.Data as RawCode)?.Label;

    // The sizes of the embedded sub-functions of a table cell or row group (a 0 means the size is in the data).
    private static readonly Dictionary<int, int> EmbeddedSizes = new()
    {
        [0x80] = 5, [0x82] = 4, [0x83] = 4, [0x84] = 9, [0x85] = 4, [0x86] = 10, [0x87] = 6, [0x88] = 6, [0x89] = 11, [0x8B] = 3, [0x8C] = 3,
    };

    // What a row or cell group says about its cell: the columns it covers, its fill (0xRRGGBB or -1), the lines it leaves
    // out, whether its row is a header row, and the attributes it sets for all its text (null when the column's hold), with where
    // in the group they are (0 when it does not say).
    // Rows is 1 for a plain cell, more for one joined down the table and 0 for the code of a column such a cell covers.
    private readonly record struct CellInfo(int Span, int Rows, int Fill, int BordersOff, bool Header, int? Justification, uint? Attributes, int AttributesAt);

    private const uint CellAttributes = (1u << Attr.Count) - 1;

    private const int LeftOff = 1, RightOff = 2, TopOff = 4, BottomOff = 8;

    // Reads a row or cell group. Null when it cannot be read; such tables are left as hidden codes.
    private static CellInfo? ReadCell(byte[] g)
    {
        try
        {
            var p = 4;
            var flags = g[p++];
            if ((flags & 0x80) != 0) p += 1 + 2 * g[p];
            var nd = g[p] | (g[p + 1] << 8);
            p += 2;
            var end = p + nd;
            var deletable = g[p] | (g[p + 1] << 8);
            p += 2 + deletable;
            int span = 1, rows = 1, fill = -1, off = 0;
            var header = false;
            int? justification = null;   // the cell's own, instead of its column's
            uint? attributes = null;     // the same
            var attributesAt = 0;
            while (p < end)
            {
                int code = g[p];
                if (code is 0x8E or 0x8F or 0x81) { p += g[p + 1] | (g[p + 2] << 8); continue; }
                if (!EmbeddedSizes.TryGetValue(code, out var size)) return null;
                switch (code)
                {
                    case 0x80:
                        header = (g[p + 1] & 0x04) != 0;
                        break;
                    case 0x84:
                        attributesAt = p;
                        if ((g[p + 1] & 0x01) != 0) attributes = (uint)(g[p + 4] | (g[p + 5] << 8) | ((g[p + 6] & 0x03) << 16)) & CellAttributes;
                        if ((g[p + 1] & 0x02) != 0) justification = Math.Min(g[p + 2] & 0x07, 4);
                        break;
                    case 0x85:
                        // Columns and rows. A cell covered from above has 128 added to its columns.
                        span = Math.Max(1, g[p + 1] & 0x7F);
                        rows = g[p + 1] >= 128 ? 0 : Math.Max(1, (int)g[p + 2]);
                        break;
                    case 0x86:
                    {
                        // The foreground colour at its shade over white, as libwpd works it out.
                        var shade = Math.Min(g[p + 4] / 100.0, 1);
                        int Mix(byte c) => (int)(c * shade + 255 * (1 - shade));
                        var rgb = (Mix(g[p + 1]) << 16) | (Mix(g[p + 2]) << 8) | Mix(g[p + 3]);
                        fill = rgb == 0xFFFFFF ? -1 : rgb;
                        break;
                    }
                    case 0x8B:
                        off = g[p + 1] & 0x0F;
                        break;
                }

                p += size;
            }

            return p == end ? new CellInfo(span, rows, fill, off, header, justification, attributes, attributesAt) : null;
        }
        catch (IndexOutOfRangeException) { return null; }
    }

    // The lines a cell leaves out when only the outline of the table is drawn.
    private static int OutsideOnly(int column, int span, int columns, int row, int rows)
        => (column > 0 ? LeftOff : 0) | (column + span < columns ? RightOff : 0) | (row > 0 ? TopOff : 0) | (row + 1 < rows ? BottomOff : 0);

    // Replaces a plain table (a definition, its columns, a cell code for each cell, the end) with table start and cell codes that
    // keep the file's bytes, so that the table shows in the editor and is written back unchanged.
    // One of the app's own outline numbers: the tabs for its level, the codes around the number and the tab after them become
    // the one [Para Num] code, which layout numbers.
    private static void FoldNumbers(List<Element> items)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (LabelOf(items[i]) is not { } label || !label.StartsWith("Para Num ", StringComparison.Ordinal)) continue;
            var level = label[^1] - '0';
            var end = i + 1;
            while (end < items.Count && end < i + 24 && !(items[end].Data is RawCode { Bytes: [0xD4, 0x33, ..] })) end++;
            if (end >= items.Count || end >= i + 24) continue;
            if (end + 1 < items.Count && items[end + 1].Kind == CodeKind.Tab) end++;
            var first = i;
            while (first > 0 && i - first < level - 1 && items[first - 1].Kind == CodeKind.Tab) first--;
            items.RemoveRange(first, end - first + 1);
            items.Insert(first, new Element(CodeKind.ParaNumber, level));
            i = first;
        }
    }

    private static void FoldTables(List<Element> items)
    {
        var result = new List<Element>(items.Count);
        var i = 0;
        var justification = 0;
        var on = 0u;
        while (i < items.Count)
        {
            if (items[i].Kind == CodeKind.Justification) justification = items[i].Value;
            if (LabelOf(items[i]) != "Tbl Def" || !TryFold(items, i, justification, on, out var folded, out var next)) { on = Turned(on, items[i]); result.Add(items[i]); i++; continue; }
            foreach (var e in folded)
                if (!IsImplied(e)) on = Turned(on, e);
            result.AddRange(folded);
            i = next;
        }

        items.Clear();
        items.AddRange(result);
    }

    // A note's reference is its "on" code, the codes and number that follow, and its "off" code. One note element stands for them
    // all (layout works out the number), holding the bytes of the lot so that it is written back as it was.
    private static void FoldNotes(List<Element> items)
    {
        var result = new List<Element>(items.Count);
        var i = 0;
        while (i < items.Count)
        {
            var e = items[i];
            if (e.Kind != CodeKind.Footnote || e.Data is not NoteData { Raw: { } raw } note) { result.Add(e); i++; continue; }
            var off = -1;
            for (var k = i + 1; k < items.Count && k <= i + 40; k++)
            {
                if (items[k].Kind == CodeKind.Footnote) break;
                if (LabelOf(items[k]) == "Ftnote" && ((RawCode)items[k].Data!).Bytes is { Length: > 1 } b && b[1] is 1 or 3) { off = k; break; }
            }

            if (off < 0) { result.Add(e); i++; continue; }
            using var ms = new MemoryStream();
            ms.Write(raw);
            var plan = new PacketPlan(FreshHeader());
            var font = new CurrentFont("", 1200, -1) { Page = new PageSetup() };
            for (var k = i + 1; k <= off; k++) WriteElement(ms, items[k], plan, font);
            result.Add(new Element(CodeKind.Footnote, e.Value, note with { Raw = ms.ToArray() }));
            i = off + 1;
        }

        items.Clear();
        items.AddRange(result);
    }

    // The width in inches, the justification and the attributes in a table column group (0 when they cannot be read).
    private static (double Width, int Justification, uint Attributes) ColumnOf(byte[] g)
    {
        if (g.Length < 8) return (0, 0, 0);
        var p = 5;
        if ((g[4] & 0x80) != 0) { if (g.Length <= p) return (0, 0, 0); p += 1 + 2 * g[p]; }
        p += 2;   // the size of the part that cannot be deleted
        return p + 3 <= g.Length
            ? (BinaryPrimitives.ReadUInt16LittleEndian(g.AsSpan(p + 1)) / 1200.0, p + 11 < g.Length ? Math.Min(g[p + 11] & 0x07, 4) : 0,
                p + 11 < g.Length ? BinaryPrimitives.ReadUInt32LittleEndian(g.AsSpan(p + 7)) & CellAttributes : 0)
            : (0, 0, 0);
    }

    // The bytes of a code that the file does not have as such. A cell starts with its own justification or its column's, and
    // after a table the one from before it is back; a cell's code can also turn attributes on for all its text. For the editor
    // both go on until a code changes them, so codes say it.
    private static readonly byte[] Implied = [];

    private static bool IsImplied(in Element e) => e.Kind is CodeKind.Justification or CodeKind.AttrOn or CodeKind.AttrOff && e.Original is { Length: 0 };

    private static void Justify(List<Element> folded, ref int current, int wanted, bool alreadySaid)
    {
        if (current == wanted || alreadySaid) return;
        folded.Add(new Element(CodeKind.Justification, wanted, new RawCode(null, Implied)));
        current = wanted;
    }

    private static void Imply(List<Element> folded, CodeKind kind, uint attributes)
    {
        for (var a = 0; a < Attr.Count; a++)
            if ((attributes & (1u << a)) != 0)
                folded.Add(new Element(kind, a, new RawCode(null, Implied)));
    }

    // The attributes that are on after a code.
    private static uint Turned(uint on, in Element e) => e.Kind switch
    {
        CodeKind.AttrOn when e.Value < Attr.Count => on | (1u << e.Value),
        CodeKind.AttrOff when e.Value < Attr.Count => on & ~(1u << e.Value),
        _ => on,
    };

    private static bool TryFold(List<Element> items, int start, int justification, uint on, out List<Element> folded, out int next)
    {
        folded = [];
        next = start;
        var i = start + 1;
        var cols = 0;
        // What WordPerfect keeps for undo can sit anywhere in the definition; it stays part of the table's bytes.
        for (; i < items.Count && (LabelOf(items[i]) == "Tbl Col" || IsUndo(items[i])); i++)
            if (LabelOf(items[i]) == "Tbl Col") cols++;
        if (cols is < 1 or > 32 || i >= items.Count || LabelOf(items[i]) != "Tbl DefEnd") return false;
        i++;
        while (i < items.Count && IsUndo(items[i])) i++;
        // Formatting can also be set between the definition and the first row.
        var early = new List<Element>();
        for (; i < items.Count && (IsUndo(items[i]) || items[i].Kind is CodeKind.AttrOn or CodeKind.AttrOff
                 || items[i].Kind is CodeKind.Font or CodeKind.FontSize or CodeKind.Color && items[i].Original is not null); i++)
            if (!IsUndo(items[i])) early.Add(items[i]);
        var header = items.GetRange(start, i - start);
        // The cell codes, with the content in front of each one that follows the first.
        var markers = new List<int>();
        var end = -1;
        for (var k = i; k < items.Count; k++)
        {
            var label = LabelOf(items[k]);
            if (label == "Tbl Def") return false;
            if (label is "Row" or "Cell") markers.Add(k);
            else if (label == "Tbl Off") { end = k; break; }
        }

        if (end < 0 || markers.Count == 0 || markers[0] != i) return false;
        // Cells joined across columns have one code for the lot, so the columns are counted by the spans.
        var cells = new List<(CellInfo Info, int Column)>();
        var column = 0;
        foreach (var marker in markers)
        {
            if (LabelOf(items[marker]) == "Row" != (column == 0) || ReadCell(((RawCode)items[marker].Data!).Bytes) is not { } info) return false;
            cells.Add((info, column));
            column += info.Span;
            if (column > cols) return false;
            if (column == cols) column = 0;
        }

        if (column != 0) return false;
        var rows = cells.Count(c => c.Column == 0);

        var raw = new List<byte>();
        // An attribute code keeps no bytes of its own; there is only one way to write it.
        foreach (var h in header) raw.AddRange(h.Original ?? [h.Kind == CodeKind.AttrOn ? (byte)0xF2 : (byte)0xF3, (byte)h.Value, h.Kind == CodeKind.AttrOn ? (byte)0xF2 : (byte)0xF3]);
        raw.AddRange(items[markers[0]].Original!);
        // The columns' widths are in the column codes: flags, then the width in 1/1200 inch.
        var columns = header.Where(h => LabelOf(h) == "Tbl Col").Select(h => ColumnOf(((RawCode)h.Data!).Bytes)).ToArray();
        var spans = Enumerable.Repeat(1, rows * cols).ToArray();
        var fill = Enumerable.Repeat(-1, rows * cols).ToArray();
        var rowSpans = Enumerable.Repeat(1, rows * cols).ToArray();
        var headerRows = 0;
        bool allOff = true, outside = rows * cols > 1;
        var row = -1;
        foreach (var (info, at) in cells)
        {
            if (at == 0)
            {
                row++;
                if (info.Header && headerRows == row) headerRows++;
            }

            var cell = row * cols + at;
            fill[cell] = info.Fill;
            // Under a cell joined down the rows there is a code that says so, as wide as that cell, for each row.
            if (info.Rows == 0)
            {
                if (rowSpans[cell] != 0 || spans[cell] != info.Span) return false;
            }
            else
            {
                if (Enumerable.Range(cell, info.Span).Any(k => rowSpans[k] == 0)) return false;
                spans[cell] = info.Span;
                for (var k = 1; k < info.Span; k++) spans[cell + k] = 0;
                TableData.JoinDown(spans, rowSpans, cols, cell, info.Rows);
            }

            allOff &= info.BordersOff == (LeftOff | RightOff | TopOff | BottomOff);
            outside &= info.BordersOff == OutsideOnly(at, info.Span, cols, row, rows);
        }

        // Every cell covered from above must have had its code.
        var coded = cells.Count(c => c.Info.Rows == 0);
        if (coded != Enumerable.Range(0, rows * cols).Count(k => rowSpans[k] == 0 && spans[k] != 0)) return false;

        folded.Add(new Element(CodeKind.TableStart, cols, new TableData(rows, raw.ToArray(), columns.All(c => c.Width > 0.05) ? [.. columns.Select(c => c.Width)] : null,
            allOff ? TableBorders.None : outside ? TableBorders.Outside : TableBorders.Grid,
            spans.Any(x => x != 1) ? spans : null, fill.Any(x => x >= 0) ? fill : null, Math.Min(headerRows, rows - 1),
            rowSpans.Any(x => x != 1) ? rowSpans : null)));
        // The bytes of the early codes are with the table's; these say what they set.
        foreach (var e in early)
        {
            var name = e.Data as string ?? (e.Data as RawCode)?.Label;
            folded.Add(new Element(e.Kind, e.Value, new RawCode(name, Implied)));
            on = Turned(on, e);
        }

        var before = justification;
        for (var m = 0; m < markers.Count; m++)
        {
            var contentEnd = m + 1 < markers.Count ? markers[m + 1] : end;
            // A cell covered from above has no formatting of its own to show.
            var covered = cells[m].Info.Rows == 0;
            if (!covered) Justify(folded, ref justification, cells[m].Info.Justification ?? columns[cells[m].Column].Justification, markers[m] + 1 < contentEnd && items[markers[m] + 1].Kind == CodeKind.Justification);
            var cellOn = covered ? on : cells[m].Info.Attributes ?? columns[cells[m].Column].Attributes;
            Imply(folded, CodeKind.AttrOn, cellOn & ~on);
            for (var k = markers[m] + 1; k < contentEnd; k++)
            {
                folded.Add(items[k]);
                if (items[k].Kind == CodeKind.Justification) justification = items[k].Value;
                on = Turned(on, items[k]);
                // The cell's attributes hold whatever the codes in its text say.
                if (items[k].Kind == CodeKind.AttrOff && items[k].Value < Attr.Count) Imply(folded, CodeKind.AttrOn, cellOn & (1u << items[k].Value));
            }

            Imply(folded, CodeKind.AttrOff, cellOn & ~on);

            var follow = m + 1 < markers.Count ? items[markers[m + 1]] : items[end];
            // The columns a joined cell covers are empty cells with no code of their own.
            for (var k = 1; k < cells[m].Info.Span; k++) folded.Add(new Element(CodeKind.Cell, 0, new RawCode(null, [])));
            folded.Add(new Element(CodeKind.Cell, 0, new RawCode(null, follow.Original!)));
        }

        next = end + 1;
        Justify(folded, ref justification, before, next < items.Count && items[next].Kind == CodeKind.Justification);
        return true;
    }

    private static bool IsUndo(Element e) => LabelOf(e) is "Undo" or "Undo text";

    // The groups a table's bytes are made of, without what is kept for undo, which is not all of one group.
    private static List<(int At, int Size)> TableGroups(byte[] raw)
    {
        var groups = new List<(int At, int Size)>();
        for (var p = 0; p + 4 <= raw.Length;)
        {
            if (raw[p] is >= 0xF0 and <= 0xFE)
            {
                var length = FixedGroup(raw, p);
                var endAt = raw[p] == 0xF1 && raw[p + 1] == 0 && length > 0 ? FindUndoEnd(raw, p + length) : 0;
                if (endAt > 0) p = endAt;
                else if (length > 0) p += length;
                else break;
                continue;
            }

            var size = BinaryPrimitives.ReadUInt16LittleEndian(raw.AsSpan(p + 2));
            if (size == 0 || p + size > raw.Length) break;
            groups.Add((p, size));
            p += size;
        }

        return groups;
    }

    // The position just after the group that ends invalid (undo) text, found by walking the groups; 0 when there is none.
    private static int FindUndoEnd(byte[] d, int pos)
    {
        while (pos < d.Length)
        {
            var b = d[pos];
            if (b is >= 0xD0 and <= 0xEF)
            {
                var len = VariableGroupLength(d, pos);
                pos += len == 0 ? 1 : len;
            }
            else if (b is >= 0xF0 and <= 0xFE)
            {
                var len = FixedGroup(d, pos);
                if (len > 0 && b == 0xF1 && d[pos + 1] == 1) return pos + len;
                pos += len == 0 ? 1 : len;
            }
            else pos++;
        }

        return 0;
    }

    private static Element Raw(string label, byte[] d, int pos, int len, CodeKind kind = CodeKind.Unknown, int value = 0)
        => new(kind, value, new RawCode(label, d.AsSpan(pos, len).ToArray()));

    private static readonly Dictionary<byte, RawCode> SingleCodes = new();

    private const byte SoftHyphenByte = 0x82;

    /// <summary>The code for a place where a word may be divided.</summary>
    internal static Element SoftHyphen => SingleByte(SoftHyphenByte, [], 0);

    private static Element SingleByte(byte b, byte[] d, int pos)
    {
        RawCode Cached(string? label)
        {
            lock (SingleCodes)
            {
                if (!SingleCodes.TryGetValue(b, out var rc)) SingleCodes[b] = rc = new RawCode(label, [b]);
                return rc;
            }
        }

        // The line ends that also end a page: see the same for the line-end groups.
        if (!inSubDocument && b is 0xB4 or 0xB5 or 0xB7 or 0xBA or 0xC7 or 0xC8 or 0xCA or 0xCD) pastFirstPage = true;
        return b switch
        {
            0x80 => Element.Char(' '),
            0x81 => new Element(CodeKind.Char, 0xA0, Cached(null)),
            0x84 => new Element(CodeKind.Char, '-', Cached(null)),
            SoftHyphenByte or 0x83 => new Element(CodeKind.Unknown, 0, Cached("SHyph")),
            0xCC or 0xCB or 0xCA or 0xB9 or 0xB8 or 0xB7 => new Element(CodeKind.HardReturn, 0, Cached(null)),
            0xCF or 0xCE or 0xCD => new Element(CodeKind.SoftReturn, 0, Cached(null)),
            // A wrap that replaces no space, as after a hyphenated part of a word: it is not text, as libwpd has it.
            0xBC or 0xBB or 0xBA => new Element(CodeKind.Unknown, 0, Cached("DelSRt")),
            0xC7 or 0xB4 => new Element(CodeKind.HardPage, 0, Cached(null)),
            0xC8 or 0xC9 or 0xB5 or 0xB6 => new Element(CodeKind.ColumnBreak, 0, Cached(null)),
            >= 0xC0 and <= 0xC6 or >= 0xBD and <= 0xBF => new Element(CodeKind.Unknown, 0, Cached(b == 0xC6 ? "Cell" : b <= 0xBF ? "Tbl Off" : "Row")),
            0x87 => new Element(CodeKind.Unknown, 0, Cached("DormHRt")),
            _ => new Element(CodeKind.Unknown, 0, Cached("Code" + b.ToString("X2", System.Globalization.CultureInfo.InvariantCulture))),
        };
    }

    // The group's length in bytes, from its ID byte through its trailing ID byte; 0 when the framing is not consistent.
    // As in libwpd: after the ID come the sub-group, the size, and so on; the size counts everything from the ID on, and the
    // group ends with that size again (two bytes) and the ID again, so the next group starts at ID + size.
    private static int VariableGroupLength(byte[] d, int g)
    {
        var start = g + 1;
        if (start + 3 > d.Length) return 0;
        int size = BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(start + 1));
        if (size < 8 || g + size > d.Length) return 0;
        if (BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(start + size - 4)) != size) return 0;
        return d[start + size - 2] == d[g] ? size : 0;
    }

    private static int FixedGroup(byte[] d, int g)
    {
        var size = FixedGroupSize[d[g] - 0xF0];
        if (size == 0 || g + size > d.Length) return 0;
        return d[g + size - 1] == d[g] ? size : 0;
    }

    private static Element Fixed(byte[] d, int g, int len)
    {
        switch (d[g])
        {
            case ExtendedGroup:
                var cp = Wp6Charsets.ToUnicode(d[g + 1], d[g + 2]);
                return cp is { } c
                    ? new Element(CodeKind.Char, c, new RawCode(null, d.AsSpan(g, len).ToArray()))
                    : Raw("Char?", d, g, len);
            case 0xF2 when d[g + 1] < Attr.Count:
                return new Element(CodeKind.AttrOn, d[g + 1]);
            case 0xF3 when d[g + 1] < Attr.Count:
                return new Element(CodeKind.AttrOff, d[g + 1]);
            case 0xF1: return Raw("Undo", d, g, len);
            case 0xFB: return Raw("Hilite", d, g, len);
            case 0xFC: return Raw("/Hilite", d, g, len);
            default: return Raw("Code" + d[g].ToString("X2", System.Globalization.CultureInfo.InvariantCulture), d, g, len);
        }
    }

    private static Element Variable(byte[] d, int g, int len, Dictionary<int, string> fonts, WpDocument doc, ref bool seenText)
    {
        var id = d[g];
        int sub = d[g + 1];
        var flags = d[g + 4];
        var p = g + 5;
        var prefix = new List<int>();
        if ((flags & 0x80) != 0 && p < g + len)
        {
            int n = d[p++];
            for (var i = 0; i < n && p + 2 <= g + len; i++, p += 2) prefix.Add(BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(p)));
        }

        // p is now at the "size of non-deletable data" field; the contents follow it.
        var content = p + 2;
        var end = g + len - 3;   // the trailing size and ID
        int U8(int at) => at < end ? d[at] : 0;
        int U16(int at) => at + 2 <= end ? BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(at)) : 0;
        Element Mk(CodeKind kind, int value) => new(kind, value, new RawCode(null, d.AsSpan(g, len).ToArray()));
        Element Unk(string label) => Raw(label, d, g, len);

        switch (id)
        {
            // A box holding a picture or text, anchored to a character, paragraph or page; it is shown where its code is.
            case BoxGroupId when !inSubDocument && sub is 0 or 1 or 2 && ReadBox(d.AsSpan(g, len).ToArray(), prefix, fonts, doc) is { } boxed:
                return boxed;
            // A box in a header, footer or note: only its words are kept, there being no boxes in their text.
            // A picture in a header, footer or note; a box of words is below.
            case BoxGroupId when inSubDocument && !inSubBox && sub is 0 or 1 or 2 && ReadBox(d.AsSpan(g, len).ToArray(), prefix, fonts, doc) is { Kind: CodeKind.Picture } shown:
                return shown;
            case BoxGroupId when inSubDocument && !inSubBox && sub is 0 or 1 or 2 && BoxWords(d.AsSpan(g, len).ToArray(), prefix, fonts) is { Length: > 0 } words:
                return new Element(CodeKind.TextBox, 0, new TextBoxData(words, 2));
            // Define Text Columns: newspaper columns become the document's columns; the code stays as it was.
            case ColumnGroupId when sub == 2 && !inSubDocument && U8(content + 5) <= 6:
            {
                // Newspaper columns. A definition before any text sets up the document; a later one changes it from there on.
                var n = Math.Max(1, U8(content + 5));
                var fixedGap = U8(content + 6 + 3) == 1;
                var gap = Math.Clamp(fixedGap ? U16(content + 6 + 3 + 1) / 1200.0 : 0.5, 0, 2);
                // Parallel columns (types 2 and 3, the latter keeping each row on one page) always go on the code.
                if ((U8(content) & 3) >= 2 && n > 1)
                {
                    var (w, g2) = UnequalColumns(d, content + 6, n, doc.Page.TextWidth) is var (uw, ug) ? (uw, ug)
                        : ([.. Enumerable.Repeat(Math.Max(0.1, (doc.Page.TextWidth - gap * (n - 1)) / n), n)], Enumerable.Repeat(gap, n - 1).ToArray());
                    return new Element(CodeKind.Columns, n, new ColumnSettings(w, g2, d.AsSpan(g, len).ToArray()) { Parallel = true });
                }

                // Columns of different widths that start partway through go on the code, which the layout follows from there.
                // Ahead of all text they set up the document, whose columns are equal (Format > Columns).
                if (seenText && n > 1 && UnequalColumns(d, content + 6, n, doc.Page.TextWidth) is var (widths, gaps))
                    return new Element(CodeKind.Columns, n, new ColumnSettings(widths, gaps, d.AsSpan(g, len).ToArray()));
                if (n > 1 && doc.Page.ColumnsRead == 0)
                {
                    doc.Page.ColumnGap = gap;
                    doc.Page.ColumnGapRead = gap;
                    if (!seenText)
                    {
                        doc.Page.Columns = n;
                        doc.Page.ColumnsRead = n;
                        return Unk("Columns");
                    }
                }

                return seenText ? Mk(CodeKind.Columns, n) : Unk("Columns");
            }
            case CharacterGroupId when !inSubDocument && sub == 0x32 && len >= 14 && BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(g + 7)) == OwnOutline:
                return Unk("Para Num " + Math.Clamp(d[g + 9] + 1, 1, Outline.MaxLevel));
            case CharacterGroupId when sub == 0x2A: return Unk("Tbl Def");
            case CharacterGroupId when sub == 0x2B: return Unk("Tbl DefEnd");
            case CharacterGroupId when sub == 0x2C: return Unk("Tbl Col");
            // A footnote or endnote: its text is in a packet; the codes that follow (the number's display) stay as codes.
            case FootnoteGroupId when !inSubDocument && sub is 0 or 2 && prefix.Count > 0 && textPackets is { } notePackets
                                      && notePackets.TryGetValue(prefix[0], out var notePacket) && currentData is { } noteData:
                var (noteText, noteContent) = ReadNote(noteData, notePacket, fonts);
                return new Element(CodeKind.Footnote, sub == 2 ? 1 : 0, new NoteData(noteText, d.AsSpan(g, len).ToArray()) { Content = noteContent });
            case HeaderFooterGroupId when !inSubDocument && sub is 0 or 1 or 2 or 3 && prefix.Count > 0 && textPackets is { } packets
                                          && packets.TryGetValue(prefix[0], out var packet) && currentData is { } whole:
                // Those of the first page are the document's, a later one replacing an earlier; past it they change from where they are.
                var changes = seenText && pastFirstPage;
                var read = ReadHeaderFooter(whole, packet, sub, fonts, doc, keep: !changes);
                return changes ? new Element(CodeKind.HeaderChange, 0, new HeaderChange(sub, read, d.AsSpan(g, len).ToArray()))
                    : Unk(sub switch { 0 => "Header A", 1 => "Header B", 2 => "Footer A", _ => "Footer B" });
            // One with no text ends the header or footer there.
            case HeaderFooterGroupId when !inSubDocument && sub is 0 or 1 or 2 or 3 && prefix.Count == 0 && seenText && pastFirstPage:
                return new Element(CodeKind.HeaderChange, 0, new HeaderChange(sub, null, d.AsSpan(g, len).ToArray()));
            // The page number inside a header or footer (display number reference, page number on).
            case DisplayNumberGroupId when inSubDocument && sub == 0x04:
                return Element.Char(HeaderFooter.PageNumber);
            case EolGroupId:
                // The line ends that also end a page.
                if (!inSubDocument && sub is 0x03 or 0x06 or 0x08 or 0x09 or 0x0D or 0x0F or 0x10 or 0x13 or 0x16 or 0x19 or 0x1B or 0x1C) pastFirstPage = true;
                return sub switch
                {
                    // A wrap WordPerfect can take back, marked as not ending the paragraph's style: it ends the line.
                    0x14 when BreaksLine(d.AsSpan(g, len)) => Mk(CodeKind.HardReturn, 0),
                    0x04 or 0x05 or 0x06 or 0x17 or 0x18 or 0x19 => Mk(CodeKind.HardReturn, 0),
                    0x01 or 0x02 or 0x03 => Mk(CodeKind.SoftReturn, 0),
                    0x14 or 0x15 or 0x16 => Unk("DelSRt"),
                    0x09 or 0x1C => Mk(CodeKind.HardPage, 0),
                    0x07 or 0x08 or 0x1A or 0x1B => Mk(CodeKind.ColumnBreak, 0),
                    0x0A => Unk("Cell"),
                    >= 0x0B and <= 0x10 => Unk("Row"),
                    >= 0x11 and <= 0x13 => Unk("Tbl Off"),
                    _ => Unk("EOL"),
                };
            case TabGroupId:
                if ((flags & 0x40) != 0) return Unk("Tab(ign)");
                // The tab's type is in the upper five bits of the sub-code; the lower three are options.
                return (sub >> 3) switch
                {
                    1 or 2 or 4 or 10 or 18 or 26 => Mk(CodeKind.Tab, 0),
                    6 => Mk(CodeKind.Indent, 0),
                    7 => Mk(CodeKind.IndentBoth, 0),
                    0 => Mk(CodeKind.BackTab, 0),
                    8 or 9 => Mk(CodeKind.Center, 0),
                    16 => Mk(CodeKind.FlushRight, 0),
                    _ => Unk("Tab?"),
                };
            case ParagraphGroupId when sub == 0x01:
            {
                // Line spacing: a 32-bit fixed point number, whole part in the high word.
                var raw = (uint)(U16(content) | (U16(content + 2) << 16));
                var spacing = (short)(raw >> 16) + (raw & 0xFFFF) / 65535.0;
                return Mk(CodeKind.LineSpacing, (int)Math.Round(spacing * 100));
            }
            case ParagraphGroupId when sub == 0x04:
            {
                if (inSubDocument || ReadTabSet(d.AsSpan(content, Math.Max(0, end - content)), doc.Page) is not { } tabs) return Unk("Tab Set");
                // A tab set before any text sets up the document; a later one changes the stops from there on.
                if (seenText) return new Element(CodeKind.TabSet, 0, new TabSettings(tabs.Interval, tabs.Stops, d.AsSpan(g, len).ToArray()));
                doc.Page.TabInterval = tabs.Interval;
                doc.Page.TabStops.Clear();
                doc.Page.TabStops.AddRange(tabs.Stops);
                doc.Page.TabsRead = doc.Page.TabsKey;
                return Unk("Tab Set");
            }
            case ParagraphGroupId when sub == 0x05:
                return Mk(CodeKind.Justification, Math.Min(U8(content), 4));
            case CharacterGroupId when sub == 0x18:
                return Mk(CodeKind.Color, (U8(content) << 16) | (U8(content + 1) << 8) | U8(content + 2));
            case CharacterGroupId when sub == 0x1B:
                return Mk(CodeKind.FontSize, U16(content) * 2);
            case CharacterGroupId when sub == 0x1A && prefix.Count > 0:
            {
                var name = fonts.TryGetValue(prefix[0], out var n) ? n : "Font " + prefix[0];
                return new Element(CodeKind.Font, U16(content + 6) * 2, new RawCode(name, d.AsSpan(g, len).ToArray()));
            }
            case PageGroupId when sub == 0x11:
            {
                // Paper: three hash bytes, then length, width (in 1/1200 inch), a type and the orientation.
                var length = U16(content + 3) / 1200.0;
                var width = U16(content + 5) / 1200.0;
                var landscape = U8(content + 8) == 1;
                if (!seenText && length > 1 && width > 1)
                {
                    doc.Page.Width = landscape ? length : width;
                    doc.Page.Height = landscape ? width : length;
                }

                return Unk("Paper Sz/Typ");
            }
            case PageGroupId when sub is 0 or 1:
            {
                var inches = U16(content) / 1200.0;
                if (!seenText && inches < doc.Page.Height / 2) { if (sub == 0) doc.Page.Top = inches; else doc.Page.Bottom = inches; }
                if (seenText && !inSubDocument && inches < doc.Page.Height / 2)
                    return new Element(CodeKind.Margins, 0, new MarginChange(null, null, sub == 0 ? inches : null, sub == 1 ? inches : null, d.AsSpan(g, len).ToArray()));
                return Unk(sub == 0 ? "Top Mar" : "Bot Mar");
            }
            case ColumnGroupId when sub is 0 or 1:
            {
                var inches = U16(content) / 1200.0;
                // Both are distances from the paper's edges: the right margin is measured from the right edge.
                if (!seenText && inches < doc.Page.Width / 2) { if (sub == 0) doc.Page.Left = inches; else doc.Page.Right = inches; }
                if (seenText && !inSubDocument && inches < doc.Page.Width / 2)
                    return new Element(CodeKind.Margins, 0, new MarginChange(sub == 0 ? inches : null, sub == 1 ? inches : null, null, null, d.AsSpan(g, len).ToArray()));
                return Unk(sub == 0 ? "Lft Mar" : "Rgt Mar");
            }
            default:
                return Unk(id - 0xD0 < GroupNames.Length ? GroupNames[id - 0xD0] : "Code" + id.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    // Whether a line-end group says that it does not end a paragraph style (sub-function 0x8D), as libwpd reads it.
    private static bool BreaksLine(ReadOnlySpan<byte> g)
    {
        if (g.Length < 9) return false;
        var p = 4;
        if ((g[p++] & 0x80) != 0 && p < g.Length) p += 1 + 2 * g[p];
        if (p + 4 > g.Length) return false;
        var end = Math.Min(p + 2 + (g[p] | (g[p + 1] << 8)), g.Length);
        p += 4 + (g[p + 2] | (g[p + 3] << 8));
        while (p < end)
        {
            int code = g[p];
            if (code == 0x8D) return true;
            if (code is 0x8E or 0x8F or 0x81 && p + 2 < end) p += Math.Max(3, g[p + 1] | (g[p + 2] << 8));
            else if (EmbeddedSizes.TryGetValue(code, out var size)) p += size;
            else return false;
        }

        return false;
    }

    // The words of a text box, or null for another kind of box. A box inside that box is left alone.
    private static string? BoxWords(byte[] group, List<int> prefix, Dictionary<int, string> fonts)
    {
        if (textPackets is null || currentData is null || pictures?.Read(group) is not { Image: null }) return null;
        foreach (var id in prefix)
        {
            if (!textPackets.TryGetValue(id, out var packet)) continue;
            inSubBox = true;
            try { return ReadNoteText(currentData, packet, fonts); }
            finally { inSubBox = false; }
        }

        return null;
    }

    private static Element? ReadBox(byte[] group, List<int> prefix, Dictionary<int, string> fonts, WpDocument doc)
    {
        if (pictures?.Read(group) is not { } box || doc.Preserved is not { } packets) return null;
        var source = new Wp6Source(packets, group);
        if (box.Image is { } hidden && Wp6PictureWriter.ReadField(hidden) is { } field) return new Element(CodeKind.FormField, 0, field with { Wp6 = source });
        if (box.Image is { } drawn && Wp6PictureWriter.ReadEquation(drawn) is { } equation) return new Element(CodeKind.Equation, 0, equation with { Wp6 = source });
        if (box.Image is not { } image)
        {
            if (textPackets is null || currentData is null) return null;
            foreach (var id in prefix)
                if (textPackets.TryGetValue(id, out var packet))
                {
                    var width = box.Width is > 0.2 and < 20 ? box.Width : 2;
                    return new Element(CodeKind.TextBox, box.Alignment, new TextBoxData(ReadNoteText(currentData, packet, fonts), width) { Wp6 = source }.At(Place(box, box.Height * 72, doc.Page)));
                }

            return null;
        }

        // A horizontal line is saved as a drawing of one; see WriteElement.
        if (Wp6PictureWriter.IsLine(image)) return new Element(CodeKind.HorizontalLine, 0, source);

        var room = doc.Page.TextWidth * 72;
        var picture = PictureData.FromBytes(image, room);
        if (picture is null)
        {
            var vector = new PictureData(image, 0, 0);
            if (vector.Drawing is not { } shapes) return null;
            picture = vector with { Width = shapes.Width * 72, Height = shapes.Height * 72 };
        }

        var (w, h) = box is { Width: > 0, Height: > 0 } ? (box.Width * 72, box.Height * 72) : (picture.Width, picture.Height);
        var fit = Math.Min(1, room / w);
        // A picture anchored to its paragraph floats, with text beside it: its value says on which side it sits.
        var place = Place(box, h * fit, doc.Page);
        return new Element(CodeKind.Picture, place.Side, picture.At(place) with { Width = w * fit, Height = h * fit, Wp6 = source });
    }

    private static FloatPlace Place(Wp6Box box, double height, PageSetup page) => new(
        box.ParagraphAnchored ? 1 + box.Alignment : 0,
        // Centring takes no offset; one counted from the paper's edge has the margin in it.
        box.Alignment == 1 || (box.FromPage && box.Offset == 0) ? 0 : (box.Offset - (box.FromPage ? page.Left : 0)) * 72,
        box.DownFrom == Wp6BoxTop.Paragraph ? Math.Max(0, box.Down * 72) : 0,
        box.DownFrom == Wp6BoxTop.Paragraph ? null
            : box.DownFrom == Wp6BoxTop.Paper ? (box.Down - page.Top) * 72
            : box.Down * 72 + (box.DownAlign == 0 ? 0 : (page.TextHeight * 72 - height) / box.DownAlign));

    /// <summary>
    /// Gets whether <see cref="Write"/> keeps a picture, text box or horizontal line: one read from this document's file is
    /// written back, and a new one needs a file whose index can take more packets.
    /// </summary>
    public static bool Keeps(WpDocument doc, Element element)
    {
        var source = SourceOf(element);
        if (source is not null && ReferenceEquals(source.Packets, doc.Preserved)) return true;
        var pre = doc.Preserved is { Length: > 30 } kept && kept[0] == 0xFF ? kept : FreshHeader();
        return new PacketPlan(pre).CanAdd
               && (element.Data is not PictureData picture || picture.Drawing is not null || PictureData.FromBytes(picture.Bytes, 1) is not null);
    }

    private static Wp6Source? SourceOf(in Element e) => e.Data switch
    {
        PictureData picture => picture.Wp6,
        EquationData equation => equation.Wp6,
        FormFieldData field => field.Wp6,
        TextBoxData box => box.Wp6,
        Wp6Source line => line,
        _ => null,
    };

    // ---- writing ---------------------------------------------------------------------------------------------------

    /// <summary>
    /// Writes a document as WordPerfect 6.0. A document that was read from a file keeps that file's header and packets; fonts, sizes and
    /// headers or footers made in the editor are added as new prefix packets after the existing ones, as are new pictures.
    /// </summary>
    /// <param name="doc">The document.</param>
    /// <param name="decode">Gives the pixels of a PNG, JPEG, GIF or BMP picture; without it new pictures of those kinds are left out.</param>
    /// <param name="drawEquation">Draws equations, which are saved as pictures with their source beside them; without it they are left out.</param>
    /// <param name="drawField">Draws a form field, which is saved as a picture; without it form fields are left out.</param>
    public static byte[] Write(WpDocument doc, Func<PictureData, RasterImage?>? decode = null, EquationDrawer? drawEquation = null, FormFieldDrawer? drawField = null)
    {
        doc = DrawObjects(doc, drawEquation, drawField);
        var pre = doc.Preserved is { Length: > 30 } kept && kept[0] == 0xFF ? kept : FreshHeader();
        var minor61 = pre[11] != 0;
        var plan = new PacketPlan(pre);
        using var body = new MemoryStream();

        // A file read from WordPerfect keeps its own margin codes unless the margins were changed; anything else needs them written.
        var page = doc.Page;
        var skipMargins = page.Edited || (doc.Preserved is null
            && (page.Width, page.Height, page.Left, page.Right, page.Top, page.Bottom) != (8.5, 11, 1, 1, 1, 1));
        if (skipMargins)
        {
            // Margins the user changed are written as codes at the start, in place of the ones that were read.
            ushort Wpu(double inches) => (ushort)Math.Clamp(Math.Round(inches * 1200), 0, ushort.MaxValue);
            var form = new List<byte> { 0, 0, 0 };
            form.AddRange(BitConverter.GetBytes(Wpu(doc.Page.Height)));
            form.AddRange(BitConverter.GetBytes(Wpu(doc.Page.Width)));
            form.AddRange([0, 0]);   // type, portrait
            Group(body, PageGroupId, 0x11, 0, [], form.ToArray());
            Group(body, PageGroupId, 0, 0, [], BitConverter.GetBytes(Wpu(doc.Page.Top)));
            Group(body, PageGroupId, 1, 0, [], BitConverter.GetBytes(Wpu(doc.Page.Bottom)));
            Group(body, ColumnGroupId, 0, 0, [], BitConverter.GetBytes(Wpu(doc.Page.Left)));
            Group(body, ColumnGroupId, 1, 0, [], BitConverter.GetBytes(Wpu(doc.Page.Right)));
        }

        var columnsChanged = doc.Page.Columns != Math.Max(doc.Page.ColumnsRead, 1) || (doc.Page.ColumnsRead > 0 && Math.Abs(doc.Page.ColumnGap - doc.Page.ColumnGapRead) > 0.001);
        var columnsKept = doc.Page.ColumnsRead > 0 && !columnsChanged;
        if (!columnsKept && (doc.Page.Columns > 1 || doc.Page.ColumnsRead > 0))
        {
            WriteColumns(body, doc.Page, doc.Page.Columns);
        }

        var tabsChanged = doc.Page.TabsKey != doc.Page.TabsRead;
        if (tabsChanged) WriteTabSet(body, doc.Page);

        var rewriteHeaders = NeedsHeaderRewrite(doc);
        if (rewriteHeaders)
        {
            var a = doc.Page.HeaderB is null ? (byte)3 : (byte)1;
            var fa = doc.Page.FooterB is null ? (byte)3 : (byte)1;
            WriteHeaderFooter(body, plan, doc.Page.Header, 0, a, decode);
            WriteHeaderFooter(body, plan, doc.Page.HeaderB, 1, 2, decode);
            WriteHeaderFooter(body, plan, doc.Page.Footer, 2, fa, decode);
            WriteHeaderFooter(body, plan, doc.Page.FooterB, 3, 2, decode);
        }

        var font = new CurrentFont(doc.InitialFontName, doc.InitialFontSize * 100, -1) { TextWidth = (int)Math.Clamp(Math.Round(doc.Page.TextWidth * 1200), 1200, 60000), Packets = pre, Decode = decode, Page = doc.Page };
        // A document that did not come from WordPerfect may start in a font of its own, which only a code can say.
        if (doc.Preserved is null && (doc.InitialFontName != TextState.DefaultFont || doc.InitialFontSize != TextState.DefaultSize))
            WriteElement(body, new Element(CodeKind.Font, (int)Math.Round(doc.InitialFontSize * 100), doc.InitialFontName), plan, font);

        var seenText = false;
        var items = SettleCells(doc);
        for (var i = 0; i < items.Count; i++)
        {
            var e = items[i];
            if (e.IsChar) seenText = true;
            if (tabsChanged && !seenText && e.Data is RawCode { Label: "Tab Set" }) continue;
            if (skipMargins && !seenText && e.Data is RawCode { Label: "Top Mar" or "Bot Mar" or "Lft Mar" or "Rgt Mar" or "Paper Sz/Typ" }) continue;
            if (!columnsKept && e.Data is RawCode { Label: "Columns" }) continue;
            if (rewriteHeaders && e.Data is RawCode { Label: "Header A" or "Header B" or "Footer A" or "Footer B" }) continue;
            if (WriteGroup(body, items, i) is > 0 and var said) { i += said - 1; continue; }
            WriteElement(body, e, plan, font);
        }

        WriteStyles(doc, pre, plan);
        var bytes = plan.Assemble(body.ToArray());
        if (minor61 && bytes.Length > 24) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(20), (uint)bytes.Length);
        return bytes;
    }

    // WordPerfect has equation boxes of its own, but no sample to write them by: an equation becomes a picture. Its source goes
    // after the end of the picture's file, where programs do not look, so that this one can still edit it.
    // Form fields are saved the same way.
    private static WpDocument DrawObjects(WpDocument doc, EquationDrawer? draw, FormFieldDrawer? drawField)
    {
        if (!Enumerable.Range(0, doc.Count).Any(i => doc[i].Kind is CodeKind.Equation or CodeKind.FormField)) return doc;
        var state = new TextState(doc.InitialFontName, doc.InitialFontSize);
        var items = new List<Element>(doc.Count);
        for (var i = 0; i < doc.Count; i++)
        {
            var e = doc[i];
            state.Apply(e);
            if (e.Kind is not (CodeKind.Equation or CodeKind.FormField)) { items.Add(e); continue; }
            var look = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{state.FontName}|{state.EffectiveSize}|{state.Has(Attr.Bold)}|{state.Color}");
            if (e.Data is FormFieldData field)
            {
                if (field.Wp6 is { } kept && field.DrawnAs == look && ReferenceEquals(kept.Packets, doc.Preserved)) items.Add(new Element(CodeKind.Picture, 0, new PictureData([], 0, 0) { Wp6 = kept }));
                else if (drawField?.Invoke(field, state) is { } box) items.Add(new Element(CodeKind.Picture, 0, box.Picture with { Field = field with { DrawnAs = look, Wp6 = null } }));
                continue;
            }

            if (e.Data is not EquationData equation) continue;
            // One that looks as it did when it was read keeps the code it was read from.
            if (equation.Wp6 is { } source && equation.DrawnAs == look && ReferenceEquals(source.Packets, doc.Preserved)) items.Add(new Element(CodeKind.Picture, 0, new PictureData([], 0, 0) { Wp6 = source }));
            else if (draw?.Invoke(equation, state) is { } drawn) items.Add(new Element(CodeKind.Picture, 0, drawn.Picture with { Equation = equation with { DrawnAs = look, Wp6 = null } }));
        }

        var copy = new WpDocument { Page = doc.Page, InitialFontName = doc.InitialFontName, InitialFontSize = doc.InitialFontSize, Preserved = doc.Preserved };
        copy.Styles.Clear();
        foreach (var (name, style) in doc.Styles) copy.Styles[name] = style;
        copy.Load(items);
        return copy;
    }

    private static bool NeedsHeaderRewrite(WpDocument doc)
        => doc.Page.HeaderFooterEdited
           || (doc.Preserved is null && (doc.Page.Header is not null || doc.Page.Footer is not null || doc.Page.HeaderB is not null || doc.Page.FooterB is not null));

    /// <summary>Gets whether <see cref="Write"/> would lose this document's headers and footers: it has them to write but the file's index cannot take new packets.</summary>
    public static bool WouldLoseHeaders(WpDocument doc)
        => NeedsHeaderRewrite(doc) && NoRoomForPackets(doc);

    /// <summary>
    /// Gets whether saving would drop footnotes or endnotes: ones added or changed since the file was read need a packet for
    /// their text, and the file has no room for one.
    /// </summary>
    public static bool WouldLoseNotes(WpDocument doc)
    {
        ArgumentNullException.ThrowIfNull(doc);
        return NoRoomForPackets(doc) && doc.Slice(0, doc.Count).Any(e => e is { Kind: CodeKind.Footnote, Data: string });
    }

    private static bool NoRoomForPackets(WpDocument doc) => doc.Preserved is { Length: > 30 } kept && kept[0] == 0xFF && !new PacketPlan(kept).CanAdd;

    private static byte[] FreshHeader()
    {
        var header = new byte[30];
        header[0] = 0xFF; header[1] = (byte)'W'; header[2] = (byte)'P'; header[3] = (byte)'C';
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), 30);   // the body starts after the index header
        header[8] = 1; header[9] = 0x0A; header[10] = 2; header[11] = 0;
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(14), 16);  // index header right after the 16-byte header
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(18), 1);   // the number of prefix indices, counting from 1
        return header;
    }

    /// <summary>The font and size in force while writing, with the prefix packet of the font (-1 until one is needed).</summary>
    private sealed class CurrentFont(string name, double size, int pid)
    {
        public string Name { get; set; } = name;
        public double Size { get; set; } = size;
        public int Pid { get; set; } = pid;

        /// <summary>The columns and cell count of the table being written, and the number of cells written so far (0 when not in a table).</summary>
        public int TableCols { get; set; }
        public int TableCells { get; set; }
        public int TableDone { get; set; }
        public TableData? Table { get; set; }

        /// <summary>The justification the document has here, the one the file written so far says, and the file's before the table.</summary>
        public int Justification { get; set; }
        public int Written { get; set; }
        public int BeforeTable { get; set; }

        /// <summary>The cells still to come of a table that is written as it was read.</summary>
        public int KeptCells { get; set; }
        public PageSetup? Page { get; set; }

        /// <summary>The header and packets of the file the document was read from, when they are the ones being written.</summary>
        public byte[]? Packets { get; init; }

        public Func<PictureData, RasterImage?>? Decode { get; init; }

        /// <summary>Counts outline numbers, which are written as typed text.</summary>
        public Outline Outline { get; } = new();

        /// <summary>The width of the text area in 1/1200 inch, shared out between a table's columns.</summary>
        public int TextWidth { get; set; } = 6 * 1200;
    }

    /// <summary>The prefix packets to add to a file, and the work of putting them in its index.</summary>
    private sealed class PacketPlan
    {
        private readonly byte[] pre;
        private readonly int indexHeader;
        private readonly int count;
        private readonly Dictionary<string, int> fontIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<(byte Type, byte Flags, byte[] Data)> added = [];
        private readonly Dictionary<byte[], int> pictureIds = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<int, byte[]?> replaced = [];

        public PacketPlan(byte[] pre)
        {
            this.pre = pre;
            indexHeader = IndexHeader(pre);
            if (indexHeader + 14 > pre.Length) { count = -1; return; }
            count = Math.Max(1, (int)BinaryPrimitives.ReadUInt16LittleEndian(pre.AsSpan(indexHeader + 2)));
            foreach (var (id, name) in ReadFontNames(pre)) fontIds.TryAdd(name, id);
        }

        /// <summary>Gets whether new packets can be put in this file's index.</summary>
        public bool CanAdd => count > 0 && IndexIsSingleBlock();

        // After the count come two empty bytes, the size of the block (which may be left at 0) and where the next block is.
        private bool IndexIsSingleBlock()
        {
            var size = BinaryPrimitives.ReadUInt32LittleEndian(pre.AsSpan(indexHeader + 6));
            return pre[indexHeader + 4] == 0 && pre[indexHeader + 5] == 0 && (size == 0 || size == count * 14)
                && BinaryPrimitives.ReadUInt32LittleEndian(pre.AsSpan(indexHeader + 10)) == 0;
        }

        /// <summary>Returns the prefix id of the font packet for a name, adding the packet when the file has none; -1 when packets cannot be added.</summary>
        public int FontId(string name)
        {
            if (fontIds.TryGetValue(name, out var id)) return id;
            if (!CanAdd) return -1;
            id = Add(0x55, FontDescriptor(name));
            fontIds[name] = id;
            return id;
        }

        /// <summary>Makes sure the file has the packet of the app's outline; false when it cannot be added.</summary>
        public bool AddOutline()
        {
            if (outline) return true;
            // No style packets for the levels; then the hash, and I. A. 1. a. 1 as the numbering methods.
            var data = new byte[2 + 16 + 1 + 2 + 8 + 1];
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(19), OwnOutline);
            new byte[] { 4, 2, 0, 1, 0 }.CopyTo(data, 21);
            if (pre.AsSpan().IndexOf(data) >= 0) return outline = true;
            if (!CanAdd) return false;
            Add(0x31, data);
            return outline = true;
        }

        private bool outline;

        /// <summary>Adds a general text packet and returns its id, or -1 when packets cannot be added.</summary>
        public int AddText(byte[] block)
        {
            if (!CanAdd) return -1;
            var data = new byte[10 + block.Length];
            data[0] = 1;                                         // one text block
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(6), (uint)block.Length);
            block.CopyTo(data, 10);
            return Add(GeneralTextPacketType, data);
        }

        /// <summary>
        /// Adds what a new picture's box code names, and returns the ids of its box style and file name packets; null when
        /// the picture cannot be written.
        /// </summary>
        public ushort[]? AddPicture(PictureData picture, int width, int height, Func<PictureData, RasterImage?>? decode)
        {
            if (!CanAdd || count + added.Count > 0x7000) return null;
            // A form field that looks like another is still its own.
            if (picture.Field is not null || !pictureIds.TryGetValue(picture.Bytes, out var file))
            {
                if (Wp6PictureWriter.ToWpg(picture, decode) is not { } wpg) return null;
                var image = Add(0x6F, wpg);
                pictureIds[picture.Bytes] = file = Add(0x40, Wp6PictureWriter.FilenamePacket(image), flags: 1);
            }

            return [(ushort)Add(0x41, Wp6PictureWriter.BoxStylePacket(width, height, Wp6PictureWriter.Image)), (ushort)file];
        }

        /// <summary>Adds what a new text box's code names: its box style and its text.</summary>
        public ushort[]? AddTextBox(byte[] text, int width, int height)
        {
            if (!CanAdd || count + added.Count > 0x7000) return null;
            var packet = AddText(text);
            return [(ushort)Add(0x41, Wp6PictureWriter.BoxStylePacket(width, height, Wp6PictureWriter.Text)), (ushort)packet];
        }

        /// <summary>Adds a named style's packet.</summary>
        public void AddStyle(byte[] data) => Add(StylePacketType, data, StylePacketFlags);

        /// <summary>Gives a packet the file has new contents, under the same id.</summary>
        public void Replace(int id, byte[] data) => replaced[id] = data;

        /// <summary>Empties a packet's place in the index; the ids of the others stay as they are.</summary>
        public void Remove(int id) => replaced[id] = null;

        private int Add(byte type, byte[] data, byte flags = 0)
        {
            added.Add((type, flags, data));
            return count + added.Count - 1;
        }

        /// <summary>Returns the file: the preserved header and packets (shifted to make room in the index), the new packets and the body.</summary>
        public byte[] Assemble(byte[] body)
        {
            if (added.Count == 0 && replaced.Count == 0) return [.. pre, .. body];
            var n = count - 1;
            var entriesEnd = indexHeader + 14 + n * 14;
            var shift = added.Count * 14;
            var head = new List<byte>(pre.AsSpan(0, entriesEnd).ToArray());
            for (var i = 0; i < n; i++)
            {
                var at = indexHeader + 14 + i * 14 + 10;
                var offset = BinaryPrimitives.ReadUInt32LittleEndian(pre.AsSpan(at));
                if (offset >= entriesEnd) BinaryPrimitives.WriteUInt32LittleEndian(CollectionsMarshalSpan(head, at), offset + (uint)shift);
            }

            var tail = pre.AsSpan(entriesEnd).ToArray();
            var packetStart = entriesEnd + shift + tail.Length;
            var packets = new List<byte>();
            foreach (var (type, flags, data) in added)
            {
                var e = new byte[14];
                e[0] = flags;
                e[1] = type;
                BinaryPrimitives.WriteUInt16LittleEndian(e.AsSpan(2), 1);                 // use count
                BinaryPrimitives.WriteUInt32LittleEndian(e.AsSpan(6), (uint)data.Length);
                BinaryPrimitives.WriteUInt32LittleEndian(e.AsSpan(10), (uint)(packetStart + packets.Count));
                head.AddRange(e);
                packets.AddRange(data);
            }

            // New contents for a packet go after the added ones. The old bytes stay where they were, with nothing pointing at them.
            foreach (var (id, data) in replaced)
            {
                var entry = CollectionsMarshalSpan(head, indexHeader + 14 + (id - 1) * 14)[..14];
                if (data is null) { entry.Clear(); continue; }
                BinaryPrimitives.WriteUInt32LittleEndian(entry[6..], (uint)data.Length);
                BinaryPrimitives.WriteUInt32LittleEndian(entry[10..], (uint)(packetStart + packets.Count));
                packets.AddRange(data);
            }

            head.AddRange(tail);
            head.AddRange(packets);
            var all = head.ToArray();
            BinaryPrimitives.WriteUInt16LittleEndian(all.AsSpan(indexHeader + 2), (ushort)(count + added.Count));
            if (BinaryPrimitives.ReadUInt32LittleEndian(all.AsSpan(indexHeader + 6)) != 0)
                BinaryPrimitives.WriteUInt32LittleEndian(all.AsSpan(indexHeader + 6), (uint)((count + added.Count) * 14));
            BinaryPrimitives.WriteUInt32LittleEndian(all.AsSpan(4), (uint)all.Length);   // the body starts after the packets
            return [.. all, .. body];
        }

        private static Span<byte> CollectionsMarshalSpan(List<byte> list, int at) => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list)[at..];
    }

    // A cell starts with a row-and-cell code at the first cell of a row and a cell code after that; both carry the cell
    // information. A cell covered by a joined one has no code.
    private static void WriteCellStart(MemoryStream o, CurrentFont font)
    {
        var def = font.Table!;
        var columns = font.TableCols;
        var cell = font.TableDone;
        var span = def.SpanOf(cell);
        if (span <= 0) return;
        int column = cell % columns, row = cell / columns;
        span = Math.Min(span, columns - column);
        var content = new List<byte> { 0, 0 };                                       // no deletable sub-function data
        if (column == 0) content.AddRange([0x80, (byte)(row < def.HeaderRows ? 0x04 : 0), 0, 0, 0x80]);   // row: no height
        var rows = def.RowSpanOf(cell);                                              // columns and rows covered
        if (rows == 0) content.AddRange([0x85, (byte)(128 + span), 1, 0x85]);
        else if (span > 1 || rows > 1) content.AddRange([0x85, (byte)span, (byte)Math.Min(rows, 255), 0x85]);
        if (def.FillOf(cell) is >= 0 and var rgb)                                    // foreground at full shade, over white
            content.AddRange([0x86, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 100, 255, 255, 255, 100, 0x86]);
        content.AddRange([0x84, 0, 0, 0, 0, 0, 0, 0, 0x84]);                        // cell information
        var off = def.Borders switch
        {
            TableBorders.None => LeftOff | RightOff | TopOff | BottomOff,
            TableBorders.Outside => OutsideOnly(column, span, columns, row, font.TableCells / columns),
            _ => 0,
        };
        if (off != 0) content.AddRange([0x8B, (byte)off, 0x8B]);
        // The size of the non-deletable data is written by Group; the leading two bytes are the deletable size.
        Group(o, EolGroupId, (byte)(column == 0 ? 0x0B : 0x0A), 0, [], content.ToArray());
    }

    private static byte[] FontDescriptor(string name)
    {
        var chars = new List<byte>();
        foreach (var rune in name.EnumerateRunes())
        {
            if (rune.Value is > 0x20 and <= 0x7E or 0x20) chars.AddRange([(byte)rune.Value, 0]);
            else if (Wp6Charsets.FromUnicode(rune.Value) is { } ext) chars.AddRange([ext.Character, ext.Set]);
        }

        chars.AddRange([0, 0]);
        var d = new byte[24 + chars.Count];
        BinaryPrimitives.WriteUInt16LittleEndian(d.AsSpan(22), (ushort)chars.Count);
        chars.CopyTo(d, 24);
        return d;
    }

    private static void WriteHeaderFooter(MemoryStream body, PacketPlan plan, HeaderFooter? hf, byte sub, byte occurrence, Func<PictureData, RasterImage?>? decode)
    {
        if (hf is null) return;
        using var text = new MemoryStream();
        if (hf.Alignment != Justification.Left) Group(text, ParagraphGroupId, 0x05, 0, [], [(byte)hf.Alignment]);
        if (hf.Picture is { } picture)
        {
            var width = (int)Math.Clamp(Math.Round(picture.Width / 72 * 1200), 1, ushort.MaxValue);
            var height = (int)Math.Clamp(Math.Round(picture.Height / 72 * 1200), 1, ushort.MaxValue);
            if (plan.AddPicture(picture, width, height, decode) is { } ids)
                Group(text, BoxGroupId, 0x00, 0x80, ids, Wp6PictureWriter.BoxContents(width, height, Wp6PictureWriter.Image, 0));
        }

        foreach (var rune in hf.Text.EnumerateRunes())
        {
            if (rune.Value == '\n') text.WriteByte(0xCC);
            else if (rune.Value == HeaderFooter.PageNumber)
            {
                Group(text, DisplayNumberGroupId, 0x04, 0, [], [0]);
                Group(text, DisplayNumberGroupId, 0x05, 0, [], []);
            }
            else WriteChar(text, rune.Value);
        }

        text.WriteByte(0xCC);
        var pid = plan.AddText(text.ToArray());
        if (pid < 0) return;
        Group(body, HeaderFooterGroupId, sub, 0x80, [(ushort)pid], [occurrence], [0, 0, 0, 0, 0, 0xFF, 0xFF]);
    }

    // In the file a cell starts with its own justification and a table's ends with it: says again what the document has.
    private static void KeepJustification(MemoryStream o, CurrentFont font, int written)
    {
        font.Written = written;
        if (font.Justification == written) return;
        Group(o, ParagraphGroupId, 0x05, 0, [], [(byte)font.Justification]);
        font.Written = font.Justification;
    }

    // A kept table's cell codes are written as they were read, and a cell's code can turn attributes on for all its text. Where
    // the text no longer has one of them everywhere, it is taken out of the code and the codes around the text say the rest.
    private static List<Element> SettleCells(WpDocument doc)
    {
        var items = doc.Slice(0, doc.Count).ToList();
        var on = 0u;
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].Kind != CodeKind.TableStart || items[i].Data is not TableData { Raw: { } raw } table) { on = Turned(on, items[i]); continue; }
            // The table's bytes are its definition, its columns and the first cell's code, one group after another.
            var groups = TableGroups(raw);
            var columns = groups.Where(g => raw[g.At] == CharacterGroupId && raw[g.At + 1] == 0x2C).Select(g => ColumnOf(raw[g.At..(g.At + g.Size)]).Attributes).ToArray();
            var cols = items[i].Value;
            if (groups.Count == 0 || columns.Length != cols) continue;

            var code = i;            // the element that holds the cell's code
            var codeAt = groups[^1].At;
            var k = i + 1;
            for (var cell = 0; cell < cols * table.Rows && k < items.Count; cell++)
            {
                var all = items[code].Original!;
                var group = all[codeAt..];
                var info = group.Length > 4 ? ReadCell(group) : null;   // a column a joined cell covers has no code
                var cellOn = info is { } said ? said.Attributes ?? columns[cell % cols] : 0;
                var lost = 0u;
                var start = k;
                for (; k < items.Count && items[k].Kind != CodeKind.Cell; k++)
                {
                    on = Turned(on, items[k]);
                    if (items[k].IsChar) lost |= cellOn & ~on;
                }

                if (lost != 0 && info is { AttributesAt: > 0 } found)
                {
                    var changed = all.ToArray();
                    var at = codeAt + found.AttributesAt;
                    var left = cellOn & ~lost;
                    changed[at + 1] |= 0x01;   // the cell's own, not the column's
                    BinaryPrimitives.WriteUInt16LittleEndian(changed.AsSpan(at + 4), (ushort)left);
                    changed[at + 6] = (byte)((changed[at + 6] & ~0x03) | (int)(left >> 16));
                    items[code] = code == i
                        ? items[code] with { Data = table with { Raw = changed } }
                        : items[code] with { Data = new RawCode(null, changed) };
                    table = (TableData)items[i].Data!;
                    for (var j = start; j < k; j++)
                        if (IsImplied(items[j]) && items[j].Kind != CodeKind.Justification && (lost & (1u << items[j].Value)) != 0)
                            items[j] = items[j] with { Data = null };
                }

                // The code of the next cell is in the [Cell] that ends this one.
                code = k;
                codeAt = 0;
                k++;
                if (code >= items.Count || items[code].Original is null) break;
            }

            i = k - 1;
        }

        return items;
    }

    private static void WriteElement(MemoryStream o, in Element e, PacketPlan plan, CurrentFont font)
    {
        // A table written as it was read says these in its cells' codes; one that was made or changed here does not.
        if (e.Kind != CodeKind.Justification && IsImplied(e))
        {
            if (font.KeptCells == 0) o.Write(e.Kind == CodeKind.AttrOn ? [0xF2, (byte)e.Value, 0xF2] : [0xF3, (byte)e.Value, 0xF3]);
            return;
        }

        // A font, size or colour a table set ahead of its first row: the table's bytes say it when they are written as they were.
        if (e.Kind is CodeKind.Font or CodeKind.FontSize or CodeKind.Color && e.Original is { Length: 0 })
        {
            if (font.KeptCells == 0) WriteElement(o, new Element(e.Kind, e.Value, e.Kind == CodeKind.Font ? (e.Data as RawCode)?.Label : null), plan, font);
            return;
        }

        if (e.Kind == CodeKind.Justification)
        {
            font.Justification = e.Value;
            // The cells of a table that is written as it was read say this themselves.
            if (IsImplied(e) && font.KeptCells == 0) KeepJustification(o, font, font.Written);
            font.Written = e.Value;
            if (IsImplied(e)) return;
        }
        else if (e.Kind == CodeKind.TableStart && e.Original is not null)
        {
            font.BeforeTable = font.Written;
            font.KeptCells = e.Value * e.TableRows;
        }
        else if (e.Kind == CodeKind.Cell && font.KeptCells > 0 && --font.KeptCells == 0) font.Written = font.BeforeTable;

        if (e.Original is { } raw && !(e.Kind == CodeKind.Cell && font.TableCols > 0))
        {
            o.Write(raw);
            if (e.Kind == CodeKind.Font)
            {
                // Track the font so that later size codes made in the editor name its packet.
                font.Name = (e.Data as RawCode)?.Label ?? font.Name;
                font.Pid = raw.Length >= 8 && (raw[4] & 0x80) != 0 ? raw[6] | (raw[7] << 8) : -1;
                if (e.Value > 0) font.Size = e.Value;
            }
            else if (e.Kind == CodeKind.FontSize) font.Size = e.Value;
            return;
        }

        switch (e.Kind)
        {
            case CodeKind.Char: WriteChar(o, e.Value); break;
            case CodeKind.AttrOn when e.Value < Attr.Count: o.Write([0xF2, (byte)e.Value, 0xF2]); break;
            case CodeKind.AttrOff when e.Value < Attr.Count: o.Write([0xF3, (byte)e.Value, 0xF3]); break;
            case CodeKind.HardReturn: o.WriteByte(0xCC); break;
            case CodeKind.SoftReturn: o.WriteByte(0xCF); break;
            case CodeKind.HardPage: o.WriteByte(0xC7); break;
            case CodeKind.ColumnBreak: o.WriteByte(0xC9); break;
            case CodeKind.Columns: WriteColumns(o, font.Page!, e.Value, e.Data as ColumnSettings); break;
            case CodeKind.TabSet when e.Data is TabSettings tabs:
            {
                var page = font.Page!.Clone();
                page.TabInterval = tabs.Interval;
                page.TabStops.Clear();
                page.TabStops.AddRange(tabs.Stops);
                WriteTabSet(o, page);
                break;
            }
            // Changes read from a WordPerfect 6 file are written back as they were, above; these are from elsewhere.
            case CodeKind.Margins when e.Data is MarginChange margins:
            {
                void Margin(byte group, byte code, double? inches)
                {
                    if (inches is { } v) Group(o, group, code, 0, [], BitConverter.GetBytes((ushort)Math.Clamp(Math.Round(v * 1200), 0, 60000)));
                }

                Margin(ColumnGroupId, 0, margins.Left);
                Margin(ColumnGroupId, 1, margins.Right);
                Margin(PageGroupId, 0, margins.Top);
                Margin(PageGroupId, 1, margins.Bottom);
                break;
            }
            case CodeKind.HeaderChange when e.Data is HeaderChange change:
                if (change.Value is { } value) WriteHeaderFooter(o, plan, value, (byte)change.Slot, 3, font.Decode);
                else Group(o, HeaderFooterGroupId, (byte)change.Slot, 0, [], [0, 0, 0, 0, 0, 0xFF, 0xFF]);
                break;
            case CodeKind.Tab: WriteTab(o, LeftTab); break;
            case CodeKind.Indent: WriteTab(o, LeftIndent); break;
            case CodeKind.IndentBoth: WriteTab(o, BothIndent); break;
            case CodeKind.BackTab: WriteTab(o, BackTabCode); break;
            case CodeKind.Center: WriteTab(o, CenterCode); break;
            case CodeKind.FlushRight: WriteTab(o, FlushRightCode); break;
            case CodeKind.Justification: Group(o, ParagraphGroupId, 0x05, 0, [], [(byte)e.Value]); break;
            case CodeKind.LineSpacing:
            {
                var spacing = e.Value / 100.0;
                var whole = (int)Math.Floor(spacing);
                var frac = (uint)Math.Round((spacing - whole) * 65535);
                Group(o, ParagraphGroupId, 0x01, 0, [], BitConverter.GetBytes(((uint)(ushort)whole << 16) | frac));
                break;
            }
            case CodeKind.Color: Group(o, CharacterGroupId, 0x18, 0, [], [(byte)(e.Value >> 16), (byte)(e.Value >> 8), (byte)e.Value]); break;
            case CodeKind.Font when e.Data is string name:
            {
                var pid = plan.FontId(name);
                if (pid < 0) break;
                font.Name = name;
                font.Pid = pid;
                if (e.Value > 0) font.Size = e.Value;
                // Old matched point size, hash, matched font index and matched point size, in 1/50 point.
                var units = (ushort)Math.Clamp(Math.Round(font.Size / 2), 1, ushort.MaxValue);
                var content = new byte[8];
                BinaryPrimitives.WriteUInt16LittleEndian(content, units);
                BinaryPrimitives.WriteUInt16LittleEndian(content.AsSpan(4), (ushort)pid);
                BinaryPrimitives.WriteUInt16LittleEndian(content.AsSpan(6), units);
                Group(o, CharacterGroupId, 0x1A, 0x80, [(ushort)pid], content);
                break;
            }
            case CodeKind.TableStart when e.Value > 0 && e.TableRows is var rows && rows > 0 && font.TableCols == 0:
            {
                // A table definition (position and left offset), one column group per column, the end of the definition, then the first cell.
                font.TableCols = Math.Min(e.Value, 32);
                font.TableCells = font.TableCols * rows;
                font.TableDone = 0;
                font.Table = e.TableDef;
                var nd = new byte[18];
                Group(o, CharacterGroupId, 0x2A, 0, [], nd);
                var equal = (ushort)Math.Clamp(font.TextWidth / font.TableCols, 1, ushort.MaxValue);
                var own = e.TableWidths is { } tw && tw.Length == font.TableCols ? tw : null;
                for (var c = 0; c < font.TableCols; c++)
                {
                    var width = own is null ? equal : (ushort)Math.Clamp(Math.Round(own[c] * 1200), 1, ushort.MaxValue);
                    var col = new byte[17];
                    BinaryPrimitives.WriteUInt16LittleEndian(col.AsSpan(1), width);
                    BinaryPrimitives.WriteUInt16LittleEndian(col.AsSpan(3), 100);   // left and right gutter
                    BinaryPrimitives.WriteUInt16LittleEndian(col.AsSpan(5), 100);
                    col[11] = 0x20;                                                  // left aligned
                    Group(o, CharacterGroupId, 0x2C, 0, [], col);
                }

                Group(o, CharacterGroupId, 0x2B, 0, [], []);
                font.BeforeTable = font.Written;
                WriteCellStart(o, font);
                KeepJustification(o, font, 0);
                break;
            }
            case CodeKind.Cell when font.TableCols > 0:
                font.TableDone++;
                if (font.TableDone >= font.TableCells)
                {
                    Group(o, EolGroupId, 0x11, 0, [], [0, 0]);                       // table off
                    font.TableCols = 0;
                    KeepJustification(o, font, font.BeforeTable);
                }
                else
                {
                    WriteCellStart(o, font);
                    KeepJustification(o, font, 0);
                }

                break;
            case CodeKind.ParaNumber:
            {
                var level = Math.Clamp(e.Value, 1, Outline.MaxLevel);
                // Tabs for the level, then the number inside WordPerfect's paragraph number codes. A file whose index cannot
                // take the outline's packet gets the number as typed text.
                var own = plan.AddOutline();
                for (var k = 1; k < level; k++) WriteTab(o, LeftTab);
                // The brackets and full stop stand outside the codes around the number itself.
                var label = font.Outline.Next(e.Value);
                var (opening, number, closing) = (label.StartsWith('(') ? "(" : "", label.Trim('(', ')', '.'), label[^1] is '.' or ')' ? label[^1..] : "");
                if (own) Group(o, CharacterGroupId, 0x32, 0, [], [OwnOutline & 0xFF, OwnOutline >> 8, (byte)(level - 1), 0]);
                foreach (var ch in opening) WriteChar(o, ch);
                if (own) Group(o, DisplayNumberGroupId, 0x0C, 0, [], [(byte)level]);
                foreach (var ch in number) WriteChar(o, ch);
                if (own) Group(o, DisplayNumberGroupId, 0x0D, 0, [], []);
                foreach (var ch in closing) WriteChar(o, ch);
                if (own) Group(o, CharacterGroupId, 0x33, 0, [], []);

                WriteTab(o, LeftTab);
                break;
            }
            case CodeKind.Footnote when e.Data is string or NoteData { Raw: null }:
            {
                // The note's text goes in its own text packet; the body holds an "on" code naming it and an "off" code.
                using var text = new MemoryStream();
                WriteText(text, e.NoteText);

                var pid = plan.AddText(text.ToArray());
                if (pid < 0) break;
                var endnote = e.Value == 1;
                Group(o, FootnoteGroupId, (byte)(endnote ? 0x02 : 0x00), 0x80, [(ushort)pid], [], [0, 0, 0, 0, 0]);
                Group(o, FootnoteGroupId, (byte)(endnote ? 0x03 : 0x01), 0, [], []);
                break;
            }
            case CodeKind.Picture or CodeKind.TextBox or CodeKind.HorizontalLine when SourceOf(e) is { } source && ReferenceEquals(source.Packets, font.Packets):
                o.Write(source.Group);
                break;
            case CodeKind.Picture when e.Data is PictureData picture:
            {
                var width = (int)Math.Clamp(Math.Round(picture.Width / 72 * 1200), 1, ushort.MaxValue);
                var height = (int)Math.Clamp(Math.Round(picture.Height / 72 * 1200), 1, ushort.MaxValue);
                if (plan.AddPicture(picture, width, height, font.Decode) is not { } ids) break;
                var beside = e.Value is >= 1 and <= 3;
                Group(o, BoxGroupId, Wp6PictureWriter.BoxKind(beside ? picture : null), 0x80, ids, Wp6PictureWriter.BoxContents(width, height, Wp6PictureWriter.Image, beside ? e.Value - 1 : 0, beside ? picture : null, font.TextWidth));
                break;
            }
            case CodeKind.HorizontalLine:
            {
                // libwpd, and so LibreOffice, ignores WordPerfect's own line code, which leaves no way to check one. The line
                // is written as a drawing of a line across the text area instead, and read back as a line.
                var width = font.TextWidth;
                const int height = 100;
                var drawing = new PictureData(Wp6PictureWriter.LineWpg(width, height), width / 1200.0 * 72, height / 1200.0 * 72);
                if (plan.AddPicture(drawing, width, height, null) is not { } ids) break;
                Group(o, BoxGroupId, 0x00, 0x80, ids, Wp6PictureWriter.BoxContents(width, height, Wp6PictureWriter.Image, 0));
                break;
            }
            case CodeKind.TextBox when e.Data is TextBoxData box:
            {
                using var text = new MemoryStream();
                WriteText(text, box.Text);

                var width = (int)Math.Clamp(Math.Round(box.Width * 1200), 1, ushort.MaxValue);
                var height = (int)Math.Clamp(Math.Round(box.EstimateHeight(font.Size / 100.0) / 72 * 1200), 1, ushort.MaxValue);
                if (plan.AddTextBox(text.ToArray(), width, height) is not { } ids) break;
                Group(o, BoxGroupId, Wp6PictureWriter.BoxKind(box.Floating ? box : null), 0x80, ids, Wp6PictureWriter.BoxContents(width, height, Wp6PictureWriter.Text, e.Value, box.Floating ? box : null, font.TextWidth));
                break;
            }
            case CodeKind.FontSize:
            {
                font.Size = e.Value;
                if (font.Pid < 0) font.Pid = plan.FontId(font.Name);
                if (font.Pid < 0) break;
                Group(o, CharacterGroupId, 0x1B, 0x80, [(ushort)font.Pid], BitConverter.GetBytes((ushort)Math.Clamp(Math.Round(e.Value / 2.0), 1, ushort.MaxValue)));
                break;
            }
        }
    }

    // A tab set holds: whether positions count from the left margin, that margin, the number of entries, then a type and a
    // position (1/1200 inch from the paper's edge) each. An entry with the top bit repeats a spacing that many times.
    private static void WriteTabSet(MemoryStream o, PageSetup page)
    {
        static ushort Units(double inches) => (ushort)Math.Clamp(Math.Round(inches * 1200), 0, 0xFFFE);
        var interval = Math.Clamp(page.TabInterval, 0.1, 4);
        var stops = page.TabStops.Take(40).ToList();
        if (stops.Count == 0) stops.Add(interval);
        var content = new List<byte> { 1 };                               // counted from the left margin
        content.AddRange(BitConverter.GetBytes(Units(page.Left)));
        content.Add((byte)(stops.Count + 1));
        // The stops that repeat are of the kind of the one before them, so a left one comes before them.
        if (stops[^1].Kind != TabKind.Left)
        {
            stops.Add(stops[^1].At + interval);
            content[^1]++;
        }

        foreach (var stop in stops)
        {
            content.Add((byte)stop.Kind);                                // no leader
            content.AddRange(BitConverter.GetBytes(Units(page.Left + stop.At)));
        }

        var repeats = (int)Math.Clamp(Math.Ceiling((page.Width - page.Left - stops[^1].At) / interval), 1, 127);
        content.Add((byte)(0x80 | repeats));
        content.AddRange(BitConverter.GetBytes(Units(interval)));
        Group(o, ParagraphGroupId, 0x04, 0, [], content.ToArray());
    }

    private static (double Interval, List<TabStop> Stops)? ReadTabSet(ReadOnlySpan<byte> data, PageSetup page)
    {
        if (data.Length < 4) return null;
        var adjust = data[0] == 0 ? page.Left : BinaryPrimitives.ReadUInt16LittleEndian(data[1..]) / 1200.0;
        var stops = new List<TabStop>();
        double last = 0, interval = 0;
        for (var k = 0; k < data[3] && 4 + 3 * k + 3 <= data.Length; k++)
        {
            var type = data[4 + 3 * k];
            var value = BinaryPrimitives.ReadUInt16LittleEndian(data[(5 + 3 * k)..]);
            if ((type & 0x80) != 0)
            {
                interval = value / 1200.0;
                last += (type & 0x7F) * interval;
            }
            else if (value != 0xFFFF)
            {
                last = value / 1200.0 - adjust;
                var kind = (type & 0x0F) is 1 or 2 or 3 ? (TabKind)(type & 0x0F) : TabKind.Left;
                if (last > 0.001 && last < page.Width && (stops.Count == 0 || last > stops[^1].At + 0.001)) stops.Add(new TabStop(Math.Round(last, 3), kind));
            }
        }

        if (stops.Count == 0 && interval <= 0) return null;
        interval = interval > 0 ? Math.Round(interval, 3) : 0.5;
        // One stop at the interval is only the start of the repeats, not a stop the user set.
        if (stops.Count == 1 && stops[0].Kind == TabKind.Left && Math.Abs(stops[0].At - interval) < 0.002) stops.Clear();
        // So is a left stop one interval past a last stop of another kind.
        if (stops.Count > 1 && stops[^1].Kind == TabKind.Left && stops[^2].Kind != TabKind.Left && Math.Abs(stops[^1].At - stops[^2].At - interval) < 0.002) stops.RemoveAt(stops.Count - 1);
        return (interval, stops);
    }

    /// <summary>
    /// Returns whether every character of the document's text, headers, footers, notes and text boxes has a WordPerfect 6 code.
    /// The writer puts a question mark for one that has none.
    /// </summary>
    public static bool CanWriteText(WpDocument doc)
    {
        static bool Has(int cp) => cp is ' ' or 0xA0 or '\n' or HeaderFooter.PageNumber or (> 0x20 and <= 0x7F) || Wp6Charsets.FromUnicode(cp) is not null;
        static bool All(string? text) => text is null || AllOf(text.EnumerateRunes().Select(r => r.Value).ToArray());
        static bool AllOf(int[] points)
        {
            for (var i = 0; i < points.Length; i++)
            {
                if (Wp6Charsets.MatchSequence(points.AsSpan(i), out _, out _) is > 0 and var said) i += said - 1;
                else if (!Has(points[i])) return false;
            }

            return true;
        }

        if (!AllOf(doc.Slice(0, doc.Count).Select(e => e.Kind == CodeKind.Char ? e.Value : ' ').ToArray())) return false;
        for (var i = 0; i < doc.Count; i++)
        {
            var e = doc[i];
            if (e.Kind == CodeKind.Footnote && e.Data is string or NoteData { Raw: null } && !All(e.NoteText)) return false;
            if (e.Data is TextBoxData box && !Keeps(doc, e) && !All(box.Text)) return false;
        }

        // Headers and footers read from a file and left alone are written back as they were.
        var page = doc.Page;
        return !page.HeaderFooterEdited && doc.Preserved is not null
               || All(page.Header?.Text) && All(page.HeaderB?.Text) && All(page.Footer?.Text) && All(page.FooterB?.Text);
    }

    // A new tab has no position of its own: all ones tells a reader to use the tab set.
    private static void WriteTab(MemoryStream o, byte sub) => Group(o, TabGroupId, sub, 0, [], [], [0xFF, 0xFF]);

    // The widths of n columns and the n - 1 gaps between them, in inches, from a column definition's entries (width, gap,
    // width...), each fixed or a share of what the fixed ones leave; null when the columns are all as wide as each other.
    private static (double[] Widths, double[] Gaps)? UnequalColumns(byte[] d, int at, int n, double textWidth)
    {
        var count = 2 * n - 1;
        if (at + 3 * count > d.Length) return null;
        bool Fixed(int k) => (d[at + 3 * k] & 1) != 0;
        int Value(int k) => d[at + 3 * k + 1] | d[at + 3 * k + 2] << 8;
        var rest = textWidth - Enumerable.Range(0, count).Where(Fixed).Sum(k => Value(k) / 1200.0);
        var all = Enumerable.Range(0, count).Select(k => Fixed(k) ? Value(k) / 1200.0 : Math.Max(0, rest) * Value(k) / 65536.0).ToArray();
        var widths = all.Where((_, k) => k % 2 == 0).ToArray();
        if (widths.Min() < 0.25 || widths.Max() - widths.Min() < 0.05) return null;
        var gaps = all.Where((_, k) => k % 2 == 1).ToArray();
        var fit = Math.Min(1, textWidth / (widths.Sum() + gaps.Sum()));
        return ([.. widths.Select(w => w * fit)], [.. gaps.Select(w => w * fit)]);
    }

    // Define Text Columns: type, line spacing in the definition (1.0), the count, then a width for each column and gap.
    private static void WriteColumns(MemoryStream o, PageSetup page, int columns, ColumnSettings? own = null)
    {
        var n = Math.Clamp(columns, 1, 6);
        var gap = (int)Math.Clamp(Math.Round(page.ColumnGap * 1200), 0, 6000);
        var text = (int)Math.Clamp(Math.Round(page.TextWidth * 1200), 1200, 60000);
        var each = Math.Max(1, (text - gap * (n - 1)) / n);
        static int Units(double inches) => (int)Math.Clamp(Math.Round(inches * 1200), 0, 60000);
        if (own?.Widths.Count != n || own.Gaps.Count != n - 1) own = null;
        var nd = new List<byte> { (byte)(own?.Parallel == true ? 2 : 0) };
        nd.AddRange(BitConverter.GetBytes(0x00010000u));
        nd.Add((byte)n);
        for (var k = 0; k < 2 * n - 1; k++)
        {
            nd.Add(1);   // a fixed width
            nd.AddRange(BitConverter.GetBytes((ushort)(own is not null ? Units(k % 2 == 0 ? own.Widths[k / 2] : own.Gaps[k / 2]) : k % 2 == 0 ? each : gap)));
        }

        Group(o, ColumnGroupId, 0x02, 0, [], nd.ToArray());
    }

    // Writes the new characters from i on that only one WordPerfect character can say (some Tibetan and accented letters),
    // and returns how many they were; 0 when there are none there.
    private static int WriteGroup(MemoryStream o, List<Element> items, int i)
    {
        if (!New(items[i]) || items[i].Value <= 0x20) return 0;
        Span<int> run = stackalloc int[Wp6Charsets.LongestSequence];
        var n = 0;
        while (n < run.Length && i + n < items.Count && New(items[i + n])) { run[n] = items[i + n].Value; n++; }
        var said = Wp6Charsets.MatchSequence(run[..n], out var character, out var set);
        if (said > 0) o.Write([ExtendedGroup, character, set, ExtendedGroup]);
        return said;

        static bool New(in Element e) => e.IsChar && e.Original is null;
    }

    // Writes text that has no codes of its own, a line feed as a hard return.
    private static void WriteText(MemoryStream o, string text)
    {
        var points = text.EnumerateRunes().Select(r => r.Value).ToArray();
        for (var i = 0; i < points.Length; i++)
        {
            if (points[i] == '\n') o.WriteByte(0xCC);
            else if (Wp6Charsets.MatchSequence(points.AsSpan(i), out var character, out var set) is > 0 and var said)
            {
                o.Write([ExtendedGroup, character, set, ExtendedGroup]);
                i += said - 1;
            }
            else WriteChar(o, points[i]);
        }
    }

    private static void WriteChar(MemoryStream o, int cp)
    {
        if (cp == ' ') o.WriteByte(0x80);
        else if (cp == 0xA0) o.WriteByte(0x81);
        else if (cp == 0xAD) o.WriteByte(SoftHyphenByte);
        else if (cp is > 0x20 and <= 0x7F) o.WriteByte((byte)cp);
        else if (Wp6Charsets.FromUnicode(cp) is { } ext) o.Write([ExtendedGroup, ext.Character, ext.Set, ExtendedGroup]);
        else o.WriteByte((byte)'?');
    }

    private static void Group(MemoryStream o, byte id, byte sub, byte flags, ushort[] prefixIds, byte[] nonDeletable, byte[]? deletable = null)
    {
        var body = new List<byte> { sub, 0, 0, flags };
        if ((flags & 0x80) != 0)
        {
            body.Add((byte)prefixIds.Length);
            foreach (var pid in prefixIds) { body.Add((byte)pid); body.Add((byte)(pid >> 8)); }
        }

        body.Add((byte)nonDeletable.Length);
        body.Add((byte)(nonDeletable.Length >> 8));
        body.AddRange(nonDeletable);
        if (deletable is not null) body.AddRange(deletable);
        var size = body.Count + 4;   // the ID in front, and the trailing size and ID
        body[1] = (byte)size;
        body[2] = (byte)(size >> 8);
        body.Add((byte)size);
        body.Add((byte)(size >> 8));
        body.Add(id);
        o.WriteByte(id);
        o.Write(body.ToArray());
    }
}
