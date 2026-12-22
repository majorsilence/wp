// Ported from libwpd (src/lib/WP3FontGroup.h, WP3FontGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3FontGroup : WP3VariableLengthGroup
{
    internal RgbsColor m_fontColor = new();
    internal string m_fontName = "";
    internal ushort m_fontSize;
    internal WP3FontGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_fontSize = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP3_FONT_GROUP_SET_TEXT_COLOR:
            input.Seek(6, RvngSeek.Current);
            {
                ushort tmpRed = Wpx.U16(input, encryption, true);
                ushort tmpGreen = Wpx.U16(input, encryption, true);
                ushort tmpBlue = Wpx.U16(input, encryption, true);
                m_fontColor = new RgbsColor(tmpRed, tmpGreen, tmpBlue);
            }
            break;
        case WP3_FONT_GROUP_SET_TEXT_FONT:
            input.Seek(12, RvngSeek.Current);
            m_fontName = Wpx.ReadPascalString(input, encryption);
            break;
        case WP3_FONT_GROUP_SET_FONT_SIZE:
            input.Seek(2, RvngSeek.Current);
            m_fontSize = Wpx.U16(input, encryption, true);
            break;
        default:
            break;
        }
    }
    internal override void parse(WP3Listener listener)
    {
        switch (getSubGroup())
        {
        case WP3_FONT_GROUP_SET_TEXT_COLOR:
            listener.setTextColor(m_fontColor);
            break;
        case WP3_FONT_GROUP_SET_TEXT_FONT:
            listener.setTextFont(m_fontName);
            break;
        case WP3_FONT_GROUP_SET_FONT_SIZE:
            listener.setFontSize(m_fontSize);
            break;
        default:
            break;
        }
    }
}

