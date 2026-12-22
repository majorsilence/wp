// Ported from libwpd (src/lib/WP6FontDescriptorPacket.h, WP6FontDescriptorPacket.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// First pass produced by a script, then fixed by hand.
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

#nullable disable
#pragma warning disable
using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using static Majorsilence.Wpd.Defs;
using static Majorsilence.Wpd.Cxx;

namespace Majorsilence.Wpd;


internal class WP6FontDescriptorPacket : WP6PrefixDataPacket
{
    internal ushort m_characterWidth;
    internal ushort m_ascenderHeight;
    internal ushort m_xHeight;
    internal ushort m_descenderHeight;
    internal ushort m_italicsAdjust;
    internal byte m_primaryFamilyId;
    internal byte m_primaryFamilyMemberId;
    internal byte m_scriptingSystem;
    internal byte m_primaryCharacterSet;
    internal byte m_width;
    internal byte m_weight;
    internal byte m_attributes;
    internal byte m_generalCharacteristics;
    internal byte m_classification;
    internal byte m_fill;
    internal byte m_fontType;
    internal byte m_fontSourceFileType;
    internal ushort m_fontNameLength;
    internal string m_fontName = "";
    internal string getFontName()
    {
        return m_fontName;
    }
    internal WP6FontDescriptorPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_characterWidth = 0;
        m_ascenderHeight = 0;
        m_xHeight = 0;
        m_descenderHeight = 0;
        m_italicsAdjust = 0;
        m_primaryFamilyId = 0;
        m_primaryFamilyMemberId = 0;
        m_scriptingSystem = 0;
        m_primaryCharacterSet = 0;
        m_width = 0;
        m_weight = 0;
        m_attributes = 0;
        m_generalCharacteristics = 0;
        m_classification = 0;
        m_fill = 0;
        m_fontType = 0;
        m_fontSourceFileType = 0;
        m_fontNameLength = 0;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_characterWidth = Wpx.U16(input, encryption);
        m_ascenderHeight = Wpx.U16(input, encryption);
        m_xHeight = Wpx.U16(input, encryption);
        m_descenderHeight = Wpx.U16(input, encryption);
        m_italicsAdjust = Wpx.U16(input, encryption);

        m_primaryFamilyMemberId = Wpx.U8(input, encryption);
        m_primaryFamilyId = Wpx.U8(input, encryption);
        m_scriptingSystem = Wpx.U8(input, encryption);
        m_primaryCharacterSet = Wpx.U8(input, encryption);
        m_width = Wpx.U8(input, encryption);
        m_weight = Wpx.U8(input, encryption);
        m_attributes = Wpx.U8(input, encryption);
        m_generalCharacteristics = Wpx.U8(input, encryption);
        m_classification = Wpx.U8(input, encryption);
        m_fill = Wpx.U8(input, encryption);
        m_fontType = Wpx.U8(input, encryption);
        m_fontSourceFileType = Wpx.U8(input, encryption);

        m_fontNameLength = Wpx.U16(input, encryption);

        _readFontName(input, encryption);
    }
    // std::string find-and-replace with nothing, searching again from the start each time
    private static string RemoveAll(string value, string part)
    {
        int pos;
        while (value.Length != 0 && (pos = value.IndexOf(part, StringComparison.Ordinal)) >= 0)
            value = value.Remove(pos, part.Length);
        return value;
    }
    internal void _readFontName(IRvngInputStream input, WpdEncryption encryption)
    {
        if (m_fontNameLength > (ushort.MaxValue / 2))
            m_fontNameLength = (ushort.MaxValue / 2);
        if (m_fontNameLength != 0)
        {
            for (ushort i=0; i<(m_fontNameLength/2); i++)
            {
                ushort charWord = Wpx.U16(input, encryption);
                var characterSet = (byte)((charWord >> 8) & 0x00FF);
                var character = (byte)(charWord & 0xFF);

                if (character == 0x00 && characterSet == 0x00)
                    break;

                int len = WpdCharMaps.ExtendedCharacterWP6ToUCS4(character, characterSet, out var chars);

                for (int j = 0; j < len; j++)
                    Wpx.AppendUcs4(ref m_fontName, chars[j]);
            }


            var stringValue = m_fontName;
            foreach (var k in FONT_WEIGHT_STRINGS)
                stringValue = RemoveAll(stringValue, k);
            stringValue = RemoveAll(stringValue, USELESS_WP_POSTFIX);
            while (stringValue.Contains("  ", StringComparison.Ordinal))
                stringValue = stringValue.Replace("  ", " ", StringComparison.Ordinal);
            while (stringValue.EndsWith(' '))
                stringValue = stringValue[..^1];
            while (stringValue.EndsWith('-'))
                stringValue = stringValue[..^1];
            m_fontName = stringValue;

        }
    }
    internal static readonly string[] FONT_WEIGHT_STRINGS = { "Bold", "bold", "Demi", "demi", "Extended", "extended",
                                        "Extra", "extra", "Headline", "headline", "Light", "light",
                                        "Medium", "medium", "Normal", "normal", "Regular", "regular",
                                        "Standaard", "standaard", "Standard", "standard"
                                     };
    internal const string USELESS_WP_POSTFIX = "-WP";
}

