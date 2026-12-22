// Ported from libwpd (src/lib/libwpd_internal.h, libwpd_internal.cpp, WPXFileStructure.h), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002-2006 William Lachance, Marc Maurer, Fridrich Strba and other libwpd contributors.

using System.Globalization;
using System.Text;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

internal enum WpxNumberingType { Arabic, LowerCase, UpperCase, LowerCaseRoman, UpperCaseRoman }

internal enum WpxNoteType { Footnote, Endnote }

internal enum WpxHeaderFooterType { Header, Footer }

internal enum WpxHeaderFooterOccurrence { Odd, Even, All, Never }

internal enum WpxPageNumberPosition
{
    None = 0, TopLeft, TopCenter, TopRight, TopLeftAndRight, BottomLeft, BottomCenter, BottomRight, BottomLeftAndRight,
    TopInsideLeftAndRight, BottomInsideLeftAndRight,
}

internal enum WpxFormOrientation { Portrait, Landscape }

internal enum WpxTabAlignment { Left, Right, Center, Decimal, Bar }

internal enum WpxVerticalAlignment { Top, Middle, Bottom, Full }

internal enum WpxTextColumnType { Newspaper, NewspaperVerticalBalance, Parallel, ParallelProtect }

internal enum WpxSubDocumentType { None, HeaderFooter, Note, TextBox, CommentAnnotation }

internal sealed class RgbsColor
{
    public byte m_r, m_g, m_b, m_s;

    public RgbsColor() { }

    public RgbsColor(RgbsColor other) : this(other.m_r, other.m_g, other.m_b, other.m_s) { }

    public RgbsColor(byte r, byte g, byte b, byte s) { m_r = r; m_g = g; m_b = b; m_s = s; }

    /// <summary>From the double precision RGB colour WP3.x for Mac uses.</summary>
    public RgbsColor(ushort red, ushort green, ushort blue)
    {
        m_r = (byte)((red >> 8) & 0xFF);
        m_g = (byte)((green >> 8) & 0xFF);
        m_b = (byte)((blue >> 8) & 0xFF);
        m_s = 100;
    }

    public RgbsColor Copy() => (RgbsColor)MemberwiseClone();
}

internal struct WpxColumnDefinition
{
    public double m_width, m_leftGutter, m_rightGutter;
}

internal struct WpxColumnProperties
{
    public uint m_attributes;
    public byte m_alignment;
}

internal struct WpxTabStop
{
    public double m_position;
    public WpxTabAlignment m_alignment;
    public uint m_leaderCharacter;
    public byte m_leaderNumSpaces;
}

internal static class Wpx
{
    public const int NumWpusPerInch = 1200;
    public const int MaxSubdocumentParses = 2000;
    public const int MaxTabStops = 1000;
    public const int NumHeaderFooterTypes = 6;
    public const byte HeaderA = 0, HeaderB = 1, FooterA = 2, FooterB = 3, WatermarkA = 4, WatermarkB = 5;
    public const byte TableCellLeftBorderOff = 0x01, TableCellRightBorderOff = 0x02, TableCellTopBorderOff = 0x04, TableCellBottomBorderOff = 0x08;

    public static byte U8(IRvngInputStream i, WpdEncryption? e) => WpdIo.ReadU8(i, e);

    public static ushort U16(IRvngInputStream i, WpdEncryption? e, bool bigEndian = false) => WpdIo.ReadU16(i, e, bigEndian);

    public static short S16(IRvngInputStream i, WpdEncryption? e, bool bigEndian = false) => WpdIo.ReadS16(i, e, bigEndian);

    public static uint U32(IRvngInputStream i, WpdEncryption? e, bool bigEndian = false) => WpdIo.ReadU32(i, e, bigEndian);

    public static ulong RemainingLength(IRvngInputStream i) => WpdIo.GetRemainingLength(i);

    public static void AppendUcs4(ref string s, uint ucs4)
    {
        if (ucs4 is >= 0xD800 and <= 0xDFFF || ucs4 > 0x10FFFF) s += '\uFFFD';
        else s += char.ConvertFromUtf32((int)ucs4);
    }

    public static void AppendUcs4(StringBuilder s, uint ucs4)
    {
        if (ucs4 is >= 0xD800 and <= 0xDFFF || ucs4 > 0x10FFFF) s.Append('\uFFFD');
        else s.Append(char.ConvertFromUtf32((int)ucs4));
    }

    public static string ReadPascalString(IRvngInputStream input, WpdEncryption? encryption)
    {
        int length = U8(input, encryption);
        var s = new StringBuilder();
        for (var i = 0; i < length; i++)
        {
            ushort c = U8(input, encryption);
            if (c <= 0x7F) s.Append((char)c);
            else if (length > i++)
            {
                c = (ushort)((c << 8) | U8(input, encryption));
                var n = WpdCharMaps.AppleWorldScriptToUCS4(c, out var chars);
                for (var j = 0; j < n; j++) AppendUcs4(s, chars[j]);
            }
        }

        return s.ToString();
    }

    public static string ReadCString(IRvngInputStream input, WpdEncryption? encryption)
    {
        var s = new StringBuilder();
        byte c;
        while ((c = U8(input, encryption)) != 0) s.Append((char)c);
        return s.ToString();
    }

