// Ported from libwpd (src/lib/WP3HeaderFooterGroup.h, WP3HeaderFooterGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3HeaderFooterGroup : WP3VariableLengthGroup
{
    internal byte m_definition;
    internal WP3SubDocument m_subDocument;
    internal WP3HeaderFooterGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_definition = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        if (getSubGroup() <= WP3_HEADER_FOOTER_GROUP_FOOTER_B)
        {
            input.Seek(14, RvngSeek.Current);
            ushort tmpSubDocumentLength = Wpx.U16(input, encryption, true);
            input.Seek(tmpSubDocumentLength, RvngSeek.Current);
            if (input.IsEnd)
                return;
            m_definition = Wpx.U8(input, encryption);
            input.Seek(4, RvngSeek.Current);
            tmpSubDocumentLength = (ushort)(input.IsEnd ? 0 : Wpx.U16(input, encryption, true));
            if (tmpSubDocumentLength != 0)
                m_subDocument = new WP3SubDocument(input, encryption, _limitToContents(input, tmpSubDocumentLength));
        }
    }
    internal override void parse(WP3Listener listener)
    {
        if (getSubGroup() <= WP3_HEADER_FOOTER_GROUP_FOOTER_B)
        {
            listener.headerFooterGroup(getSubGroup(), m_definition, m_subDocument);
        }
    }
}

