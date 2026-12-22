// Ported from libwpd (src/lib/WP1Part.h, WP1Part.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2003-2004 Marc Maurer (uwog@uwog.net)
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


internal abstract class WP1Part
{
    internal static WP1Part constructPart(IRvngInputStream input, WpdEncryption encryption, byte readVal)
    {
        if (((byte)0xC0 > readVal) || ((byte)0xFE < readVal))
        {

            return null;
        }
        else if (WP1FileStructure.WP1_FUNCTION_GROUP_SIZE[readVal-0xC0] == -1)
        {


            if (!WP1VariableLengthGroup.isGroupConsistent(input, encryption, readVal))
            {

                return null;
            }

            return WP1VariableLengthGroup.constructVariableLengthGroup(input, encryption, readVal);
        }
        else
        {

            return WP1FixedLengthGroup.constructFixedLengthGroup(input, encryption, readVal);
        }
    }
    internal abstract void parse(WP1Listener listener);
}

