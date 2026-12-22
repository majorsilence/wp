// Ported from libwpd (src/lib/WP3EndOfLinePageGroup.h, WP3EndOfLinePageGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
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


internal class WP3EndOfLinePageGroup : WP3VariableLengthGroup
{
    internal WP3EndOfLinePageGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void parse(WP3Listener listener)
    {
        switch (getSubGroup())
        {
        case 0x00:
            listener.insertCharacter((uint) ' ');
            break;
        case 0x01:
            listener.insertCharacter((uint) ' ');
            break;
        case 0x02:
            listener.insertEOL();
            break;
        case 0x03:
            listener.insertEOL();
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x04:
            listener.insertEOL();
            break;
        case 0x05:
            listener.insertBreak(WPX_PAGE_BREAK);
            break;
        case 0x06:
            listener.insertEOL();
            break;
        case 0x07:
            listener.insertBreak(WPX_PAGE_BREAK);
            break;
        case 0x08:
            listener.insertBreak(WPX_COLUMN_BREAK);
            break;
        case 0x09:
            listener.insertBreak(WPX_COLUMN_BREAK);
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x0A:
            listener.insertEOL();
            break;
        case 0x0B:
            listener.insertEOL();
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x0C:
            listener.insertCharacter((uint) '-');
            break;
        case 0x0D:
            listener.insertCharacter((uint) '-');
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x0E:
            listener.insertCharacter((uint) 0xad);
            break;
        case 0x0F:
            listener.insertCharacter((uint) 0xad);
            break;
        case 0x10:
            break;
        case 0x11:
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x12:
            break;
        case 0x13:
            break;
        case 0x14:
            listener.insertBreak(WPX_COLUMN_BREAK);
            break;
        case 0x15:
            listener.insertBreak(WPX_COLUMN_BREAK);
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x16:
            listener.closeCell();
            break;
        case 0x17:
            break;
        case 0x18:
            listener.closeRow();
            break;
        case 0x19:
            listener.closeRow();
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x1A:
            listener.closeRow();
            listener.endTable();
            break;
        case 0x1B:
            listener.closeRow();
            listener.endTable();
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x1C:
            listener.closeRow();
            break;
        case 0x1D:
            listener.closeRow();
            listener.insertBreak(WPX_SOFT_PAGE_BREAK);
            break;
        case 0x1E:
            break;
        case 0x1F:
            break;
        default:
            break;
        }
    }
}

