// Ported from libwpd (src/lib/WP6SingleByteFunction.h, WP6SingleByteFunction.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP6SingleByteFunction : WP6Part
{
    internal static WP6SingleByteFunction constructSingleByteFunction(IRvngInputStream _unnamed0, WpdEncryption _unnamed1, byte groupID)
    {
        switch (groupID)
        {
        case WP6_TOP_SOFT_EOL:
        case WP6_TOP_SOFT_EOL_AT_EOC:
        case WP6_TOP_SOFT_EOL_AT_EOC_AT_EOP:
        case WP6_TOP_SOFT_SPACE:
            return new WP6SpaceFunction();

        case WP6_TOP_HARD_SPACE:
            return new WP6HardSpaceFunction();

        case WP6_TOP_SOFT_HYPHEN_IN_LINE:
        case WP6_TOP_SOFT_HYPHEN_AT_EOL:
            return new WP6SoftHyphenFunction();

        case WP6_TOP_HARD_HYPHEN:
            return new WP6HyphenFunction();

        case WP6_TOP_HARD_EOL:
        case WP6_TOP_HARD_EOL_AT_EOC:
        case WP6_TOP_HARD_EOL_AT_EOC_AT_EOP:
        case WP6_TOP_DORMANT_HARD_RETURN:
        case WP6_TOP_DELETABLE_HARD_EOL:
        case WP6_TOP_DELETABLE_HARD_EOL_AT_EOC:
        case WP6_TOP_DELETABLE_HARD_EOL_AT_EOC_AT_EOP:
            return new WP6EOLFunction();

        case WP6_TOP_TABLE_OFF_AT_EOC:
        case WP6_TOP_TABLE_OFF:
            return new WP6TableOffFunction();

        case WP6_TOP_TABLE_OFF_AT_EOC_AT_EOP:
            return new WP6TableOffAtSoftEOPFunction();

        case WP6_TOP_TABLE_ROW_AT_EOC:
        case WP6_TOP_TABLE_ROW:
            return new WP6TableRowFunction();

        case WP6_TOP_TABLE_ROW_AT_HARD_EOC:
            return new WP6TableRowAtEOCFunction();

        case WP6_TOP_TABLE_ROW_AT_EOC_AT_EOP:
            return new WP6TableRowAtSoftEOPFunction();

        case WP6_TOP_TABLE_ROW_AT_HARD_EOP:
        case WP6_TOP_TABLE_ROW_AT_HARD_EOC_AT_HARD_EOP:
            return new WP6TableRowAtEOPFunction();

        case WP6_TOP_TABLE_CELL:
            return new WP6TableCellFunction();

        case WP6_TOP_HARD_EOC:
        case WP6_TOP_HARD_EOC_AT_EOP:
        case WP6_TOP_DELETABLE_HARD_EOC:
        case WP6_TOP_DELETABLE_HARD_EOC_AT_EOP:
            return new WP6EOCFunction();

        case WP6_TOP_HARD_EOP:
        case WP6_TOP_DELETABLE_HARD_EOP:
            return new WP6EOPFunction();


        default:

            return null;
        }
    }
}

internal class WP6SpaceFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertCharacter((uint) ' ');
    }
}

internal class WP6HardSpaceFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertCharacter((uint) 0xa0);
    }
}

internal class WP6EOLFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertEOL();
    }
}

internal class WP6EOCFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertBreak(WPX_COLUMN_BREAK);
    }
}

internal class WP6EOPFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertBreak(WPX_PAGE_BREAK);
    }
}

internal class WP6SoftEOPFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertBreak(WPX_SOFT_PAGE_BREAK);
    }
}

internal class WP6SoftHyphenFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertCharacter((uint) 0xad);
    }
}

internal class WP6HyphenFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertCharacter((uint) '-');
    }
}

internal class WP6TableOffFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.endTable();
    }
}

internal class WP6TableCellFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
        listener.insertCell(1, 1, 0x00, null, null, tmpCellBorderColor, WpxVerticalAlignment.Top, false, 0x00000000);
    }
}

internal class WP6TableRowFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertRow(0x0000, true, false);
        RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
        listener.insertCell(1, 1, 0x00, null, null, tmpCellBorderColor, WpxVerticalAlignment.Top, false, 0x00000000);
    }
}

internal class WP6TableOffAtSoftEOPFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.endTable();
        listener.insertBreak(WPX_SOFT_PAGE_BREAK);
    }
}

internal class WP6TableRowAtSoftEOPFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertRow(0x0000, true, false);
        RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
        listener.insertCell(1, 1, 0x00, null, null, tmpCellBorderColor, WpxVerticalAlignment.Top, false, 0x00000000);
        listener.insertBreak(WPX_SOFT_PAGE_BREAK);
    }
}

internal class WP6TableRowAtEOPFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertRow(0x0000, true, false);
        RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
        listener.insertCell(1, 1, 0x00, null, null, tmpCellBorderColor, WpxVerticalAlignment.Top, false, 0x00000000);
        listener.insertBreak(WPX_PAGE_BREAK);
    }
}

internal class WP6TableRowAtEOCFunction : WP6SingleByteFunction
{
    internal override void parse(WP6Listener listener)
    {
        listener.insertRow(0x0000, true, false);
        RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
        listener.insertCell(1, 1, 0x00, null, null, tmpCellBorderColor, WpxVerticalAlignment.Top, false, 0x00000000);
        listener.insertBreak(WPX_COLUMN_BREAK);
    }
}

