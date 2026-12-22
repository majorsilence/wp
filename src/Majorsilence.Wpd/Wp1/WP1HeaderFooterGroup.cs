// Ported from libwpd (src/lib/WP1HeaderFooterGroup.h, WP1HeaderFooterGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP1HeaderFooterGroup : WP1VariableLengthGroup
{
    internal byte m_definition;
    internal WP1SubDocument m_subDocument;
    internal WP1HeaderFooterGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_definition = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_definition = Wpx.U8(input, encryption);

         uint tmpSubDocumentSize = getSize() > 0x13 ? getSize() - 0x13 : 0;
        input.Seek(18, RvngSeek.Current);

        if (tmpSubDocumentSize != 0)
            m_subDocument = new WP1SubDocument(input, encryption, tmpSubDocumentSize);
    }
    internal override void parse(WP1Listener listener)
    {
        listener.headerFooterGroup(m_definition, m_subDocument);
    }
}

