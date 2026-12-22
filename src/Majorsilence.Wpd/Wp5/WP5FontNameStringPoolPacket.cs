// Ported from libwpd (src/lib/WP5FontNameStringPoolPacket.h, WP5FontNameStringPoolPacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5FontNameStringPoolPacket : WP5GeneralPacketData
{
    internal Dictionary<uint, string> m_fontNameString = new();
    internal WP5FontNameStringPoolPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base()
    {
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption, uint dataSize)
    {
        int tmpInitialOffset = (int)(input.Tell());
        while (input.Tell() < (int)(tmpInitialOffset + dataSize))
        {
            var offset = (uint)(input.Tell() - tmpInitialOffset);
            string fontName = Wpx.ReadCString(input, encryption);
            m_fontNameString[offset] = fontName;
        }
    }
    internal string getFontName(uint offset)
    {
        return m_fontNameString.TryGetValue(offset, out var name) ? name : "Times New Roman";
    }
}

