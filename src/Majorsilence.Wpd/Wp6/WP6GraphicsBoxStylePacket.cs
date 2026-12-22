// Ported from libwpd (src/lib/WP6GraphicsBoxStylePacket.h, WP6GraphicsBoxStylePacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6GraphicsBoxStylePacket : WP6PrefixDataPacket
{
    internal bool m_isLibraryStyle;
    internal string m_boxStyleName = "";
    internal byte m_generalPositioningFlags;
    internal byte m_horizontalPositioningFlags;
    internal short m_horizontalOffset;
    internal byte m_leftColumn;
    internal byte m_rightColumn;
    internal byte m_verticalPositioningFlags;
    internal short m_verticalOffset;
    internal byte m_widthFlags;
    internal ushort m_width;
    internal byte m_heightFlags;
    internal ushort m_height;
    internal byte m_contentType;
    internal byte m_contentHAlign;
    internal byte m_contentVAlign;
    internal bool m_contentPreserveAspectRatio;
    internal ushort m_nativeWidth;
    internal ushort m_nativeHeight;
    internal override void parse(WP6Listener _unnamed0)
    {

    }
    internal byte getGeneralPositioningFlags()
    {
        return m_generalPositioningFlags;
    }
    internal byte getHorizontalPositioningFlags()
    {
        return m_horizontalPositioningFlags;
    }
    internal short getHorizontalOffset()
    {
        return m_horizontalOffset;
    }
    internal byte getLeftColumn()
    {
        return m_leftColumn;
    }
    internal byte getRightColumn()
    {
        return m_rightColumn;
    }
    internal byte getVerticalPositioningFlags()
    {
        return m_verticalPositioningFlags;
    }
    internal short getVerticalOffset()
    {
        return m_verticalOffset;
    }
    internal byte getWidthFlags()
    {
        return m_widthFlags;
    }
    internal ushort getWidth()
    {
        return m_width;
    }
    internal byte getHeightFlags()
    {
        return m_heightFlags;
    }
    internal ushort getHeight()
    {
        return m_height;
    }
    internal byte getContentType()
    {
        return m_contentType;
    }
    internal ushort getNativeWidth()
    {
        return m_nativeWidth;
    }
    internal ushort getNativeHeight()
    {
        return m_nativeHeight;
    }
    internal WP6GraphicsBoxStylePacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_isLibraryStyle = false;
        m_generalPositioningFlags = 0x00;
        m_horizontalPositioningFlags = 0x00;
        m_horizontalOffset = 0;
        m_leftColumn = 0x00;
        m_rightColumn = 0x00;
        m_verticalPositioningFlags = 0x00;
        m_verticalOffset = 0;
        m_widthFlags = 0x00;
        m_width = 0;
        m_heightFlags = 0x00;
        m_height = 0;
        m_contentType = 0x00;
        m_contentHAlign = 0;
        m_contentVAlign = 0;
        m_contentPreserveAspectRatio = true;
        m_nativeWidth = 0;
        m_nativeHeight = 0;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        ushort tmpNumChildIDs = Wpx.U16(input, encryption);
        input.Seek(tmpNumChildIDs * 2, RvngSeek.Current);
        ushort tmpSizeOfBoxData = Wpx.U16(input, encryption);
        int tmpStartOfBoxData = (int)(input.Tell());



        ushort tmpSizeOfBoxNameLibraryData = Wpx.U16(input, encryption);
        int tmpBoxNameLibraryDataPosition = (int)(input.Tell());
        input.Seek(1, RvngSeek.Current);
        m_isLibraryStyle = ((Wpx.U8(input, encryption) & 0x01) != 0x00);
        var tmpBoxNameLength = (short)Wpx.U16(input, encryption);

        if (tmpBoxNameLength > 0)
        {
            for (short i = 0; i < (tmpBoxNameLength/2); i++)
            {
                ushort charWord = Wpx.U16(input, encryption);
                var characterSet = (byte)((charWord >> 8) & 0x00FF);
                var character = (byte)(charWord & 0xFF);

                if (character == 0x00 && characterSet == 0x00)
                    break;

                int len = WpdCharMaps.ExtendedCharacterWP6ToUCS4(character, characterSet, out var chars);

                for (int j = 0; j < len; j++)
                    Wpx.AppendUcs4(ref m_boxStyleName, (uint)chars[j]);
            }
        }
        else
        {
            switch (tmpBoxNameLength)
            {
            case 0:
                m_boxStyleName = "Figure Box";
                break;
            case -1:
                m_boxStyleName = "Table Box";
                break;
            case -2:
                m_boxStyleName = "Text Box";
                break;
            case -3:
                m_boxStyleName = "User Box";
                break;
            case -4:
                m_boxStyleName = "Equation Box";
                break;
            case -5:
                m_boxStyleName = "Button Box";
                break;
            default:
                break;
            }
        }

        input.Seek(tmpSizeOfBoxNameLibraryData + tmpBoxNameLibraryDataPosition, RvngSeek.Set);



        ushort tmpSizeOfBoxCounterData = Wpx.U16(input, encryption);

        input.Seek(tmpSizeOfBoxCounterData, RvngSeek.Current);



        ushort tmpSizeOfBoxPositioningData = Wpx.U16(input, encryption);
        int tmpBoxPositioningDataPosition = (int)(input.Tell());
        input.Seek(1, RvngSeek.Current);

        m_generalPositioningFlags = Wpx.U8(input, encryption);



        m_horizontalPositioningFlags = Wpx.U8(input, encryption);


        m_horizontalOffset = (short)Wpx.U16(input, encryption);


        m_leftColumn = Wpx.U8(input, encryption);
        m_rightColumn = Wpx.U8(input, encryption);



        m_verticalPositioningFlags = Wpx.U8(input, encryption);


        m_verticalOffset = (short)Wpx.U16(input, encryption);


        m_widthFlags = (byte)(Wpx.U8(input, encryption) & 0x01);


        m_width = Wpx.U16(input, encryption);


        m_heightFlags = (byte)(Wpx.U8(input, encryption) & 0x01);


        m_height = Wpx.U16(input, encryption);


        input.Seek(tmpSizeOfBoxPositioningData + tmpBoxPositioningDataPosition, RvngSeek.Set);



        ushort tmpSizeOfBoxContentData = Wpx.U16(input, encryption);
        int tmpBoxContentDataPosition = (int)(input.Tell());
        input.Seek(1, RvngSeek.Current);

        m_contentType = Wpx.U8(input, encryption);
        byte tmpContentAlignFlags = Wpx.U8(input, encryption);
        m_contentHAlign = (byte)(tmpContentAlignFlags & 0x03);
        m_contentVAlign = (byte)((tmpContentAlignFlags & 0xC0) >> 2);
        m_contentPreserveAspectRatio = ((tmpContentAlignFlags & 0x10) == 0x00);




        switch (m_contentType)
        {
        case 0x03:
        {
            ushort tmpGraphicsRenderingInfoSize = Wpx.U16(input, encryption);
            int tmpGraphicsRenderingInfoBegin = (int)(input.Tell());
            if (0x01 == (Wpx.U8(input, encryption) & 0xFF))
            {
                m_nativeWidth = Wpx.U16(input, encryption);
                m_nativeHeight = Wpx.U16(input, encryption);
            }
            else
                input.Seek(4, RvngSeek.Current);

            input.Seek(tmpGraphicsRenderingInfoSize + tmpGraphicsRenderingInfoBegin, RvngSeek.Current);
        }
        break;
        default:
            break;
        }

        input.Seek(tmpSizeOfBoxContentData + tmpBoxContentDataPosition, RvngSeek.Set);



        ushort tmpSizeOfBoxCaptionData = Wpx.U16(input, encryption);
        int tmpBoxCaptionDataPosition = (int)(input.Tell());

        input.Seek(tmpSizeOfBoxCaptionData + tmpBoxCaptionDataPosition, RvngSeek.Set);



        ushort tmpSizeOfBoxBorderData = Wpx.U16(input, encryption);
        int tmpBoxBorderDataPosition = (int)(input.Tell());

        input.Seek(tmpSizeOfBoxBorderData + tmpBoxBorderDataPosition, RvngSeek.Set);



        ushort tmpSizeOfBoxFillData = Wpx.U16(input, encryption);
        int tmpBoxFillDataPosition = (int)(input.Tell());

        input.Seek(tmpSizeOfBoxFillData + tmpBoxFillDataPosition, RvngSeek.Set);



        ushort tmpSizeOfBoxWrappingData = Wpx.U16(input, encryption);
        int tmpBoxWrappingDataPosition = (int)(input.Tell());

        input.Seek(tmpSizeOfBoxWrappingData + tmpBoxWrappingDataPosition, RvngSeek.Set);



        ushort tmpSizeOfBoxHypertextData = Wpx.U16(input, encryption);
        int tmpBoxHypertextDataPosition = (int)(input.Tell());

        input.Seek(tmpSizeOfBoxHypertextData + tmpBoxHypertextDataPosition, RvngSeek.Set);



        int tmpCurrentPosition = (int)(input.Tell());
        if ((int)tmpStartOfBoxData + (int)tmpSizeOfBoxData - tmpCurrentPosition < 0)
            throw new WpdFileException();
        if ((input.Seek(tmpStartOfBoxData + tmpSizeOfBoxData, RvngSeek.Set)) != 0)
            throw new WpdFileException();
    }
}

