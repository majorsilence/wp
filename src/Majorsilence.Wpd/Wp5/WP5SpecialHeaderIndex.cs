// Ported from libwpd (src/lib/WP5SpecialHeaderIndex.h, WP5SpecialHeaderIndex.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5SpecialHeaderIndex
{
    internal ushort m_type;
    internal ushort m_numOfIndexes;
    internal ushort m_indexBlockSize;
    internal uint m_nextBlockOffset;
    internal ushort getType()
    {
        return m_type;
    }
    internal ushort getNumOfIndexes()
    {
        return m_numOfIndexes;
    }
    internal ushort getIndexBlockSize()
    {
        return m_indexBlockSize;
    }
    internal uint getNextBlockOffset()
    {
        return m_nextBlockOffset;
    }
    internal WP5SpecialHeaderIndex(IRvngInputStream input, WpdEncryption encryption)
    {
        m_type = 0;
        m_numOfIndexes = 0;
        m_indexBlockSize = 0;
        m_nextBlockOffset = 0;
        _read(input, encryption);
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        m_type = Wpx.U16(input, encryption);

        m_numOfIndexes = Wpx.U16(input, encryption);

        m_indexBlockSize = Wpx.U16(input, encryption);
        m_nextBlockOffset = Wpx.U32(input, encryption);
    }
}

