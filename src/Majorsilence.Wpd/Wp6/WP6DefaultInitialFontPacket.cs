// Ported from libwpd (src/lib/WP6DefaultInitialFontPacket.h, WP6DefaultInitialFontPacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6DefaultInitialFontPacket : WP6PrefixDataPacket
{
    internal ushort m_numPrefixIDs;
    internal ushort m_initialFontDescriptorPID;
    internal ushort m_pointSize;
    internal ushort getInitialFontDescriptorPID()
    {
        return m_initialFontDescriptorPID;
    }
    internal ushort getPointSize()
    {
        return m_pointSize;
    }
    internal WP6DefaultInitialFontPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_numPrefixIDs = 0;
        m_initialFontDescriptorPID = 0;
        m_pointSize = 0;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void parse(WP6Listener listener)
    {
        listener.fontChange(getPointSize(), getInitialFontDescriptorPID(), "");
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_numPrefixIDs = Wpx.U16(input, encryption);
        m_initialFontDescriptorPID = Wpx.U16(input, encryption);
        m_pointSize = Wpx.U16(input, encryption);
    }
}

