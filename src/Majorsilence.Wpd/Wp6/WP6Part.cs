// Ported from libwpd (src/lib/WP6Part.h, WP6Part.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal abstract class WP6Part
{
    internal static WP6Part constructPart(IRvngInputStream input, WpdEncryption encryption, byte readVal)
    {
        if (readVal >= (byte)0x80 && readVal <= (byte)0xCF)
        {

            return WP6SingleByteFunction.constructSingleByteFunction(input, encryption, readVal);
        }
        else if (readVal >= (byte)0xD0 && readVal <= (byte)0xEF)
        {
            if (!WP6VariableLengthGroup.isGroupConsistent(input, encryption, readVal))
            {

                return null;
            }

            return WP6VariableLengthGroup.constructVariableLengthGroup(input, encryption, readVal);
        }

        else if (readVal >= (byte)0xF0 && readVal < (byte)0xFF)
        {
            if (!WP6FixedLengthGroup.isGroupConsistent(input, encryption, readVal))
            {

                return null;
            }

            return WP6FixedLengthGroup.constructFixedLengthGroup(input, encryption, readVal);
        }
        else



        return null;
    }
    internal abstract void parse(WP6Listener listener);
}

