// Ported from libwpd (src/lib/WP6NumberingMethodGroup.h, WP6NumberingMethodGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6NumberingMethodGroup : WP6VariableLengthGroup
{
    internal byte m_levelNumber;
    internal byte m_numberingMethod;
    internal WP6NumberingMethodGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_levelNumber = 0x00;
        m_numberingMethod = 0x00;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP6_NUMBERING_METHOD_GROUP_SET_PAGE_NUMBERING_MODE:
            m_levelNumber = Wpx.U8(input, encryption);;
            m_numberingMethod = Wpx.U8(input, encryption);
            break;
        default:
            break;
        }
    }
    internal override void parse(WP6Listener listener)
    {
        switch (getSubGroup())
        {
        case WP6_NUMBERING_METHOD_GROUP_SET_PAGE_NUMBERING_MODE:
            switch (m_numberingMethod)
            {
            case WP6_NUMBERING_METHOD_GROUP_PAGE_NUMBERING_LOWERCASE:
                listener.setPageNumberingType(WpxNumberingType.LowerCase);
                break;
            case WP6_NUMBERING_METHOD_GROUP_PAGE_NUMBERING_UPPERCASE:
                listener.setPageNumberingType(WpxNumberingType.UpperCase);
                break;
            case WP6_NUMBERING_METHOD_GROUP_PAGE_NUMBERING_LOWERCASE_ROMAN:
                listener.setPageNumberingType(WpxNumberingType.LowerCaseRoman);
                break;
            case WP6_NUMBERING_METHOD_GROUP_PAGE_NUMBERING_UPPERCASE_ROMAN:
                listener.setPageNumberingType(WpxNumberingType.UpperCaseRoman);
                break;
            case WP6_NUMBERING_METHOD_GROUP_PAGE_NUMBERING_ARABIC:
            default:
                listener.setPageNumberingType(WpxNumberingType.Arabic);
                break;
            }
            break;
        default:
            break;
        }
    }
}

