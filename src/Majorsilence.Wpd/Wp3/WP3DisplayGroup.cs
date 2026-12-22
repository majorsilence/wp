// Ported from libwpd (src/lib/WP3DisplayGroup.h, WP3DisplayGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3DisplayGroup : WP3VariableLengthGroup
{
    internal string m_noteReference = "";
    internal string m_pageNumber = "";
    internal WP3DisplayGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP3_DISPLAY_GROUP_INSERT_PAGE_NUMBER:
            input.Seek(4, RvngSeek.Current);
            m_pageNumber = Wpx.ReadPascalString(input, encryption);
            break;
        case WP3_DISPLAY_GROUP_INSERT_FOOTNOTE_NUMBER:
        case WP3_DISPLAY_GROUP_INSERT_ENDNOTE_NUMBER:
            input.Seek(4, RvngSeek.Current);
            m_noteReference = Wpx.ReadPascalString(input, encryption);
            break;
        default:
            break;
        }
    }
    internal override void parse(WP3Listener listener)
    {
        switch (getSubGroup())
        {
        case WP3_DISPLAY_GROUP_INSERT_PAGE_NUMBER:
            listener.insertPageNumber(m_pageNumber);
            break;
        case WP3_DISPLAY_GROUP_INSERT_FOOTNOTE_NUMBER:
        case WP3_DISPLAY_GROUP_INSERT_ENDNOTE_NUMBER:
            listener.insertNoteReference(m_noteReference);
            break;
        default:
            break;
        }
    }
}

