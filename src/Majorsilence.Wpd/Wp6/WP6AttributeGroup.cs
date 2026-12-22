// Ported from libwpd (src/lib/WP6AttributeGroup.h, WP6AttributeGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP6AttributeGroup : WP6FixedLengthGroup
{
    internal byte m_attribute;
    internal byte getAttribute()
    {
        return m_attribute;
    }
    internal WP6AttributeGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_attribute = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_attribute = Wpx.U8(input, encryption);
    }
}

internal class WP6AttributeOnGroup : WP6AttributeGroup
{
    internal WP6AttributeOnGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(input, encryption, groupID)
    {

    }
    internal override void parse(WP6Listener listener)
    {
        listener.attributeChange(true, getAttribute());
    }
}

internal class WP6AttributeOffGroup : WP6AttributeGroup
{
    internal WP6AttributeOffGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(input, encryption, groupID)
    {

    }
    internal override void parse(WP6Listener listener)
    {
        listener.attributeChange(false, getAttribute());
    }
}

