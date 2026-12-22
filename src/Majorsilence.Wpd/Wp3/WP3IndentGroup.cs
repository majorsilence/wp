// Ported from libwpd (src/lib/WP3IndentGroup.h, WP3IndentGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3IndentGroup : WP3FixedLengthGroup
{
    internal byte m_subGroup;
    internal double m_offset;
    internal WP3IndentGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_subGroup = 0;
        m_offset = 0.0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_subGroup = Wpx.U8(input, encryption);
        m_offset = Wpx.FixedPointToDouble(Wpx.U32(input, encryption, true));
    }
    internal override void parse(WP3Listener listener)
    {
        switch (m_subGroup)
        {
        case WP3_INDENT_GROUP_LEFT_INDENT:
            listener.leftIndent(m_offset);
            break;
        case WP3_INDENT_GROUP_LEFT_RIGHT_INDENT:
            listener.leftRightIndent(m_offset);
            break;
        default:
            break;
        }
    }
}

