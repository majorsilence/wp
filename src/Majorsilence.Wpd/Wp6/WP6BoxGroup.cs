// Ported from libwpd (src/lib/WP6BoxGroup.h, WP6BoxGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2007 Novell Inc. (http://www.novell.com)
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


internal class WP6BoxGroup : WP6VariableLengthGroup
{
    internal byte m_generalPositioningFlagsMask;
    internal byte m_generalPositioningFlagsData;
    internal bool m_hasHorizontalPositioning;
    internal byte m_horizontalPositioningFlags;
    internal short m_horizontalOffset;
    internal byte m_leftColumn;
    internal byte m_rightColumn;
    internal bool m_hasVerticalPositioning;
    internal byte m_verticalPositioningFlags;
    internal short m_verticalOffset;
    internal bool m_hasWidthInformation;
    internal byte m_widthFlags;
    internal ushort m_width;
    internal bool m_hasHeightInformation;
    internal byte m_heightFlags;
    internal ushort m_height;
    internal bool m_hasZOrderInformation;
    internal byte m_zOrderFlags;
    internal bool m_hasBoxContentType;
    internal byte m_boxContentType;
    internal ushort m_nativeWidth;
    internal ushort m_nativeHeight;
    internal WP6BoxGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_generalPositioningFlagsMask = 0x00;
        m_generalPositioningFlagsData = 0x00;
        m_hasHorizontalPositioning = false;
        m_horizontalPositioningFlags = 0x00;
        m_horizontalOffset = 0;
        m_leftColumn = 0;
        m_rightColumn = 0;
        m_hasVerticalPositioning = false;
        m_verticalPositioningFlags = 0x00;
        m_verticalOffset = 0;
        m_hasWidthInformation = false;
        m_widthFlags = 0x00;
        m_width = 0;
        m_hasHeightInformation = false;
        m_heightFlags = 0x00;
        m_height = 0;
        m_hasZOrderInformation = false;
        m_zOrderFlags = 0x00;
        m_hasBoxContentType = false;
        m_boxContentType = 0x00;
        m_nativeWidth = 0;
        m_nativeHeight = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP6_BOX_GROUP_CHARACTER_ANCHORED_BOX:
        case WP6_BOX_GROUP_PARAGRAPH_ANCHORED_BOX:
        case WP6_BOX_GROUP_PAGE_ANCHORED_BOX:
        {
            input.Seek(14, RvngSeek.Current);
            input.Seek(2, RvngSeek.Current);
            input.Seek(2, RvngSeek.Current);
            ushort tmpOverrideFlags = Wpx.U16(input, encryption);
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_COUNTER_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());

                 ushort tmpOverrideFlags2 = Wpx.U16(input, encryption);

