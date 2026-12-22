// Ported from libwpd (src/lib/WP1FootnoteEndnoteGroup.h, WP1FootnoteEndnoteGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP1FootnoteEndnoteGroup : WP1VariableLengthGroup
{
    internal WpxNoteType m_noteType;
    internal ushort m_noteNumber;
    internal WP1SubDocument m_subDocument;
    internal WP1FootnoteEndnoteGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_noteType = WpxNoteType.Footnote;
        m_noteNumber = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        int tmpSubDocumentSize = (int)(getSize() - 29);
        byte tmpNoteDefinition = Wpx.U8(input, encryption);
        if ((tmpNoteDefinition & 0x02) != 0)
        {
            m_noteType = WpxNoteType.Endnote;
            tmpSubDocumentSize = (int)(getSize() - 27);
        }

        m_noteNumber = Wpx.U16(input, encryption, true);
        input.Seek(getSize() - tmpSubDocumentSize - 3, RvngSeek.Current);


        if (tmpSubDocumentSize > 0)
            m_subDocument = new WP1SubDocument(input, encryption, (uint)(tmpSubDocumentSize));
    }
    internal override void parse(WP1Listener listener)
    {
        listener.insertNote(m_noteType, m_subDocument);
    }
}

