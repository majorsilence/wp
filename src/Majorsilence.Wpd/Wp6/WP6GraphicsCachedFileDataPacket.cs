// Ported from libwpd (src/lib/WP6GraphicsCachedFileDataPacket.h, WP6GraphicsCachedFileDataPacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6GraphicsCachedFileDataPacket : WP6PrefixDataPacket
{
    internal int m_id;
    internal RvngBinaryData m_object;
    internal override void parse(WP6Listener _unnamed0)
    {

    }
    internal RvngBinaryData getBinaryObject()
    {
        return m_object;
    }
    internal WP6GraphicsCachedFileDataPacket(IRvngInputStream input, WpdEncryption encryption, int id, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_id = id;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        uint tmpDataSize = getDataSize();
        List<byte> data = new();
        for (uint i = 0; i < tmpDataSize; i++)
            data.Add(Wpx.U8(input, encryption));
        m_object = new RvngBinaryData(data.ToArray());
    }
}

