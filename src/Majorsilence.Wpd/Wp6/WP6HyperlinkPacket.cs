// Ported from libwpd (src/lib/WP6HyperlinkPacket.h, WP6HyperlinkPacket.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2015 David Tardon (dtardon@redhat.com)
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


internal class WP6HyperlinkPacket : WP6PrefixDataPacket
{
    internal string m_target = "";
    internal WP6HyperlinkPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        if (getDataSize() % 2 != 0)
        {

        }

        for (uint pos = 0; pos + 2 < getDataSize(); pos += 2)
        {
             uint unichar = Wpx.U16(input, encryption);
            Wpx.AppendUcs4(ref m_target, unichar);
        }
    }
    internal string getTarget()
    {
        return m_target;
    }
}

