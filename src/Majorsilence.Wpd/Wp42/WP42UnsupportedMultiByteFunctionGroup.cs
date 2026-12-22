// Ported from libwpd (src/lib/WP42UnsupportedMultiByteFunctionGroup.h, WP42UnsupportedMultiByteFunctionGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (c) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP42UnsupportedMultiByteFunctionGroup : WP42MultiByteFunctionGroup
{
    internal override void parse(WP42Listener _unnamed0)
    {

    }
    internal WP42UnsupportedMultiByteFunctionGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
}

