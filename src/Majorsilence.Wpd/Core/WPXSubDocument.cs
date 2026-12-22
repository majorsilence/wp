// Ported from libwpd (src/lib/WPXSubDocument.h, WPXSubDocument.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) the libwpd contributors (see the upstream file header). First pass produced by a script, then fixed by hand.
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

#nullable disable
#pragma warning disable
using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using static Majorsilence.Wpd.Defs;
using static Majorsilence.Wpd.Cxx;

namespace Majorsilence.Wpd;

internal class WpxSubDocument
{
    internal RvngMemoryInputStream m_stream;

    internal WpxSubDocument(IRvngInputStream input, WpdEncryption encryption, uint dataSize)
    {
        var remainingLength = Wpx.RemainingLength(input);
        var size = dataSize > remainingLength ? (uint)remainingLength : dataSize;
        var streamData = new byte[size];
        var i = 0;
        for (; i < size && !input.IsEnd; i++)
            streamData[i] = Wpx.U8(input, encryption);
        m_stream = new RvngMemoryInputStream(i == streamData.Length ? streamData : streamData[..i]);
    }

    internal WpxSubDocument(byte[] streamData, uint dataSize)
    {
        if (streamData != null)
            m_stream = new RvngMemoryInputStream(streamData.AsSpan(0, (int)Math.Min(dataSize, (uint)streamData.Length)).ToArray());
    }

    internal RvngMemoryInputStream getStream() => m_stream;
}
