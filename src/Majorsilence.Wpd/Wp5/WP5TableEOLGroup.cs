// Ported from libwpd (src/lib/WP5TableEOLGroup.h, WP5TableEOLGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2004 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP5TableEOLGroup : WP5VariableLengthGroup
{
    internal byte m_cellVerticalAlignment;
    internal bool m_useCellAttributes;
    internal bool m_useCellJustification;
    internal byte m_columnNumber;
    internal byte m_colSpan;
    internal byte m_rowSpan;
    internal bool m_spannedFromAbove;
    internal ushort m_cellAttributes;
    internal byte m_cellJustification;
    internal WP5TableEOLGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_cellVerticalAlignment = 0;
        m_useCellAttributes = false;
        m_useCellJustification = false;
        m_columnNumber = 0;
        m_colSpan = 0;
        m_rowSpan = 0;
        m_spannedFromAbove = false;
        m_cellAttributes = 0;
        m_cellJustification = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        byte tmpFlags, tmpColumnSpanning;
        switch (getSubGroup())
        {
        case WP5_TABLE_EOL_GROUP_BEGINNING_OF_COLUMN_AT_EOL:
            tmpFlags = Wpx.U8(input, encryption);
            if ((tmpFlags & 0x01) == 0x01)
                m_useCellJustification = true;
            if ((tmpFlags & 0x02) == 0x02)
                m_useCellAttributes = true;
            m_cellVerticalAlignment = (byte)((tmpFlags & 0x0C) >> 2);
            m_columnNumber = Wpx.U8(input, encryption);
            tmpColumnSpanning = Wpx.U8(input, encryption);
            m_colSpan = (byte)(tmpColumnSpanning & 0x7F);
            if ((tmpColumnSpanning & 0x80) == 0x80)
                m_spannedFromAbove = true;
            m_rowSpan = Wpx.U8(input, encryption);
            input.Seek(4, RvngSeek.Current);
            m_cellAttributes = Wpx.U16(input, encryption);
            m_cellJustification = Wpx.U8(input, encryption);
            break;
        case WP5_TABLE_EOL_GROUP_BEGINNING_OF_ROW_AT_EOL:
            break;
        case WP5_TABLE_EOL_GROUP_TABLE_OFF_AT_EOL:
            break;
        default:
            break;
        }
    }
    internal override void parse(WP5Listener listener)
    {
        switch (getSubGroup())
        {
        case WP5_TABLE_EOL_GROUP_BEGINNING_OF_COLUMN_AT_EOL:
            if (!m_spannedFromAbove)
            {
                RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
                listener.insertCell(m_colSpan, m_rowSpan, 0x00, null, null, tmpCellBorderColor,
                                     WpxVerticalAlignment.Top, m_useCellAttributes, m_cellAttributes);
            }
            break;
        case WP5_TABLE_EOL_GROUP_BEGINNING_OF_ROW_AT_EOL:
            listener.insertRow(0, true, false);
            break;
        case WP5_TABLE_EOL_GROUP_TABLE_OFF_AT_EOL:
            listener.endTable();
            break;
        default:
            break;
        }
    }
}

