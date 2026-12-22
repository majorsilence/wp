// Ported from libwpd (src/lib/WP42ExtendedCharacterGroup.h, WP42ExtendedCharacterGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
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


internal class WP42ExtendedCharacterGroup : WP42MultiByteFunctionGroup
{
    internal byte m_extendedCharacter;
    internal WP42ExtendedCharacterGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_extendedCharacter = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_extendedCharacter = Wpx.U8(input, encryption);
    }
    internal override void parse(WP42Listener listener)
    {
         int len = WpdCharMaps.ExtendedCharacterWP42ToUCS4(m_extendedCharacter, out uint[] chars);

        for (int i = 0; i < len; i++)
            listener.insertCharacter(chars[i]);
    }
}