                Wpx.U16(input, encryption);
                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_POSITIONING_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());

                tmpOverrideFlags = Wpx.U16(input, encryption);

                if ((tmpOverrideFlags & 0x8000) != 0)
                    input.Seek(2, RvngSeek.Current);
                if ((tmpOverrideFlags & 0x4000) != 0)
                {
                    m_generalPositioningFlagsMask = Wpx.U8(input, encryption);
                    m_generalPositioningFlagsData = Wpx.U8(input, encryption);

                }
                if ((tmpOverrideFlags & 0x2000) != 0)
                {
                    m_hasHorizontalPositioning = true;
                    m_horizontalPositioningFlags = Wpx.U8(input, encryption);
                    m_horizontalOffset = (short)Wpx.U16(input, encryption);
                    m_leftColumn = Wpx.U8(input, encryption);
                    m_rightColumn = Wpx.U8(input, encryption);



                }
                if ((tmpOverrideFlags & 0x1000) != 0)
                {
                    m_hasVerticalPositioning = true;
                    m_verticalPositioningFlags = Wpx.U8(input, encryption);
                    m_verticalOffset = (short)Wpx.U16(input, encryption);


                }
                if ((tmpOverrideFlags & 0x0800) != 0)
                {
                    m_hasWidthInformation = true;
                    m_widthFlags = Wpx.U8(input, encryption);
                    m_width = Wpx.U16(input, encryption);


                }
                if ((tmpOverrideFlags & 0x0400) != 0)
                {
                    m_hasHeightInformation = true;
                    m_heightFlags = Wpx.U8(input, encryption);
                    m_height = Wpx.U16(input, encryption);


                }
                if ((tmpOverrideFlags & 0x0200) != 0)
                {
                    m_hasZOrderInformation = true;
                    m_zOrderFlags = Wpx.U8(input, encryption);

                }

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_CONTENT_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());

                tmpOverrideFlags = Wpx.U16(input, encryption);

                if ((tmpOverrideFlags & 0x8000) != 0)
                    input.Seek(2, RvngSeek.Current);

                if ((tmpOverrideFlags & 0x4000) != 0)
                {
                    m_hasBoxContentType = true;
                    m_boxContentType = Wpx.U8(input, encryption);
                }

                if ((tmpOverrideFlags & 0x2000) != 0)
                {
                    if (m_hasBoxContentType && (m_boxContentType == 0x03))
                    {
                        ushort tmpImageContentOverrideSize = Wpx.U16(input, encryption);
                        int tmpImageContentOverrideStart = (int)(input.Tell());
                        ushort tmpImageContentOverrideFlags = Wpx.U16(input, encryption);

                        if ((tmpImageContentOverrideFlags & 0x8000) != 0)
                            input.Seek(2, RvngSeek.Current);
                        if ((tmpImageContentOverrideFlags & 0x4000) != 0)
                        {
                            m_nativeWidth = Wpx.U16(input, encryption);
                            m_nativeHeight = Wpx.U16(input, encryption);
                        }
                        input.Seek(tmpImageContentOverrideStart + tmpImageContentOverrideSize, RvngSeek.Set);
                    }
                }


                if (m_hasBoxContentType)

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_CAPTION_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());
                tmpOverrideFlags = Wpx.U16(input, encryption);
                Wpx.U16(input, encryption);

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_BORDER_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());
                tmpOverrideFlags = Wpx.U16(input, encryption);
                Wpx.U16(input, encryption);

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_FILL_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());
                tmpOverrideFlags = Wpx.U16(input, encryption);
                Wpx.U16(input, encryption);

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_BOX_WRAPPING_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());
                tmpOverrideFlags = Wpx.U16(input, encryption);
                Wpx.U16(input, encryption);

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_BOX_HYPERTEXT_WRAPPING_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());
                tmpOverrideFlags = Wpx.U16(input, encryption);
                Wpx.U16(input, encryption);

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_HTML_BIT) != 0)
            {

            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_GROUPING_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());
                tmpOverrideFlags = Wpx.U16(input, encryption);
                Wpx.U16(input, encryption);

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
            if ((tmpOverrideFlags & WP6_BOX_GROUP_BOX_DRAW_OBJECT_DATA_BIT) != 0)
            {
                int tmpEndOfData = (int)(Wpx.U16(input, encryption) + input.Tell());
                tmpOverrideFlags = Wpx.U16(input, encryption);
                Wpx.U16(input, encryption);

                input.Seek(tmpEndOfData, RvngSeek.Set);
            }
        }
        break;
        case WP6_BOX_GROUP_GRAPHICS_RULE:
            break;
        default:
            break;
        }
    }
    internal override void parse(WP6Listener listener)
    {
        if ((getFlags() & 0x40) != 0)
            return;

        if ((getSubGroup() != WP6_BOX_GROUP_CHARACTER_ANCHORED_BOX) && (getSubGroup() != WP6_BOX_GROUP_PARAGRAPH_ANCHORED_BOX) &&
                (getSubGroup() != WP6_BOX_GROUP_PAGE_ANCHORED_BOX))
            return;

         WP6GraphicsBoxStylePacket gbsPacket = null;
        for (int j=0; j<getNumPrefixIDs(); j++)
            if ((gbsPacket = (listener.getPrefixDataPacket(getPrefixIDs()[j]) as WP6GraphicsBoxStylePacket)) != null)
                break;

        byte tmpContentType = 0;
        if (gbsPacket != null)
            tmpContentType = gbsPacket.getContentType();
        if (m_hasBoxContentType)
            tmpContentType = m_boxContentType;

        if (tmpContentType != 0x01 && tmpContentType != 0x03)
            return;

        if (m_nativeWidth == 0 && gbsPacket != null)
            m_nativeWidth = gbsPacket.getNativeWidth();
        if (m_nativeHeight == 0 && gbsPacket != null)
            m_nativeHeight = gbsPacket.getNativeHeight();

        List<uint> graphicsDataIds = new();
        WP6SubDocument subDocument = null;


        for (int i=0; i<getNumPrefixIDs(); i++)
        {
            if (tmpContentType == 0x03)
                if (listener.getPrefixDataPacket(getPrefixIDs()[i]) is WP6GraphicsFilenamePacket gfPacket)
                {
                    graphicsDataIds = gfPacket.getChildIds();
                    break;
                }
            if (tmpContentType == 0x01)
                if (listener.getPrefixDataPacket(getPrefixIDs()[i]) is WP6GeneralTextPacket gtPacket)
                {
                    subDocument = gtPacket.getSubDocument();
                    break;
                }
        }


        string linkTarget = "";
        for (int i=0; i<getNumPrefixIDs(); i++)
        {
            if (tmpContentType == 0x03)
            {
                 var hlPacket = (listener.getPrefixDataPacket(getPrefixIDs()[i]) as WP6HyperlinkPacket);
                if (hlPacket != null)
                {
                    linkTarget = hlPacket.getTarget();
                    break;
                }
            }
        }


        byte tmpAnchoringType = 0;
        switch (getSubGroup())
        {
        case WP6_BOX_GROUP_CHARACTER_ANCHORED_BOX:
            tmpAnchoringType = WPX_CHARACTER;
            break;
        case WP6_BOX_GROUP_PARAGRAPH_ANCHORED_BOX:
            tmpAnchoringType = WPX_PARAGRAPH;
            break;
        case WP6_BOX_GROUP_PAGE_ANCHORED_BOX:
            tmpAnchoringType = WPX_PAGE;
            break;
        case WP6_BOX_GROUP_GRAPHICS_RULE:
        default:
            break;
        }


        byte tmpGeneralPositioningFlags = 0;
        if (gbsPacket != null)
            tmpGeneralPositioningFlags = (byte)((gbsPacket.getGeneralPositioningFlags() & (~ m_generalPositioningFlagsMask)) |
                                                         (m_generalPositioningFlagsData & m_generalPositioningFlagsMask));
        else
            tmpGeneralPositioningFlags = ((byte)(m_generalPositioningFlagsData & m_generalPositioningFlagsMask));


        if (gbsPacket != null && !m_hasHorizontalPositioning)
        {
            m_horizontalPositioningFlags = gbsPacket.getHorizontalPositioningFlags();
            m_horizontalOffset = gbsPacket.getHorizontalOffset();
            m_leftColumn = gbsPacket.getLeftColumn();
            m_rightColumn = gbsPacket.getRightColumn();
        }


        if (gbsPacket != null && !m_hasVerticalPositioning)
        {
            m_verticalPositioningFlags = gbsPacket.getVerticalPositioningFlags();
            m_verticalOffset = gbsPacket.getVerticalOffset();
        }


        if (gbsPacket != null && !m_hasWidthInformation)
        {
            m_widthFlags = gbsPacket.getWidthFlags();
            m_width = gbsPacket.getWidth();
        }


        if (gbsPacket != null && !m_hasHeightInformation)
        {
            m_heightFlags = gbsPacket.getHeightFlags();
            m_height = gbsPacket.getHeight();
        }


        listener.boxOn(tmpAnchoringType, tmpGeneralPositioningFlags, m_horizontalPositioningFlags, m_horizontalOffset, m_leftColumn, m_rightColumn,
                        m_verticalPositioningFlags, m_verticalOffset, m_widthFlags, m_width, m_heightFlags, m_height, tmpContentType, m_nativeWidth, m_nativeHeight,
                        linkTarget);


        if (tmpContentType == 0x03)
        {
            foreach (var gdiId in graphicsDataIds)
                listener.insertGraphicsData(((ushort)gdiId));
        }
        if ((tmpContentType == 0x01) && (subDocument) != null)
        {
            listener.insertTextBox(subDocument);
        }


        listener.boxOff();
    }
}

