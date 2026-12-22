// Ported from libwpd (src/lib/WP6EOLGroup.h, WP6EOLGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2002-2003 William Lachance (wrlach@gmail.com)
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


internal class WP6EOLGroup : WP6VariableLengthGroup
{
    internal byte m_colSpan;
    internal byte m_rowSpan;
    internal bool m_boundFromAbove;
    internal bool m_useCellAttributes;
    internal bool m_useCellJustification;
    internal bool m_ignoreInCalculations;
    internal bool m_cellIsLocked;
    internal uint m_cellAttributes;
    internal byte m_cellJustification;
    internal WpxVerticalAlignment m_cellVerticalAlign;
    internal RgbsColor m_cellFgColor;
    internal RgbsColor m_cellBgColor;
    internal RgbsColor m_cellBorderColor;
    internal byte m_cellBorders;
    internal bool m_isHeaderRow;
    internal bool m_isMinimumHeight;
    internal ushort m_rowHeight;
    internal bool m_isDontEndAParagraphStyleForThisHardReturn;
    internal WP6EOLGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_colSpan = 1;
        m_rowSpan = 1;
        m_boundFromAbove = false;
        m_useCellAttributes = false;
        m_useCellJustification = false;
        m_ignoreInCalculations = false;
        m_cellIsLocked = false;
        m_cellAttributes = 0;
        m_cellJustification = 0;
        m_cellVerticalAlign = WpxVerticalAlignment.Top;
        m_cellBorderColor = new RgbsColor(0x00,0x00,0x00,0x64);
        m_cellBorders = 0x00;
        m_isHeaderRow = false;
        m_isMinimumHeight = true;
        m_rowHeight = 0;
        m_isDontEndAParagraphStyleForThisHardReturn = false;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        int startPosition = (int)(input.Tell());
        ushort sizeDeletableSubFunctionData = Wpx.U16(input, encryption);

        if ((int)sizeDeletableSubFunctionData > (int)getSizeNonDeletable())
        {

            throw new WpdFileException();
        }

