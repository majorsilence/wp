// Ported from libwpd (src/lib/WP1FontIdGroup.h, WP1FontIdGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2007Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP1FontIdGroup : WP1FixedLengthGroup
{
    internal ushort m_oldFontId;
    internal ushort m_newFontId;
    internal WP1FontIdGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_oldFontId = 0;
        m_newFontId = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_oldFontId = Wpx.U16(input, encryption, true);
        m_newFontId = Wpx.U16(input, encryption, true);
    }
    internal override void parse(WP1Listener listener)
    {
        if (m_oldFontId != m_newFontId)
            listener.fontId(m_newFontId);
    }
}

