// Ported from libwpd (src/lib/WP5Part.h, WP5Part.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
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


internal abstract class WP5Part
{
    internal static WP5Part constructPart(IRvngInputStream input, WpdEncryption encryption, byte readVal)
    {
        if (readVal >= (byte)0x80 && readVal <= (byte)0xBF)
        {



            return WP5SingleByteFunction.constructSingleByteFunction(input, encryption, readVal);
        }
        else if (readVal >= (byte)0xC0 && readVal <= (byte)0xCF)
        {


            if (!WP5FixedLengthGroup.isGroupConsistent(input, encryption, readVal))
            {

                return null;
            }

            return WP5FixedLengthGroup.constructFixedLengthGroup(input, encryption, readVal);
        }
        else if (readVal >= (byte)0xD0)
        {



            if (!WP5VariableLengthGroup.isGroupConsistent(input, encryption, readVal))
            {

                return null;
            }

            return WP5VariableLengthGroup.constructVariableLengthGroup(input, encryption, readVal);
        }



        return null;
    }
    internal abstract void parse(WP5Listener listener);
}

