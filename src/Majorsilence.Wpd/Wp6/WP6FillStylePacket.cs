// Ported from libwpd (src/lib/WP6FillStylePacket.h, WP6FillStylePacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6FillStylePacket : WP6PrefixDataPacket
{
    internal RgbsColor m_fgColor = new();
    internal RgbsColor m_bgColor = new();
    internal override void parse(WP6Listener _unnamed0)
    {

    }
    internal RgbsColor getFgColor()
    {
        return m_fgColor;
    }
    internal RgbsColor getBgColor()
    {
        return m_bgColor;
    }
    internal WP6FillStylePacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_fgColor = new RgbsColor(0xff, 0xff, 0xff);
        m_bgColor = new RgbsColor(0xff, 0xff, 0xff);
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        ushort numChildPrefixIDs = Wpx.U16(input, encryption);
        input.Seek(sizeof(ushort)*numChildPrefixIDs, RvngSeek.Current);
        input.Seek(WP6_FILL_STYLE_PACKET_SKIPABLE_DATA_AFTER_PREFIX_PACKETS, RvngSeek.Current);
        short fillNameLength = Wpx.S16(input, encryption);
        if (fillNameLength > 0)
            input.Seek(fillNameLength, RvngSeek.Current);
        input.Seek(WP6_FILL_STYLE_PACKET_SKIPABLE_DATA_AFTER_FILL_NAME, RvngSeek.Current);


        m_fgColor.m_r = Wpx.U8(input, encryption);
        m_fgColor.m_g = Wpx.U8(input, encryption);
        m_fgColor.m_b = Wpx.U8(input, encryption);
        m_fgColor.m_s = Wpx.U8(input, encryption);
        m_bgColor.m_r = Wpx.U8(input, encryption);
        m_bgColor.m_g = Wpx.U8(input, encryption);
        m_bgColor.m_b = Wpx.U8(input, encryption);
        m_bgColor.m_s = Wpx.U8(input, encryption);
    }
    internal const int WP6_FILL_STYLE_PACKET_SKIPABLE_DATA_AFTER_PREFIX_PACKETS = 6;
    internal const int WP6_FILL_STYLE_PACKET_SKIPABLE_DATA_AFTER_FILL_NAME = 3;
}