        input.Seek(sizeDeletableSubFunctionData, RvngSeek.Current);
        while ((int)input.Tell() < (int)(startPosition + getSizeNonDeletable()))
        {
            byte @byte;
            ushort numBytesToSkip = 0;
            @byte = Wpx.U8(input, encryption);
            int startPosition2 = (int)(input.Tell());
            switch (@byte)
            {
            case WP6_EOL_GROUP_ROW_INFORMATION:

                numBytesToSkip = WP6_EOL_GROUP_ROW_INFORMATION_SIZE;
                byte rowFlags;
                rowFlags = Wpx.U8(input, encryption);
                if ((rowFlags & 0x04) == 0x04)
                    m_isHeaderRow = true;
                if ((rowFlags & 0x02) == 0x02)
                {
                    if ((rowFlags & 0x10) == 0x10)
                        m_isMinimumHeight = true;
                    else
                        m_isMinimumHeight = false;
                    m_rowHeight = Wpx.U16(input, encryption);
                }
                else
                {
                    m_isMinimumHeight = true;
                    m_rowHeight = 0x0000;
                }
                break;
            case WP6_EOL_GROUP_CELL_FORMULA:
                ushort embeddedSubGroupSize;
                embeddedSubGroupSize = Wpx.U16(input, encryption);

                numBytesToSkip = embeddedSubGroupSize;
                break;
            case WP6_EOL_GROUP_TOP_GUTTER_SPACING:

                numBytesToSkip = WP6_EOL_GROUP_TOP_GUTTER_SPACING_SIZE;
                break;
            case WP6_EOL_GROUP_BOTTOM_GUTTER_SPACING:

                numBytesToSkip = WP6_EOL_GROUP_BOTTOM_GUTTER_SPACING_SIZE;
                break;
            case WP6_EOL_GROUP_CELL_INFORMATION:

                numBytesToSkip = WP6_EOL_GROUP_CELL_INFORMATION_SIZE;
                byte cellFlag, tmpCellVerticalAlign;
                ushort attributeWord1, attributeWord2;
                cellFlag = Wpx.U8(input, encryption);
                if ((cellFlag & 0x01) == 0x01)
                    m_useCellAttributes = true;
                if ((cellFlag & 0x02) == 0x02)
                    m_useCellJustification = true;
                if ((cellFlag & 0x40) == 0x40)
                    m_ignoreInCalculations = true;
                if ((cellFlag & 0x80) == 0x80)
                    m_cellIsLocked = true;
                m_cellJustification = ((byte)(Wpx.U8(input, encryption) & 0x07));
                tmpCellVerticalAlign = Wpx.U8(input, encryption);
                switch (tmpCellVerticalAlign & 0x03)
                {
                case 0x00:
                    m_cellVerticalAlign = WpxVerticalAlignment.Top;
                    break;
                case 0x01:
                    m_cellVerticalAlign = WpxVerticalAlignment.Middle;
                    break;
                case 0x02:
                    m_cellVerticalAlign = WpxVerticalAlignment.Bottom;
                    break;
                case 0x03:
                    m_cellVerticalAlign = WpxVerticalAlignment.Full;
                    break;
                default:
                    break;
                }
                attributeWord1 = Wpx.U16(input, encryption);
                attributeWord2 = Wpx.U16(input, encryption);
                m_cellAttributes = (uint)(((attributeWord2 & 0x03) << 16) + attributeWord1);
                break;
            case WP6_EOL_GROUP_CELL_SPANNING_INFORMATION:

                numBytesToSkip = WP6_EOL_GROUP_CELL_SPANNING_INFORMATION_SIZE;
                m_colSpan = Wpx.U8(input, encryption);
                m_rowSpan = Wpx.U8(input, encryption);

                if (m_colSpan >= 128)
                    m_boundFromAbove = true;
                break;
            case WP6_EOL_GROUP_CELL_FILL_COLORS:

                numBytesToSkip = WP6_EOL_GROUP_CELL_FILL_COLORS_SIZE;
                byte fR, fG, fB, fS;
                byte bR, bG, bB, bS;

                fR = Wpx.U8(input, encryption);
                fG = Wpx.U8(input, encryption);
                fB = Wpx.U8(input, encryption);
                fS = Wpx.U8(input, encryption);
                bR = Wpx.U8(input, encryption);
                bG = Wpx.U8(input, encryption);
                bB = Wpx.U8(input, encryption);
                bS = Wpx.U8(input, encryption);

                m_cellFgColor = new RgbsColor(fR,fG,fB,fS);
                m_cellBgColor = new RgbsColor(bR,bG,bB,bS);

                break;
            case WP6_EOL_GROUP_CELL_LINE_COLOR:

                numBytesToSkip = WP6_EOL_GROUP_CELL_LINE_COLOR_SIZE;

                m_cellBorderColor.m_r = Wpx.U8(input, encryption);
                m_cellBorderColor.m_g = Wpx.U8(input, encryption);
                m_cellBorderColor.m_b = Wpx.U8(input, encryption);
                m_cellBorderColor.m_s = Wpx.U8(input, encryption);


                break;
            case WP6_EOL_GROUP_CELL_NUMBER_TYPE:

                numBytesToSkip = WP6_EOL_GROUP_CELL_NUMBER_TYPE_SIZE;
                break;
            case WP6_EOL_GROUP_CELL_FLOATING_POINT_NUMBER:

                numBytesToSkip = WP6_EOL_GROUP_CELL_FLOATING_POINT_NUMBER_SIZE;
                break;
            case WP6_EOL_GROUP_CELL_PREFIX_FLAG:

                numBytesToSkip = WP6_EOL_GROUP_CELL_PREFIX_FLAG_SIZE;
                m_cellBorders = Wpx.U8(input, encryption);
                break;
            case WP6_EOL_GROUP_CELL_RECALCULATION_ERROR_NUMBER:

                numBytesToSkip = WP6_EOL_GROUP_CELL_RECALCULATION_ERROR_NUMBER_SIZE;
                break;
            case WP6_EOL_GROUP_DONT_END_A_PARAGRAPH_STYLE_FOR_THIS_HARD_RETURN:

                numBytesToSkip = WP6_EOL_GROUP_DONT_END_A_PARAGRAPH_STYLE_FOR_THIS_HARD_RETURN_SIZE;
                m_isDontEndAParagraphStyleForThisHardReturn = true;
                break;
            case 0x8e:
            case 0x8f:

                numBytesToSkip = Wpx.U16(input, encryption);

                break;
            default:


                throw new WpdFileException();
            }

            if (startPosition2 + numBytesToSkip - 1 - input.Tell() < 0)
                throw new WpdFileException();
            input.Seek((startPosition2 + numBytesToSkip - 1), RvngSeek.Set);
        }
    }
    internal override void parse(WP6Listener listener)
    {
         RgbsColor cellFgColor = m_cellFgColor;
         RgbsColor cellBgColor = m_cellBgColor;
         RgbsColor cellBorderColor = m_cellBorderColor;

        if (cellFgColor == null && cellBgColor == null)
        {
            for (int i=0; i<getNumPrefixIDs(); i++)
            {
                if (listener.getPrefixDataPacket(getPrefixIDs()[i]) is WP6FillStylePacket fsPacket)
                {

                    cellFgColor = fsPacket.getFgColor();
                    cellBgColor = fsPacket.getBgColor();
                }
            }
        }


        switch (getSubGroup())
        {
        case 0:
            break;
        case WP6_EOL_GROUP_SOFT_EOL:
        case WP6_EOL_GROUP_SOFT_EOC:
        case WP6_EOL_GROUP_SOFT_EOC_AT_EOP:
            listener.insertCharacter((uint) ' ');
            break;
        case WP6_EOL_GROUP_DELETABLE_HARD_EOL:
        case WP6_EOL_GROUP_DELETABLE_HARD_EOL_AT_EOC:
        case WP6_EOL_GROUP_DELETABLE_HARD_EOL_AT_EOP:
        case WP6_EOL_GROUP_DELETABLE_HARD_EOP:
        case WP6_EOL_GROUP_HARD_EOL:
        case WP6_EOL_GROUP_HARD_EOL_AT_EOC:
        case WP6_EOL_GROUP_HARD_EOL_AT_EOP:
            listener.insertEOL();
            break;
        case WP6_EOL_GROUP_DELETABLE_SOFT_EOL:
            if (m_isDontEndAParagraphStyleForThisHardReturn)
                listener.handleLineBreak();
            break;
        case WP6_EOL_GROUP_HARD_EOC:
        case WP6_EOL_GROUP_HARD_EOC_AT_EOP:
        case WP6_EOL_GROUP_DELETABLE_HARD_EOC:
        case WP6_EOL_GROUP_DELETABLE_HARD_EOC_AT_EOP:
            listener.insertBreak(WPX_COLUMN_BREAK);
            break;
        case WP6_EOL_GROUP_HARD_EOP:
            listener.insertBreak(WPX_PAGE_BREAK);
            break;
        case WP6_EOL_GROUP_TABLE_CELL:

            if (!m_boundFromAbove)
            {
                listener.insertCell(m_colSpan, m_rowSpan, m_cellBorders, cellFgColor, cellBgColor,
                                     cellBorderColor, m_cellVerticalAlign, m_useCellAttributes, m_cellAttributes);
                if (m_useCellJustification)
                    listener.justificationChange(m_cellJustification);
            }
            break;
        case WP6_EOL_GROUP_TABLE_ROW_AND_CELL:
        case WP6_EOL_GROUP_TABLE_ROW_AT_EOC:
        case WP6_EOL_GROUP_TABLE_ROW_AT_EOP:
        case WP6_EOL_GROUP_TABLE_ROW_AT_HARD_EOC:
        case WP6_EOL_GROUP_TABLE_ROW_AT_HARD_EOC_AT_HARD_EOP:
        case WP6_EOL_GROUP_TABLE_ROW_AT_HARD_EOP:


            listener.insertRow(m_rowHeight, m_isMinimumHeight, m_isHeaderRow);

            if (!m_boundFromAbove)
            {
                listener.insertCell(m_colSpan, m_rowSpan, m_cellBorders, cellFgColor, cellBgColor,
                                     cellBorderColor, m_cellVerticalAlign, m_useCellAttributes, m_cellAttributes);
                if (m_useCellJustification)
                    listener.justificationChange(m_cellJustification);
            }
            break;
        case WP6_EOL_GROUP_TABLE_OFF:
        case WP6_EOL_GROUP_TABLE_OFF_AT_EOC:
        case WP6_EOL_GROUP_TABLE_OFF_AT_EOC_AT_EOP:
            listener.endTable();
            break;


        default:
            break;
        }


        switch (getSubGroup())
        {
        case WP6_EOL_GROUP_HARD_EOL_AT_EOP:
        case WP6_EOL_GROUP_TABLE_ROW_AT_EOP:
        case WP6_EOL_GROUP_TABLE_ROW_AT_HARD_EOC_AT_HARD_EOP:
        case WP6_EOL_GROUP_TABLE_ROW_AT_HARD_EOP:
        case WP6_EOL_GROUP_TABLE_OFF_AT_EOC_AT_EOP:
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        default:
            break;
        }
    }
}

