// Ported from libwpd (src/lib/WP42HeaderFooterGroup.h, WP42HeaderFooterGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP42HeaderFooterGroup : WP42MultiByteFunctionGroup
{
    internal byte m_definition;
    internal WP42SubDocument m_subDocument;
    internal WP42HeaderFooterGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_definition = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        input.Seek(4, RvngSeek.Current);
        int tmpStartPosition = (int)(input.Tell());
        while (!input.IsEnd && Wpx.U8(input, encryption) != 0xD1)
        {
        }
        input.Seek(-3, RvngSeek.Current);
        int tmpSubDocumentSize = 0;
        if (Wpx.U8(input, encryption) == 0xFF)
            tmpSubDocumentSize = (int)(input.Tell() - tmpStartPosition - 1);

        input.Seek(1, RvngSeek.Current);
        m_definition = Wpx.U8(input, encryption);
        input.Seek(tmpStartPosition, RvngSeek.Set);
        if (tmpSubDocumentSize > 2)
            m_subDocument = new WP42SubDocument(input, encryption, (uint)tmpSubDocumentSize);
    }
    internal override void parse(WP42Listener listener)
    {
        listener.headerFooterGroup(m_definition, m_subDocument);
    }
}

