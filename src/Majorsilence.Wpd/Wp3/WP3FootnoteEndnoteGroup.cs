// Ported from libwpd (src/lib/WP3FootnoteEndnoteGroup.h, WP3FootnoteEndnoteGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3FootnoteEndnoteGroup : WP3VariableLengthGroup
{
    internal WP3SubDocument m_subDocument;
    internal WP3FootnoteEndnoteGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        int tmpSizeOfNote = getSize() - 8;
        input.Seek(25, RvngSeek.Current);
        tmpSizeOfNote -= 25;
        uint tmpNumOfPages = Wpx.U16(input, encryption, true);
        tmpSizeOfNote -= 2;
        input.Seek(4*tmpNumOfPages, RvngSeek.Current);
        tmpSizeOfNote -= (int)(4*tmpNumOfPages);
        uint tmpNumBreakTableEntries = Wpx.U16(input, encryption, true);
        tmpSizeOfNote -= 2;
        input.Seek(6*tmpNumBreakTableEntries, RvngSeek.Current);
        tmpSizeOfNote -= (int)(6*tmpNumBreakTableEntries);





        if (tmpSizeOfNote > 0)
            m_subDocument = new WP3SubDocument(input, encryption, (uint)tmpSizeOfNote);
    }
    internal override void parse(WP3Listener listener)
    {
        switch (getSubGroup())
        {
        case WP3_FOOTNOTE_ENDNOTE_GROUP_FOOTNOTE_FUNCTION:
            listener.insertNote(WpxNoteType.Footnote, m_subDocument);
            break;
        case WP3_FOOTNOTE_ENDNOTE_GROUP_ENDNOTE_FUNCTION:
            listener.insertNote(WpxNoteType.Endnote, m_subDocument);
            break;
        default:
            break;
        }
    }
}

