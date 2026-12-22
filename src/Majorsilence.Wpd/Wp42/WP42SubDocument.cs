// Ported from libwpd (src/lib/WP42SubDocument.h, WP42SubDocument.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP42SubDocument : WpxSubDocument
{
    internal WP42SubDocument(IRvngInputStream input, WpdEncryption encryption, uint dataSize) : base(input, encryption, dataSize)
    {

    }
    internal void parse(WP42Listener listener)
    {
        RvngMemoryInputStream tmpStream = getStream();
        if (tmpStream == null)
            return;
        tmpStream.Seek(0, RvngSeek.Set);
        listener.marginReset(Wpx.U8(tmpStream, null), Wpx.U8(tmpStream, null));
        WP42Parser.parseDocument(tmpStream, null, listener);
    }
}

