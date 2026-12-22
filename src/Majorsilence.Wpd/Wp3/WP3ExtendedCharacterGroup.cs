// Ported from libwpd (src/lib/WP3ExtendedCharacterGroup.h, WP3ExtendedCharacterGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2004 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2002 Ariya Hidayat <ariyahidayat@yahoo.de>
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


internal class WP3ExtendedCharacterGroup : WP3FixedLengthGroup
{
    internal byte m_macCharacter;
    internal byte m_characterSet;
    internal byte m_character;
    internal WP3ExtendedCharacterGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_macCharacter = 0;
        m_characterSet = 0;
        m_character = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_macCharacter = Wpx.U8(input, encryption);
        m_characterSet = Wpx.U8(input, encryption);
        m_character = Wpx.U8(input, encryption);
    }
    internal override void parse(WP3Listener listener)
    {
        if (m_macCharacter >= 0x20)
        {
            listener.insertCharacter(WpdCharMaps.MacRoman(m_macCharacter - 0x20));
        }
        else if ((m_characterSet != 0xFF) || ((m_character != 0xFE) && (m_character != 0xFF)))
        {
             int len = WpdCharMaps.ExtendedCharacterWP5ToUCS4(m_character,
                                                 m_characterSet, out uint[] chars);
            int i;

            for (i = 0; i < len; i++)
                listener.insertCharacter(chars[i]);
        }
    }
}

