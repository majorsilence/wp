// Ported from libwpd (src/lib/WP5GeneralPacketIndex.h, WP5GeneralPacketIndex.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2005 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP5GeneralPacketIndex
{
    internal int m_id;
    internal ushort m_type;
    internal uint m_dataSize;
    internal uint m_dataOffset;
    internal int getID()
    {
        return m_id;
    }
    internal ushort getType()
    {
        return m_type;
    }
    internal uint getDataSize()
    {
        return m_dataSize;
    }
    internal uint getDataOffset()
    {
        return m_dataOffset;
    }
    internal WP5GeneralPacketIndex(IRvngInputStream input, WpdEncryption encryption, int id)
    {
        m_id = id;
        m_type = 0;
        m_dataSize = 0;
        m_dataOffset = 0;
        _read(input, encryption);
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        m_type = Wpx.U16(input, encryption);

        m_dataSize = Wpx.U32(input, encryption);
        m_dataOffset = Wpx.U32(input, encryption);
    }
}

