// Ported from libwpd (src/lib/WP5SingleByteFunction.h, WP5SingleByteFunction.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP5SingleByteFunction : WP5Part
{
    internal static WP5SingleByteFunction constructSingleByteFunction(IRvngInputStream _unnamed0, WpdEncryption _unnamed1, byte groupID)
    {
        switch (groupID)
        {
        case 0x8c:
        case 0x90:
        case 0x99:
            return new WP5EOLFunction();

        case 0x93:
        case 0x94:
        case 0x95:
            return new WP5SpaceFunction();

        case 0xa0:
            return new WP5HardSpaceFunction();

        case 0xa9:
        case 0xaa:
        case 0xab:
            return new WP5HyphenFunction();

        case 0xac:
        case 0xad:
        case 0xae:
            return new WP5SoftHyphenFunction();

        default:

            return null;
        }
    }
}

internal class WP5EOLFunction : WP5SingleByteFunction
{
    internal override void parse(WP5Listener listener)
    {
        listener.insertEOL();
    }
}

internal class WP5SpaceFunction : WP5SingleByteFunction
{
    internal override void parse(WP5Listener listener)
    {
        listener.insertCharacter((uint) ' ');
    }
}

internal class WP5HardSpaceFunction : WP5SingleByteFunction
{
    internal override void parse(WP5Listener listener)
    {
        listener.insertCharacter((uint) 0xa0);
    }
}

internal class WP5HyphenFunction : WP5SingleByteFunction
{
    internal override void parse(WP5Listener listener)
    {
        listener.insertCharacter((uint) '-');
    }
}

internal class WP5SoftHyphenFunction : WP5SingleByteFunction
{
    internal override void parse(WP5Listener listener)
    {
        listener.insertCharacter((uint) 0xad);
    }
}

