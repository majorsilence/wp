// Ported from libwpd (src/lib/WP6ExtendedCharacterGroup.h, WP6ExtendedCharacterGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal class WP6ExtendedCharacterGroup : WP6FixedLengthGroup
{
    internal byte m_character;
    internal byte m_characterSet;
    internal WP6ExtendedCharacterGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_character = 0;
        m_characterSet = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_character = Wpx.U8(input, encryption);
        m_characterSet = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener)
    {
        int len = WpdCharMaps.ExtendedCharacterWP6ToUCS4(m_character,
                                             m_characterSet, out var chars);
        int i;

        for (i = 0; i < len; i++)
            listener.insertCharacter(chars[i]);
    }
}

