// Ported from libwpd (src/lib/WP3TabGroup.h, WP3TabGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3TabGroup : WP3FixedLengthGroup
{
    internal byte m_subGroup;
    internal byte m_modeType;
    internal double m_position;
    internal WP3TabGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_subGroup = 0;
        m_modeType = 0;
        m_position = 0.0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_subGroup = Wpx.U8(input, encryption);
        m_modeType = Wpx.U8(input, encryption);
        m_position = Wpx.FixedPointToDouble(Wpx.U32(input, encryption, true)) / 72.0;
    }
    internal override void parse(WP3Listener listener)
    {
        switch (m_subGroup)
        {
        case WP3_TAB_GROUP_TAB:
            listener.insertTab();
            break;
        case WP3_TAB_GROUP_CENTER:
        case WP3_TAB_GROUP_FLUSH_RIGHT:
            listener.insertTab(m_subGroup, m_position);
            break;
        case WP3_TAB_GROUP_BACK_TAB:
            listener.backTab();
            break;
        case WP3_TAB_GROUP_CHARACTER_KERNING:
            listener.insertCharacter(0x0020);
            break;
        case WP3_TAB_GROUP_BAR_TAB:
            listener.insertTab();
            listener.insertCharacter('|');
            break;
        case WP3_TAB_GROUP_FIXED_TAB:
            listener.insertTab();
            break;
        default:
            break;
        }
    }
}

