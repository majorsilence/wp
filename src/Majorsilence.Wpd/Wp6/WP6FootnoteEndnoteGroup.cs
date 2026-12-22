// Ported from libwpd (src/lib/WP6FootnoteEndnoteGroup.h, WP6FootnoteEndnoteGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal class WP6FootnoteEndnoteGroup : WP6VariableLengthGroup
{
    internal WP6FootnoteEndnoteGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
    internal override void parse(WP6Listener listener)
    {
        switch (getSubGroup())
        {
        case WP6_FOOTNOTE_ENDNOTE_GROUP_FOOTNOTE_ON:
        case WP6_FOOTNOTE_ENDNOTE_GROUP_ENDNOTE_ON:
            if (getNumPrefixIDs() < 1)
                throw new WpdParseException();
            listener.noteOn(getPrefixIDs()[0]);
            break;
        case WP6_FOOTNOTE_ENDNOTE_GROUP_FOOTNOTE_OFF:
            listener.noteOff(WpxNoteType.Footnote);
            break;
        case WP6_FOOTNOTE_ENDNOTE_GROUP_ENDNOTE_OFF:
            listener.noteOff(WpxNoteType.Endnote);
            break;
        default:
            break;
        }
    }
}

