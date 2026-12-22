// Ported from libwpd (src/lib/WP1PictureGroup.h, WP1PictureGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP1PictureGroup : WP1VariableLengthGroup
{
    internal RvngBinaryData m_binaryData = new();
    internal ushort m_width;
    internal ushort m_height;
    internal WP1PictureGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_width = 0;
        m_height = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_binaryData.Clear();
        if (Wpx.U8(input, encryption) != 0)
            input.Seek(1, RvngSeek.Current);
        m_width = Wpx.U16(input, encryption, true);
        m_height = Wpx.U16(input, encryption, true);
        input.Seek(6, RvngSeek.Current);
        uint dataSize = Wpx.U16(input, encryption, true);
        if (dataSize + 13 > getSize())
            return;
        var picture = new List<byte>(new byte[512]) { (byte)((dataSize + 512) >> 8), (byte)(dataSize + 512) };
        for (ulong j = 2; j < dataSize && !input.IsEnd; j++)
            picture.Add(Wpx.U8(input, encryption));
        m_binaryData.Append(picture.ToArray());
    }
    internal override void parse(WP1Listener listener)
    {
        listener.insertPicture(m_width, m_height, m_binaryData);
    }
}

