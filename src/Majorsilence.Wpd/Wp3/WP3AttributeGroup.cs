// Ported from libwpd (src/lib/WP3AttributeGroup.h, WP3AttributeGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal class WP3AttributeGroup : WP3FixedLengthGroup
{
    internal byte m_attribute;
    internal byte m_state;
    internal WP3AttributeGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_attribute = 0;
        m_state = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_attribute = Wpx.U8(input, encryption);
        m_state = Wpx.U8(input, encryption);
    }
    internal override void parse(WP3Listener listener)
    {
        bool tmpState;
        tmpState = ((m_state & 0x01) == 0x01);
        listener.attributeChange(tmpState, m_attribute);
    }
}

