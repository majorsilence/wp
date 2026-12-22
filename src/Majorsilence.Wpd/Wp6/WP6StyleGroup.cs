// Ported from libwpd (src/lib/WP6StyleGroup.h, WP6StyleGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6StyleGroup_GlobalOnSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal ushort m_hash;
    internal byte m_systemStyleNumber;
    internal WP6StyleGroup_GlobalOnSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_hash = 0;
        m_systemStyleNumber = 0;
        m_hash = Wpx.U16(input, encryption);
        m_systemStyleNumber = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.globalOn(m_systemStyleNumber);
    }
}

internal class WP6StyleGroup : WP6VariableLengthGroup
{
    internal WP6VariableLengthGroup_SubGroup m_subGroupData;
    internal WP6StyleGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP6_STYLE_GROUP_GLOBAL_ON:
            m_subGroupData = new WP6StyleGroup_GlobalOnSubGroup(input, encryption);
            break;
        default:
            break;
        }
    }
    internal override void parse(WP6Listener listener)
    {
        if (getSubGroup() == WP6_STYLE_GROUP_GLOBAL_ON)
        {
            m_subGroupData.parse(listener, getNumPrefixIDs(), getPrefixIDs());
        }
        else if (getSubGroup() == WP6_STYLE_GROUP_GLOBAL_OFF)
        {
            listener.globalOff();
        }
        else
        {
            if ((getSubGroup() % 2) == 0 || getSubGroup() == 0)
                listener.styleGroupOn(getSubGroup());
            else
                listener.styleGroupOff(getSubGroup());
        }
    }
}

