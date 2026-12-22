// Ported from libwpd (src/lib/WP5TableEOPGroup.h, WP5TableEOPGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2004 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP5TableEOPGroup : WP5VariableLengthGroup
{
    internal WP5TableEOPGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {
        switch (getSubGroup())
        {
        case WP5_TABLE_EOP_GROUP_BEGINNING_OF_ROW_AT_EOP:
            break;
        case WP5_TABLE_EOP_GROUP_TABLE_OFF_AT_EOP:
            break;
        case WP5_TABLE_EOP_GROUP_BEGINNING_OF_ROW_AT_HARD_EOP:
            break;
        default:
            break;
        }
    }
    internal override void parse(WP5Listener listener)
    {
        switch (getSubGroup())
        {
        case WP5_TABLE_EOP_GROUP_BEGINNING_OF_ROW_AT_EOP:
            listener.insertRow(0, true, false);
            break;
        case WP5_TABLE_EOP_GROUP_TABLE_OFF_AT_EOP:
            listener.endTable();
            break;
        case WP5_TABLE_EOP_GROUP_BEGINNING_OF_ROW_AT_HARD_EOP:
            listener.insertRow(0, true, false);
            break;
        default:
            break;
        }
    }
}

