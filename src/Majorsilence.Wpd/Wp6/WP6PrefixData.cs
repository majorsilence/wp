// Ported from libwpd (src/lib/WP6PrefixData.h, WP6PrefixData.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002-2003 Marc Maurer (uwog@uwog.net)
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


internal class WP6PrefixData
{
    internal Dictionary<int, WP6PrefixDataPacket> m_prefixDataPacketHash = new();
    // upstream's multimap by packet type: packets of one type stay in the order they were read
    internal Dictionary<int, List<WP6PrefixDataPacket>> m_prefixDataPacketTypeHash = new();
    internal int m_defaultInitialFontPID;

    internal ushort getDefaultInitialFontPID() => (ushort)m_defaultInitialFontPID;

    internal WP6PrefixData(IRvngInputStream input, WpdEncryption encryption, int numPrefixIndices)
    {
        m_defaultInitialFontPID = -1;
        if (numPrefixIndices == 0)
            return;

        var prefixIndiceArray = new List<WP6PrefixIndice>();
        for (var i = 1; i < numPrefixIndices; i++)
            prefixIndiceArray.Add(new WP6PrefixIndice(input, encryption, (ushort)i));

        for (var i = 1; i < numPrefixIndices; i++)
        {
            var prefixDataPacket = WP6PrefixDataPacket.constructPrefixDataPacket(input, encryption, prefixIndiceArray[i - 1]);
            if (prefixDataPacket != null)
            {
                m_prefixDataPacketHash[i] = prefixDataPacket;
                int type = prefixIndiceArray[i - 1].getType();
                if (!m_prefixDataPacketTypeHash.TryGetValue(type, out var list))
                    m_prefixDataPacketTypeHash[type] = list = new List<WP6PrefixDataPacket>();
                list.Add(prefixDataPacket);
                if (prefixDataPacket is WP6DefaultInitialFontPacket)
                    m_defaultInitialFontPID = i;
            }
        }
    }

    internal WP6PrefixDataPacket getPrefixDataPacket(int prefixID)
        => m_prefixDataPacketHash.TryGetValue(prefixID, out var packet) ? packet : null;

    internal List<WP6PrefixDataPacket> getPrefixDataPacketsOfType(int type)
        => m_prefixDataPacketTypeHash.TryGetValue(type, out var list) ? list : new List<WP6PrefixDataPacket>();
}
