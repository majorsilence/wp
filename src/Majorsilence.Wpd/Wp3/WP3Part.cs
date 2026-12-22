// Ported from libwpd (src/lib/WP3Part.h, WP3Part.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004-2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal abstract class WP3Part
{
    internal static WP3Part constructPart(IRvngInputStream input, WpdEncryption encryption, byte readVal)
    {
        if (readVal >= (byte)0x80 && readVal <= (byte)0xBF)
        {


            return WP3SingleByteFunction.constructSingleByteFunction(input, encryption, readVal);
        }
        else if (readVal >= (byte)0xC0 && readVal <= (byte)0xCF)
        {


            if (!WP3FixedLengthGroup.isGroupConsistent(input, encryption, readVal))
            {

                return null;
            }

            return WP3FixedLengthGroup.constructFixedLengthGroup(input, encryption, readVal);
        }
        else if (readVal >= (byte)0xD0 && readVal <= (byte)0xEF)
        {


            if (!WP3VariableLengthGroup.isGroupConsistent(input, encryption, readVal))
            {

                return null;
            }

            return WP3VariableLengthGroup.constructVariableLengthGroup(input, encryption, readVal);
        }


        return null;
    }
    internal abstract void parse(WP3Listener listener);
}

