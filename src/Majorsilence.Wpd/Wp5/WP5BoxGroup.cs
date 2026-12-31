// Ported from libwpd (src/lib/WP5BoxGroup.h, WP5BoxGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2007 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP5BoxGroup : WP5VariableLengthGroup
{
    internal ushort m_boxNumber;
    internal byte m_positionAndType;
    internal byte m_alignment;
    internal ushort m_width;
    internal ushort m_height;
    internal ushort m_x;
    internal ushort m_y;
    internal byte m_boxType;
    internal ushort m_graphicsOffset;
    internal RvngBinaryData m_data;
    private string m_equation;
    internal WP5BoxGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_boxNumber = 0;
        m_positionAndType = 0;
        m_alignment = 0;
        m_width = 0;
        m_height = 0;
        m_x = 0;
        m_y = 0;
        m_boxType = 0;
        m_graphicsOffset = 0;
        m_data = null;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP5_TOP_BOX_GROUP_FIGURE:
            m_boxNumber = Wpx.U16(input, encryption);
            m_positionAndType = Wpx.U8(input, encryption);
            m_alignment = Wpx.U8(input, encryption);
            m_width = Wpx.U16(input, encryption);
            m_height = Wpx.U16(input, encryption);
            m_x = Wpx.U16(input, encryption);
            m_y = Wpx.U16(input, encryption);
            input.Seek(36, RvngSeek.Current);
            m_boxType = Wpx.U8(input, encryption);
            if (m_boxType == 0x80)
            {
                input.Seek(60, RvngSeek.Current);
                m_graphicsOffset = Wpx.U16(input, encryption);
            }
            break;
        case WP5_TOP_BOX_GROUP_TABLE:
        case WP5_TOP_BOX_GROUP_TEXT_BOX:
        case WP5_TOP_BOX_GROUP_USER_DEFINED_BOX:
            break;
        case WP5_TOP_BOX_GROUP_EQUATION:
            m_equation = ReadEquation(input, encryption);
            break;
        case WP5_TOP_BOX_GROUP_HORIZONTAL_LINE:
            break;
        case WP5_TOP_BOX_GROUP_VERTICAL_LINE:
            break;
        default:
            break;
        }
    }

    // Not in libwpd. The box's text is a code of its own inside this one: 0xDF, 0, length, six bytes, the text's length
    // and the text, in WordPerfect's equation language with the document's codes for characters.
    private string ReadEquation(IRvngInputStream input, WpdEncryption encryption)
    {
        var body = new byte[Math.Max(0, getSize() - 8)];
        for (var i = 0; i < body.Length && !input.IsEnd; i++) body[i] = Wpx.U8(input, encryption);
        var at = 90;
        while (at + 12 < body.Length && !(body[at] == 0xDF && body[at + 1] == 0)) at++;
        if (at + 12 >= body.Length) return null;
        var end = Math.Min(body.Length, at + 12 + (body[at + 10] | (body[at + 11] << 8)));
        var text = new System.Text.StringBuilder();
        for (var i = at + 12; i < end; i++)
        {
            int code = body[i];
            if (code == 0xC0 && i + 3 < end)
            {
                WpdCharMaps.ExtendedCharacterWP5ToUCS4(body[i + 1], body[i + 2], out var chars);
                foreach (var c in chars)
                    if (System.Text.Rune.IsValid((int)c)) text.Append(char.ConvertFromUtf32((int)c));
                i += 3;
            }
            else if (code is >= 0xC1 and < 0xD0) i += WP5FileStructure.WP5_FIXED_LENGTH_FUNCTION_GROUP_SIZE[code - 0xC0] - 1;
            else if (code >= 0xD0 && i + 3 < end) i += 3 + (body[i + 2] | (body[i + 3] << 8));
            else if (code is 0x0A or 0x0B or 0x0C or 0x0D) text.Append(' ');
            else if (code is 0xA9 or 0xAA) text.Append('-');
            else if (code is >= 0x20 and < 0x7F) text.Append((char)code);
        }

        return text.ToString();
    }

    internal override void parse(WP5Listener listener)
    {
        switch (getSubGroup())
        {
        case WP5_TOP_BOX_GROUP_FIGURE:
            if (m_boxType != 0x80)
                break;
            if (listener.getGeneralPacketData(8) != null)
                m_data = ((WP5GraphicsInformationPacket)listener.getGeneralPacketData(8)).getImage(m_graphicsOffset);
            if (m_data != null)
            {
                listener.boxOn(m_positionAndType, m_alignment, m_width, m_height, m_x, m_y);
                listener.insertGraphicsData(m_data);
                listener.boxOff();
            }
            break;

        case WP5_TOP_BOX_GROUP_TABLE:
        case WP5_TOP_BOX_GROUP_TEXT_BOX:
        case WP5_TOP_BOX_GROUP_USER_DEFINED_BOX:
            break;
        case WP5_TOP_BOX_GROUP_EQUATION:
            if (!string.IsNullOrWhiteSpace(m_equation)) listener.equation(m_equation);
            break;
        case WP5_TOP_BOX_GROUP_HORIZONTAL_LINE:
            break;
        case WP5_TOP_BOX_GROUP_VERTICAL_LINE:
            break;
        default:
            break;
        }
    }
}

