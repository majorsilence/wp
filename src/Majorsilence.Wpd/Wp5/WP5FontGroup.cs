// Ported from libwpd (src/lib/WP5FontGroup.h, WP5FontGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5FontGroup : WP5VariableLengthGroup
{
    internal byte m_red;
    internal byte m_green;
    internal byte m_blue;
    internal byte m_fontNumber;
    internal double m_fontSize;
    internal WP5FontGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_red = 0;
        m_green = 0;
        m_blue = 0;
        m_fontNumber = 0;
        m_fontSize = -1;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP5_TOP_FONT_GROUP_COLOR:
            input.Seek(3, RvngSeek.Current);
            m_red = Wpx.U8(input, encryption);
            m_green = Wpx.U8(input, encryption);
            m_blue = Wpx.U8(input, encryption);
            break;
        case WP5_TOP_FONT_GROUP_FONT_CHANGE:
            input.Seek(25, RvngSeek.Current);
            m_fontNumber = Wpx.U8(input, encryption);
            if (getSize() >= 36)
            {
                input.Seek(2, RvngSeek.Current);
                m_fontSize = (double)(Wpx.U16(input, encryption) / 50);
            }
            break;
        default:

            break;
        }
    }
    internal override void parse(WP5Listener listener)
    {
        uint tmpFontNameOffset = 0;
        double tmpFontSize = 12.0;
        string tmpFontName = new string("Times New Roman");

        switch (getSubGroup())
        {
        case WP5_TOP_FONT_GROUP_COLOR:
            listener.characterColorChange(m_red, m_green, m_blue);
            break;
        case WP5_TOP_FONT_GROUP_FONT_CHANGE:
            if (listener.getGeneralPacketData(15) != null)
            {
                tmpFontSize = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(15)).getFontSize(m_fontNumber);
                tmpFontNameOffset = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(15)).getFontNameOffset(m_fontNumber);

            }
            else if (listener.getGeneralPacketData(2) != null)
            {
                tmpFontSize = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(2)).getFontSize(m_fontNumber);
                tmpFontNameOffset = ((WP5ListFontsUsedPacket)listener.getGeneralPacketData(2)).getFontNameOffset(m_fontNumber);
            }
            else
            {
                listener.setFont(tmpFontName, tmpFontSize);
                return;
            }

            if (listener.getGeneralPacketData(7) != null)
                tmpFontName = ((WP5FontNameStringPoolPacket)listener.getGeneralPacketData(7)).getFontName(tmpFontNameOffset);
            if (m_fontSize >= 0)
                tmpFontSize = m_fontSize;


            listener.setFont(tmpFontName, tmpFontSize);
            break;
        default:
            break;
        }
    }
}

