// Ported from libwpd (src/lib/WP5GraphicsInformationPacket.h, WP5GraphicsInformationPacket.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2005 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2005, 2007 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP5GraphicsInformationPacket : WP5GeneralPacketData
{
    internal List<RvngBinaryData> m_images = new();
    internal RvngBinaryData getImage(ulong imageIndex)
    {
        if (imageIndex < (ulong)m_images.Count) return m_images[(int)(imageIndex)];
        return null;
    }
    internal WP5GraphicsInformationPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base()
    {
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption, uint dataSize)
    {
        ushort tmpImagesCount = Wpx.U16(input, encryption);


        // Deviates from current libwpd, which also requires the sizes and images to fit in dataSize. Real files record
        // only the two bytes of the count there, so that check drops their pictures; the file's length bounds them instead.
        if (tmpImagesCount > Wpx.RemainingLength(input) / 4)
            tmpImagesCount = 0;
        List<uint> tmpImagesSizes = new();
        for (ushort i = 0; i < tmpImagesCount; i++)
        {
            uint tmpImageSize = Wpx.U32(input, encryption);

            if (tmpImageSize > Wpx.RemainingLength(input))
                tmpImageSize = 0;
            tmpImagesSizes.Add(tmpImageSize);
        }

        for (ushort j = 0; j < tmpImagesCount; j++)
        {
            if (tmpImagesSizes[j] == 0)
                continue;
            List<byte> tmpData = new();
            for (uint k = 0; k < tmpImagesSizes[j]; k++)
                tmpData.Add(Wpx.U8(input, encryption));
            var image = new RvngBinaryData(tmpData.ToArray());
            m_images.Add(image);
        }
    }
}

