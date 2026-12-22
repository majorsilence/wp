// Ported from libwpd (src/lib/WP5FootnoteEndnoteGroup.h, WP5FootnoteEndnoteGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP5FootnoteEndnoteGroup : WP5VariableLengthGroup
{
    internal WP5SubDocument m_subDocument;
    internal string m_noteReference = "";
    internal WP5FootnoteEndnoteGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        int tmpSizeOfNote = getSize() - 8;
        byte tmpFlags = Wpx.U8(input, encryption);
        tmpSizeOfNote -= 1;
        int tmpNumOfNote = Wpx.U16(input, encryption);
        tmpSizeOfNote -= 2;
        if (getSubGroup() == WP5_FOOTNOTE_ENDNOTE_GROUP_FOOTNOTE)
        {
            int tmpNumOfAdditionalPages = Wpx.U8(input, encryption);
            tmpSizeOfNote -= 1;
            input.Seek(2*(tmpNumOfAdditionalPages+1) + 9, RvngSeek.Current);
            tmpSizeOfNote -= 2*(tmpNumOfAdditionalPages+1) + 9;
        }
        else
        {
            input.Seek(4, RvngSeek.Current);
            tmpSizeOfNote -= 4;
        }

        if (tmpSizeOfNote > 0)
            m_subDocument = new WP5SubDocument(input, encryption, (uint)tmpSizeOfNote);
        if ((tmpFlags & 0x80) != 0)
            m_noteReference = sprintf("%c", tmpNumOfNote);
        else
            m_noteReference = sprintf("%i", tmpNumOfNote);
    }
    internal override void parse(WP5Listener listener)
    {
        listener.insertNoteReference(m_noteReference);
        switch (getSubGroup())
        {
        case WP5_FOOTNOTE_ENDNOTE_GROUP_FOOTNOTE:
            listener.insertNote(WpxNoteType.Footnote, m_subDocument);
            break;
        case WP5_FOOTNOTE_ENDNOTE_GROUP_ENDNOTE:
            listener.insertNote(WpxNoteType.Endnote, m_subDocument);
            break;
        default:
            break;
        }
    }
}

