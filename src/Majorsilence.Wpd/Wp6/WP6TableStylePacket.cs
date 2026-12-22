// Ported from libwpd (src/lib/WP6TableStylePacket.h, WP6TableStylePacket.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2007 Novell Inc. (http://www.novell.com)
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


internal class WP6TableStylePacket : WP6PrefixDataPacket
{
    internal override void parse(WP6Listener _unnamed0)
    {

    }
    internal WP6TableStylePacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
}

