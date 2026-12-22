// Ported from libwpd (src/lib/WP3UndoGroup.h, WP3UndoGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3UndoGroup : WP3FixedLengthGroup
{
    internal byte m_undoType;
    internal ushort m_undoLevel;
    internal WP3UndoGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_undoType = 0;
        m_undoLevel = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_undoType = Wpx.U8(input, encryption);
        m_undoLevel = Wpx.U16(input, encryption, true);
    }
    internal override void parse(WP3Listener listener)
    {
        listener.undoChange(m_undoType, m_undoLevel);
    }
}

