// Ported from libwpd (src/lib/WP1BottomMarginGroup.h, WP1BottomMarginGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP1BottomMarginGroup : WP1FixedLengthGroup
{
    internal ushort m_bottomMargin;
    internal WP1BottomMarginGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_bottomMargin = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        input.Seek(2, RvngSeek.Current);
        m_bottomMargin = Wpx.U16(input, encryption, true);
    }
    internal override void parse(WP1Listener listener)
    {
        listener.bottomMarginSet(m_bottomMargin);
    }
}

