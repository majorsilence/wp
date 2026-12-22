// Ported from libwpd (src/lib/WP6GraphicsFilenamePacket.h, WP6GraphicsFilenamePacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6GraphicsFilenamePacket : WP6PrefixDataPacket
{
    internal List<uint> m_childIds = new();
    internal byte m_flags;
    internal override void parse(WP6Listener _unnamed0)
    {

    }
    internal WP6GraphicsFilenamePacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, byte flags, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_flags = flags;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        if ((m_flags & 0x01) == 0x00)
            return;
        ushort tmpNumChildIds = Wpx.U16(input, encryption);
         ulong maxChildIds = Wpx.RemainingLength(input) / 2;
        if (tmpNumChildIds > maxChildIds)
            tmpNumChildIds = (ushort)maxChildIds;
        for (ushort i = 0; i < tmpNumChildIds; i++)
            m_childIds.Add(Wpx.U16(input, encryption));
    }
    internal List<uint> getChildIds()
    {
        return m_childIds;
    }
}

