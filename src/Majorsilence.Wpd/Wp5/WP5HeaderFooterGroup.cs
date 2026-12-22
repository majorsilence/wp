// Ported from libwpd (src/lib/WP5HeaderFooterGroup.h, WP5HeaderFooterGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5HeaderFooterGroup : WP5VariableLengthGroup
{
    internal byte m_occurrenceBits;
    internal WP5SubDocument m_subDocument;
    internal WP5HeaderFooterGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_occurrenceBits = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        int tmpSubDocumentLength = getSize() - 26;

        input.Seek(7, RvngSeek.Current);
        m_occurrenceBits = Wpx.U8(input, encryption);
        if (m_occurrenceBits != 0)
        {
            input.Seek(10, RvngSeek.Current);
            if (tmpSubDocumentLength > 0)
                m_subDocument = new WP5SubDocument(input, encryption, (uint)tmpSubDocumentLength);
        }
    }
    internal override void parse(WP5Listener listener)
    {
        listener.headerFooterGroup(getSubGroup(), m_occurrenceBits, m_subDocument);
    }
}

