// Ported from libwpd (src/lib/WP3UnsupportedFixedLengthGroup.h, WP3UnsupportedFixedLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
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


internal class WP3UnsupportedFixedLengthGroup : WP3FixedLengthGroup
{
    internal override void parse(WP3Listener _unnamed0)
    {

    }
    internal override void _readContents(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
    internal WP3UnsupportedFixedLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        _read(input, encryption);
    }
}

