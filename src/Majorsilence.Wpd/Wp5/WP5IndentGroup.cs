// Ported from libwpd (src/lib/WP5IndentGroup.h, WP5IndentGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2007 Novell, Inc. (http://www.novell.com)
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


internal class WP5IndentGroup : WP5FixedLengthGroup
{
    internal byte m_indentType;
    internal double m_indentPosition;
    internal WP5IndentGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        m_indentType = 0;
        m_indentPosition = 0.0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_indentType = Wpx.U8(input, encryption);
        input.Seek(4, RvngSeek.Current);
        ushort tmpIndentWPU = Wpx.U16(input, encryption);
        m_indentPosition = (double)tmpIndentWPU/(double)WPX_NUM_WPUS_PER_INCH;
    }
    internal override void parse(WP5Listener listener)
    {
        listener.insertIndent(m_indentType, m_indentPosition);
    }
}

