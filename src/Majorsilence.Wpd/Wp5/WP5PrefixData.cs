// Ported from libwpd (src/lib/WP5PrefixData.h, WP5PrefixData.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5PrefixData
{
    internal Dictionary<int, WP5GeneralPacketData> m_generalPacketData = new();
    internal WP5PrefixData(IRvngInputStream input, WpdEncryption encryption)
    {
        List<WP5GeneralPacketIndex> prefixIndexVector = new();
        HashSet<int> readBlocks = new();
        int id = 0;
        while (true)
        {
            readBlocks.Add((int)(input.Tell()));
            WP5SpecialHeaderIndex shi = new WP5SpecialHeaderIndex(input, encryption);

             ushort numOfIndexes = shi.getNumOfIndexes();
            if ((shi.getType() != 0xfffb) || (numOfIndexes != 5) || (shi.getIndexBlockSize() != 50))
            {

                break;
            }

            bool tmpFoundPossibleCorruption = false;
            for (int i=0; i<(numOfIndexes-1); i++)
            {
                WP5GeneralPacketIndex gpi = new WP5GeneralPacketIndex(input, encryption, id);
                if ((gpi.getType() > 0x02ff) && (gpi.getType() < 0xfffb))
                {

                    tmpFoundPossibleCorruption = true;
                    break;
                }

                if ((gpi.getType() != 0) && (gpi.getType() != 0xffff))
                {

                    prefixIndexVector.Add(gpi);
                    id++;
                }
            }
            if (tmpFoundPossibleCorruption)
                break;

            if (readBlocks.Contains((int)(shi.getNextBlockOffset())))
            {

                break;
            }

            if (shi.getNextBlockOffset() != 0)
                input.Seek(shi.getNextBlockOffset(), RvngSeek.Set);
            else
                break;
        }

        foreach (var gpi in prefixIndexVector)
        {
            var generalPacketData = WP5GeneralPacketData.constructGeneralPacketData(input, encryption, gpi);
            if (generalPacketData != null)
                m_generalPacketData[gpi.getType()] = generalPacketData;
        }
    }
    internal WP5GeneralPacketData getGeneralPacketData(int type)
    {
        return m_generalPacketData.TryGetValue(type, out var packet) ? packet : null;
    }
}

