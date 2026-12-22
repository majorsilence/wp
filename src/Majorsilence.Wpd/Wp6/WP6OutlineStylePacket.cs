// Ported from libwpd (src/lib/WP6OutlineStylePacket.h, WP6OutlineStylePacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6OutlineStylePacket : WP6PrefixDataPacket
{
    internal ushort m_numPIDs;
    internal ushort m_outlineHash;
    internal byte[] m_numberingMethods = new byte[WP6_NUM_LIST_LEVELS];
    internal byte m_outlineFlags;
    internal byte m_tabBehaviourFlag;
    internal WP6OutlineStylePacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_numPIDs = 0;
        m_outlineHash = 0;
        m_outlineFlags = 0;
        m_tabBehaviourFlag = 0;
        for (var numberingMethodIndex = 0; numberingMethodIndex < m_numberingMethods.Length; numberingMethodIndex++)
            m_numberingMethods[numberingMethodIndex] = 0;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_numPIDs = Wpx.U16(input, encryption);
        input.Seek(2 * WP6_NUM_LIST_LEVELS, RvngSeek.Current);
        m_outlineFlags = Wpx.U8(input, encryption);
        m_outlineHash = Wpx.U16(input, encryption);
        for (var numberingMethodIndex = 0; numberingMethodIndex < m_numberingMethods.Length; numberingMethodIndex++)
            m_numberingMethods[numberingMethodIndex] = Wpx.U8(input, encryption);
        m_tabBehaviourFlag = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener)
    {
        listener.updateOutlineDefinition(m_outlineHash, m_numberingMethods, m_tabBehaviourFlag);
    }
}

