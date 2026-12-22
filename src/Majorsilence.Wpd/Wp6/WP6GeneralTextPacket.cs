// Ported from libwpd (src/lib/WP6GeneralTextPacket.h, WP6GeneralTextPacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6GeneralTextPacket : WP6PrefixDataPacket
{
    internal WP6SubDocument m_subDocument;
    internal List<byte> m_streamData = new();
    internal override WP6SubDocument getSubDocument()
    {
        return m_subDocument;
    }
    internal WP6GeneralTextPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        int startPosition = (int)(input.Tell());
        ushort numTextBlocks = Wpx.U16(input, encryption);
        input.Seek(4, RvngSeek.Current);

        if (numTextBlocks < 1)
        {

            return;
        }

        var blockSizes = new uint[numTextBlocks];
        uint totalSize = 0;
        uint i;

        for (i=0; i<numTextBlocks; i++)
        {
            if ((input.Tell() - startPosition + 4) < 0)
                throw new WpdFileException();
            if ((ulong)(input.Tell() - startPosition + 4) > (ulong)getDataSize() || input.IsEnd)
                throw new WpdFileException();
            blockSizes[i] = Wpx.U32(input, encryption);
            uint newTotalSize = totalSize + blockSizes[i];
            if (newTotalSize < totalSize)
                throw new WpdFileException();
            totalSize = newTotalSize;
        }

        if (totalSize == 0)
        {

            return;
        }
        uint streamPos = 0;
        for (i=0; i<numTextBlocks; i++)
        {
            if ((input.Tell() - startPosition + blockSizes[i]) > getDataSize() || input.IsEnd)
                throw new WpdFileException();
            for (uint j=0; j<blockSizes[i]; j++)
            {
                m_streamData.Add(Wpx.U8(input, encryption));
                streamPos++;
            }
        }

        if (m_streamData.Count != 0)
            m_subDocument = new WP6SubDocument(m_streamData.ToArray(), (uint)(m_streamData.Count));
    }
    internal override void parse(WP6Listener listener)
    {
        if (m_subDocument != null)
            m_subDocument.parse(listener);
    }
}

