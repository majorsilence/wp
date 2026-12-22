// Ported from libwpd (src/lib/WP6HeaderFooterGroup.h, WP6HeaderFooterGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6HeaderFooterGroup : WP6VariableLengthGroup
{
    internal byte m_occurrenceBits;
    internal WP6HeaderFooterGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_occurrenceBits = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_occurrenceBits = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener)
    {
        if (getNumPrefixIDs() > 0)
        {
            listener.headerFooterGroup(getSubGroup(), m_occurrenceBits, getPrefixIDs()[0]);
        }
    }
}