    /// <summary>Checks whether the byte just read starts a valid UTF-8 sequence and, if so, skips the sequence.</summary>
    public static bool IsValidUtf8(IRvngInputStream input, WpdEncryption? encryption)
    {
        input.Seek(-1, RvngSeek.Current);
        var start = input.Tell();
        var b = new byte[4];
        for (var i = 0; i < 4; i++) b[i] = U8(input, encryption);
        uint cp;
        int length;
        if ((b[0] & 0x80) == 0) { cp = (uint)(b[0] & 0x7F); length = 1; }
        else if ((b[0] & 0xE0) == 0xC0) { cp = (uint)(b[0] & 0x1F); length = 2; }
        else if ((b[0] & 0xF0) == 0xE0) { cp = (uint)(b[0] & 0x0F); length = 3; }
        else if ((b[0] & 0xF8) == 0xF0) { cp = (uint)(b[0] & 0x07); length = 4; }
        else { input.Seek(start + 1, RvngSeek.Set); return false; }
        for (var i = 1; i < length; i++)
        {
            if ((b[i] & 0xC0) != 0x80) { input.Seek(start + 1, RvngSeek.Set); return false; }
            cp = (cp << 6) | (uint)(b[i] & 0x3F);
        }

        if (cp > 0x10FFFF || cp is >= 0xD800 and <= 0xDFFF || (cp <= 0x7F && length != 1) || (cp is >= 0x80 and <= 0x7FF && length != 2)
            || (cp is >= 0x800 and <= 0xFFFF && length != 3) || (cp is >= 0x10000 and <= 0x1FFFFF && length != 4))
        {
            input.Seek(start + 1, RvngSeek.Set);
            return false;
        }

        input.Seek(start + length, RvngSeek.Set);
        return true;
    }

    public static ushort FixedPointToWpUs(uint fixedPoint)
    {
        var integer = (short)((fixedPoint & 0xFFFF0000) >> 16);
        var fraction = (fixedPoint & 0x0000FFFF) / (double)0xFFFF;
        return (ushort)Math.Round(((integer + fraction) * 50) / 3, MidpointRounding.ToEven);
    }

    public static double FixedPointToDouble(uint fixedPoint)
    {
        var integer = (short)((fixedPoint & 0xFFFF0000) >> 16);
        var fraction = (fixedPoint & 0x0000FFFF) / (double)0xFFFF;
        return integer + fraction;
    }

    public static double WpuToFontPointSize(ushort wpu) => Math.Round(wpu / 100.0 * 2.0, MidpointRounding.ToEven);

    public static int ExtractNumericValueFromRoman(char roman) => roman switch
    {
        'I' or 'i' => 1,
        'V' or 'v' => 5,
        'X' or 'x' => 10,
        _ => throw new WpdParseException(),
    };

    public static int ExtractDisplayReferenceNumberFromBuf(string buf, WpxNumberingType listType)
    {
        if (listType is WpxNumberingType.LowerCaseRoman or WpxNumberingType.UpperCaseRoman)
        {
            var sum = 0;
            var last = 0;
            foreach (var ch in buf)
            {
                var mark = ExtractNumericValueFromRoman(ch);
                if (last < mark) sum = mark - last;
                else sum += mark;
                last = mark;
            }

            return sum;
        }

        if (listType is WpxNumberingType.LowerCase or WpxNumberingType.UpperCase)
        {
            if (buf.Length == 0) throw new WpdParseException();
            var c = buf[0];
            if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z')) throw new WpdParseException();
            if (listType == WpxNumberingType.LowerCase) c = char.ToUpperInvariant(c);
            return c - 64;
        }

        if (listType == WpxNumberingType.Arabic)
        {
            // boost::spirit::qi::int_ : optional sign, then digits, stopping at the first other character
            var i = 0;
            var negative = false;
            if (i < buf.Length && buf[i] is '+' or '-') { negative = buf[i] == '-'; i++; }
            var start = i;
            long value = 0;
            while (i < buf.Length && buf[i] is >= '0' and <= '9')
            {
                value = value * 10 + (buf[i] - '0');
                if (value > int.MaxValue + 1L) return 0;
                i++;
            }

            if (i == start) return 0;
            if (negative) value = -value;
            return value is > int.MaxValue or < int.MinValue ? 0 : (int)value;
        }

        return 1;
    }

    public static WpxNumberingType ExtractNumberingTypeFromBuf(string buf, WpxNumberingType putative)
    {
        var roman = putative is WpxNumberingType.LowerCaseRoman or WpxNumberingType.UpperCaseRoman;
        foreach (var c in buf)
        {
            if (c is 'I' or 'V' or 'X' && roman) return WpxNumberingType.UpperCaseRoman;
            if (c is 'i' or 'v' or 'x' && roman) return WpxNumberingType.LowerCaseRoman;
            if (c is >= 'A' and <= 'Z') return WpxNumberingType.UpperCase;
            if (c is >= 'a' and <= 'z') return WpxNumberingType.LowerCase;
        }

        return WpxNumberingType.Arabic;
    }

    public static string NumberingTypeToString(WpxNumberingType t) => t switch
    {
        WpxNumberingType.LowerCase => "a",
        WpxNumberingType.UpperCase => "A",
        WpxNumberingType.LowerCaseRoman => "i",
        WpxNumberingType.UpperCaseRoman => "I",
        _ => "1",
    };

    public static string DoubleToString(double value)
        => value is < 0.0001 and > -0.0001 ? "0.0000" : value.ToString("F4", CultureInfo.InvariantCulture);
}
