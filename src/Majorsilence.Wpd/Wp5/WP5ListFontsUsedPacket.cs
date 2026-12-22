// Ported from libwpd (src/lib/WP5ListFontsUsedPacket.h, WP5ListFontsUsedPacket.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5ListFontsUsedPacket : WP5GeneralPacketData
{
    internal ushort m_packetType;
    internal List<uint> m_fontNameOffset = new();
    internal List<double> m_fontSize = new();
    internal WP5ListFontsUsedPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize, ushort packetType) : base()
    {
        m_packetType = packetType;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption, uint dataSize)
    {
        uint numFonts = dataSize / 86;

        uint tempFontNameOffset;
        double tempFontSize;
        for (uint i=0; i<numFonts; i++)
        {
            input.Seek(18, RvngSeek.Current);
            tempFontNameOffset=Wpx.U16(input, encryption);
            if (m_packetType == WP50_LIST_FONTS_USED_PACKET)
            {
                input.Seek(2, RvngSeek.Current);
                tempFontSize=(double)(Wpx.U16(input, encryption) / 50);
                input.Seek(62, RvngSeek.Current);
            }
            else
            {
                input.Seek(27, RvngSeek.Current);
                tempFontSize=(double)(Wpx.U16(input, encryption) / 50);
                input.Seek(37, RvngSeek.Current);
            }

            m_fontNameOffset.Add(tempFontNameOffset);
            m_fontSize.Add(tempFontSize);
        }
    }
    internal uint getFontNameOffset(uint fontNumber)
    {
        if (fontNumber < m_fontNameOffset.Count)
            return m_fontNameOffset[(int)(fontNumber)];
        return 0;
    }
    internal double getFontSize(uint fontNumber)
    {
        if (fontNumber < m_fontSize.Count)
            return m_fontSize[(int)(fontNumber)];
        return 0.0;
    }
}

