// Ported from libwpd (src/lib/WP3TablesGroup.h, WP3TablesGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2005 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP3TablesGroup : WP3VariableLengthGroup
{
    internal byte m_tableMode;
    internal uint m_offsetFromLeftEdge;
    internal uint m_topGutterSpacing;
    internal uint m_leftGutterSpacing;
    internal uint m_bottomGutterSpacing;
    internal uint m_rightGutterSpacing;
    internal byte m_numColumns;
    internal List<byte> m_columnMode = new();
    internal List<byte> m_numberFormat = new();
    internal List<uint> m_columnWidth = new();
    internal List<uint> m_rightOffsetForDecimalAlign = new();
    internal ushort m_colSpan;
    internal ushort m_rowSpan;
    internal RgbsColor m_cellFillColor = new();
    internal WP3TablesGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_tableMode = 0;
        m_offsetFromLeftEdge = 0;
        m_topGutterSpacing = 0;
        m_leftGutterSpacing = 0;
        m_bottomGutterSpacing = 0;
        m_rightGutterSpacing = 0;
        m_numColumns = 0;
        m_columnMode = new List<byte>(new byte[32]);
        m_numberFormat = new List<byte>(new byte[32]);
        m_columnWidth = new List<uint>(new uint[32]);
        m_rightOffsetForDecimalAlign = new List<uint>(new uint[32]);
        m_colSpan = 0;
        m_rowSpan = 0;
        m_cellFillColor = new RgbsColor((ushort)0xff, (ushort)0xff, (ushort)0xff);
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        byte i;
        int startPosition = 0;
        switch (getSubGroup())
        {
        case WP3_TABLES_GROUP_TABLE_FUNCTION:
            startPosition = (int)(input.Tell());
            input.Seek(71, RvngSeek.Current);
            m_tableMode = Wpx.U8(input, encryption);
            m_offsetFromLeftEdge = Wpx.U32(input, encryption, true);
            m_topGutterSpacing = Wpx.U32(input, encryption, true);
            m_leftGutterSpacing = Wpx.U32(input, encryption, true);
            m_bottomGutterSpacing = Wpx.U32(input, encryption, true);
            m_rightGutterSpacing = Wpx.U32(input, encryption, true);
            input.Seek(3, RvngSeek.Current);
            m_numColumns = Wpx.U8(input, encryption);
            if ((m_numColumns > 32) || ((input.Tell() - startPosition + m_numColumns*10) > (getSize() - 4)))
                throw new WpdFileException();
            for (i=0; i<m_numColumns; i++)
            {
                if (input.IsEnd)
                    throw new WpdFileException();
                m_columnMode[i] = Wpx.U8(input, encryption);
                m_numberFormat[i] = Wpx.U8(input, encryption);
                m_columnWidth[i] = Wpx.U32(input, encryption, true);
                m_rightOffsetForDecimalAlign[i] = Wpx.U32(input, encryption, true);
            }
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_SPAN:
            m_colSpan = Wpx.U16(input, encryption, true);
            m_rowSpan = Wpx.U16(input, encryption, true);
            m_colSpan++;
            m_rowSpan++;
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_TOP_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_LEFT_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_BOTTOM_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_RIGHT_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_TOP_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_LEFT_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_BOTTOM_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_RIGHT_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_FILL_COLOR_PATTERN:
        {
            ushort tmpRed = Wpx.U16(input, encryption, true);
            ushort tmpGreen = Wpx.U16(input, encryption, true);
            ushort tmpBlue = Wpx.U16(input, encryption, true);
            m_cellFillColor = new RgbsColor(tmpRed, tmpGreen, tmpBlue);
        }
        break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_VERTICAL_ALIGNMENT:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_MODE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_ROW_MODE:
            break;
        default:
            break;
        }
    }
    internal override void parse(WP3Listener listener)
    {
        byte i;
        switch (getSubGroup())
        {
        case WP3_TABLES_GROUP_TABLE_FUNCTION:
            listener.defineTable(m_tableMode, Wpx.FixedPointToWpUs(m_offsetFromLeftEdge));
            for (i=0; i<m_numColumns && i < 32; i++)
                listener.addTableColumnDefinition(Wpx.FixedPointToWpUs(m_columnWidth[i]), Wpx.FixedPointToWpUs(m_leftGutterSpacing),
                                                   Wpx.FixedPointToWpUs(m_rightGutterSpacing), 0, (byte)WpxTabAlignment.Left);
            listener.startTable();
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_SPAN:
            listener.setTableCellSpan(m_colSpan, m_rowSpan);
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_TOP_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_LEFT_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_BOTTOM_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_RIGHT_LINE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_TOP_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_LEFT_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_BOTTOM_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_RIGHT_LINE_COLOR:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_FILL_COLOR_PATTERN:
            listener.setTableCellFillColor(m_cellFillColor);
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_VERTICAL_ALIGNMENT:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_CELL_MODE:
            break;
        case WP3_TABLES_GROUP_SET_TABLE_ROW_MODE:
            break;
        default:
            break;
        }
    }
}

