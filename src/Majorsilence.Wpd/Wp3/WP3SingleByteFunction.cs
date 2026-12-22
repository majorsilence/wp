// Ported from libwpd (src/lib/WP3SingleByteFunction.h, WP3SingleByteFunction.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP3SingleByteFunction : WP3Part
{
    internal static WP3SingleByteFunction constructSingleByteFunction(IRvngInputStream _unnamed0, WpdEncryption _unnamed1, byte groupID)
    {
        switch (groupID)
        {
        case 0x80:
            return new WP3EOLFunction();

        case 0x81:
            return new WP3EOPFunction();

        case 0x82:
            return new WP3CondensedTabFunction();

        case 0x83:
            return new WP3CondensedBackTabFunction();

        case 0x84:
            return new WP3CondensedIndentFunction();

        case 0x85:
            return new WP3CondensedLRIndentFunction();

        case 0x96:
            return new WP3HyphenFunction();

        case 0x97:
            return new WP3SoftHyphenFunction();

        case 0xa0:
            return new WP3HardSpaceFunction();

        default:

            return null;
        }
    }
}

internal class WP3HardSpaceFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.insertCharacter((uint) 0xa0);
    }
}

internal class WP3EOLFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.insertEOL();
    }
}

internal class WP3EOPFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.insertBreak(WPX_PAGE_BREAK);
    }
}

internal class WP3HyphenFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.insertCharacter((uint) '-');
    }
}

internal class WP3SoftHyphenFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.insertCharacter((uint) 0xad);
    }
}

internal class WP3CondensedTabFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.insertTab();
    }
}

internal class WP3CondensedBackTabFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.backTab();
    }
}

internal class WP3CondensedIndentFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.leftIndent();
    }
}

internal class WP3CondensedLRIndentFunction : WP3SingleByteFunction
{
    internal override void parse(WP3Listener listener)
    {
        listener.leftRightIndent();
    }
}

