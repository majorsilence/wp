// Ported from libwpd (src/lib/WP3WindowGroup.h, WP3WindowGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3WindowGroup : WP3VariableLengthGroup
{
    internal ushort m_figureFlags;
    internal byte m_leftColumn;
    internal byte m_rightColumn;
    internal byte m_boxType;
    internal double m_width;
    internal double m_height;
    internal double m_horizontalOffset;
    internal double m_verticalOffset;
    internal uint m_resourceID;
    internal WP3SubDocument m_subDocument;
    internal WP3SubDocument m_caption;
    internal WP3WindowGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_figureFlags = 0;
        m_leftColumn = 0;
        m_rightColumn = 0;
        m_boxType = 0xFF;
        m_width = 0.0;
        m_height = 0.0;
        m_horizontalOffset = 0.0;
        m_verticalOffset = 0.0;
        m_resourceID = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP3_WINDOW_GROUP_FIGURE_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_TABLE_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_TEXT_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_USER_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_EQUATION_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_HTML_IMAGE_BOX_FUNCTION:
        {
            input.Seek(14, RvngSeek.Current);
            m_figureFlags = Wpx.U16(input, encryption, true);
            input.Seek(2, RvngSeek.Current);
            m_leftColumn = Wpx.U8(input, encryption);
            m_rightColumn = Wpx.U8(input, encryption);
            input.Seek(28, RvngSeek.Current);
            m_boxType = Wpx.U8(input, encryption);
            input.Seek(1, RvngSeek.Current);
            m_resourceID = Wpx.U16(input, encryption, true);
            m_verticalOffset = Wpx.FixedPointToDouble(Wpx.U32(input, encryption, true));
            m_horizontalOffset = Wpx.FixedPointToDouble(Wpx.U32(input, encryption, true));
            m_width = Wpx.FixedPointToDouble(Wpx.U32(input, encryption, true));
            m_height = Wpx.FixedPointToDouble(Wpx.U32(input, encryption, true));
            input.Seek(9, RvngSeek.Current);
            byte tmpNumSubRect = Wpx.U8(input, encryption);
            input.Seek(tmpNumSubRect * 8, RvngSeek.Current);
            ushort tmpBoxCaptionSize = Wpx.U16(input, encryption, true);
            if (tmpBoxCaptionSize != 0)
                m_caption = new WP3SubDocument(input, encryption, _limitToContents(input, tmpBoxCaptionSize));
            ushort tmpTextBoxLength = Wpx.U16(input, encryption, true);
            if (tmpTextBoxLength != 0)
                m_subDocument = new WP3SubDocument(input, encryption, _limitToContents(input, tmpTextBoxLength));
        }
        break;

        case WP3_WINDOW_GROUP_HORIZONTAL_LINE:
            break;

        default:
            break;
        }
    }
    internal override void parse(WP3Listener listener)
    {
        switch (getSubGroup())
        {
        case WP3_WINDOW_GROUP_FIGURE_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_TABLE_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_TEXT_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_USER_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_EQUATION_BOX_FUNCTION:
        case WP3_WINDOW_GROUP_HTML_IMAGE_BOX_FUNCTION:
            if (m_boxType == 0x02)
            {
                RvngBinaryData tmpWBOXData = new();
                tmpWBOXData.Append(new byte[512]);
                if (listener.getResourceFork() != null && listener.getResourceFork().getResource(0x57424f58, m_resourceID) != null)
                {
                    tmpWBOXData.Append(listener.getResourceFork().getResource(0x57424f58, m_resourceID).getResourceData().Bytes);
                    listener.insertPicture(m_height, m_width, m_verticalOffset, m_horizontalOffset, m_leftColumn, m_rightColumn, m_figureFlags, tmpWBOXData);
                }
            }
            else if (m_boxType == 0x01 || m_boxType == 0x03)
            {
                RvngBinaryData tmpPICTData = new();
                tmpPICTData.Append(new byte[512]);
                if (listener.getResourceFork() != null && listener.getResourceFork().getResource(0x50494354, m_resourceID) != null)
                {
                    tmpPICTData.Append(listener.getResourceFork().getResource(0x50494354, m_resourceID).getResourceData().Bytes);
                    listener.insertPicture(m_height, m_width, m_verticalOffset, m_horizontalOffset, m_leftColumn, m_rightColumn, m_figureFlags, tmpPICTData);
                }
            }
            else if (m_boxType == 0x00)
            {
                if (m_subDocument != null || m_caption != null)
                    listener.insertTextBox(m_height, m_width, m_verticalOffset, m_horizontalOffset, m_leftColumn, m_rightColumn, m_figureFlags, m_subDocument, m_caption);
            }
            else if (m_boxType == 0x04 || m_boxType == 0x05)
            {
                if (m_subDocument != null || m_caption != null)
                    listener.insertWP51Table(m_height, m_width, m_verticalOffset, m_horizontalOffset, m_leftColumn, m_rightColumn, m_figureFlags, m_subDocument, m_caption);
            }
            break;

        case WP3_WINDOW_GROUP_HORIZONTAL_LINE:
            break;

        default:
            break;
        }
    }
}

