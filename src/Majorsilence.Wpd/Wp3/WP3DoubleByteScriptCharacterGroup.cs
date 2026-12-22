// Ported from libwpd (src/lib/WP3DoubleByteScriptCharacterGroup.h, WP3DoubleByteScriptCharacterGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3DoubleByteScriptCharacterGroup : WP3FixedLengthGroup
{
    internal ushort m_scriptCharacter;
    internal WP3DoubleByteScriptCharacterGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_scriptCharacter = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_scriptCharacter = Wpx.U16(input, encryption, true);
    }
    internal override void parse(WP3Listener listener)
    {
        if (m_scriptCharacter != 0)
        {
             int len = WpdCharMaps.AppleWorldScriptToUCS4(m_scriptCharacter, out uint[] chars);
            for (int i = 0; i < len; i++)
                listener.insertCharacter(chars[i]);
        }
    }
}

