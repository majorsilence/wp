// Ported from libwpd (src/lib/WP5GeneralPacketData.h, WP5GeneralPacketData.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP5GeneralPacketData
{
    internal WP5GeneralPacketData()
    {

    }
    internal static WP5GeneralPacketData constructGeneralPacketData(IRvngInputStream input, WpdEncryption encryption, WP5GeneralPacketIndex packetIndex)
    {
        switch (packetIndex.getType())
        {
        case WP50_LIST_FONTS_USED_PACKET:
        case WP51_LIST_FONTS_USED_PACKET:
            return new WP5ListFontsUsedPacket(input, encryption, packetIndex.getID(), packetIndex.getDataOffset(),
                                              packetIndex.getDataSize(), packetIndex.getType());
        case WP5_FONT_NAME_STRING_POOL_PACKET:
            return new WP5FontNameStringPoolPacket(input, encryption, packetIndex.getID(), packetIndex.getDataOffset(),
                                                   packetIndex.getDataSize());
        case WP5_GRAPHICS_INFORMATION_PACKET:
            return new WP5GraphicsInformationPacket(input, encryption, packetIndex.getID(), packetIndex.getDataOffset(),
                                                    packetIndex.getDataSize());
        default:
            return null;
        }
    }
    internal virtual void _read(IRvngInputStream input, WpdEncryption encryption, uint dataOffset, uint dataSize)
    {
        input.Seek(dataOffset, RvngSeek.Set);

        _readContents(input, encryption, dataSize);
    }
    internal abstract void _readContents(IRvngInputStream input, WpdEncryption encryption, uint dataSize);
}

