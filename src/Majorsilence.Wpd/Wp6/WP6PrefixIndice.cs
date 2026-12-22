// Ported from libwpd (src/lib/WP6PrefixIndice.h, WP6PrefixIndice.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6PrefixIndice
{
    internal int m_id;
    internal byte m_type;
    internal byte m_flags;
    internal ushort m_useCount;
    internal ushort m_hideCount;
    internal uint m_dataSize;
    internal uint m_dataOffset;
    internal bool m_hasChildren;
    internal int getID()
    {
        return m_id;
    }
    internal byte getType()
    {
        return m_type;
    }
    internal byte getFlags()
    {
        return m_flags;
    }
    internal uint getDataSize()
    {
        return m_dataSize;
    }
    internal uint getDataOffset()
    {
        return m_dataOffset;
    }
    internal WP6PrefixIndice(IRvngInputStream input, WpdEncryption encryption, int id)
    {
        m_id = id;
        m_type = 0;
        m_flags = 0;
        m_useCount = 0;
        m_hideCount = 0;
        m_dataSize = 0;
        m_dataOffset = 0;
        m_hasChildren = false;
        _read(input, encryption);
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        m_flags = Wpx.U8(input, encryption);
        m_type = Wpx.U8(input, encryption);

        m_useCount = Wpx.U16(input, encryption);
        m_hideCount = Wpx.U16(input, encryption);
        m_dataSize = Wpx.U32(input, encryption);
        m_dataOffset = Wpx.U32(input, encryption);



        if ((m_flags & WP6_INDEX_HEADER_ELEMENT_CHILD_PACKET_BIT) != 0)
            m_hasChildren = true;
    }
}

