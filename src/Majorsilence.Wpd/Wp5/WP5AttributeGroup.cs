// Ported from libwpd (src/lib/WP5AttributeGroup.h, WP5AttributeGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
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


internal abstract class WP5AttributeGroup : WP5FixedLengthGroup
{
    internal byte m_attribute;
    internal byte getAttribute()
    {
        return m_attribute;
    }
    internal WP5AttributeGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_attribute = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_attribute = Wpx.U8(input, encryption);
    }
}

internal class WP5AttributeOnGroup : WP5AttributeGroup
{
    internal WP5AttributeOnGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(input, encryption, groupID)
    {

    }
    internal override void parse(WP5Listener listener)
    {
        listener.attributeChange(true, getAttribute());
    }
}

internal class WP5AttributeOffGroup : WP5AttributeGroup
{
    internal WP5AttributeOffGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(input, encryption, groupID)
    {

    }
    internal override void parse(WP5Listener listener)
    {
        listener.attributeChange(false, getAttribute());
    }
}

