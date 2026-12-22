// Ported from libwpd (src/lib/WP6HighlightGroup.h, WP6HighlightGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP6HighlightGroup : WP6FixedLengthGroup
{
    internal RgbsColor m_color = new();
    internal RgbsColor getColor()
    {
        return m_color;
    }
    internal WP6HighlightGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(groupID)
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        m_color.m_r = Wpx.U8(input, encryption);
        m_color.m_g = Wpx.U8(input, encryption);
        m_color.m_b = Wpx.U8(input, encryption);
        m_color.m_s = Wpx.U8(input, encryption);
    }
}

internal class WP6HighlightOnGroup : WP6HighlightGroup
{
    internal WP6HighlightOnGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(input, encryption, groupID)
    {

    }
    internal override void parse(WP6Listener listener)
    {
        listener.highlightChange(true, getColor());
    }
}

internal class WP6HighlightOffGroup : WP6HighlightGroup
{
    internal WP6HighlightOffGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID) : base(input, encryption, groupID)
    {

    }
    internal override void parse(WP6Listener listener)
    {
        listener.highlightChange(false, getColor());
    }
}

