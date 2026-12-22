// Ported from libwpd (src/lib/WP5TabGroup.h, WP5TabGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5TabGroup : WP5FixedLengthGroup
{
    internal byte m_tabType;
    internal double m_tabPosition;
    internal WP5TabGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_tabType = 0;
        m_tabPosition = 0.0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_tabType = Wpx.U8(input, encryption);
        input.Seek(2, RvngSeek.Current);
        ushort tmpTabPosition = Wpx.U16(input, encryption);
        m_tabPosition = (double)((double)tmpTabPosition/(double)WPX_NUM_WPUS_PER_INCH);
    }
    internal override void parse(WP5Listener listener)
    {
        listener.insertTab(m_tabType, m_tabPosition);
    }
}

