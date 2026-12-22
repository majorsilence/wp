// Ported from libwpd (src/lib/WP6SetNumberGroup.h, WP6SetNumberGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6SetNumberGroup : WP6VariableLengthGroup
{
    internal byte m_countOfLevelNumbersSetting;
    internal byte m_startingLevelNumber;
    internal ushort m_countNumbers;
    internal WP6SetNumberGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_countOfLevelNumbersSetting = 0x00;
        m_startingLevelNumber = 0x00;
        m_countNumbers = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP6_SET_NUMBER_GROUP_SET_PAGE_NUMBER:
            m_countOfLevelNumbersSetting = Wpx.U8(input, encryption);
            m_startingLevelNumber = Wpx.U8(input, encryption);
            m_countNumbers = Wpx.U16(input, encryption);

            break;
        default:
            break;
        }
    }
    internal override void parse(WP6Listener listener)
    {
        switch (getSubGroup())
        {
        case WP6_SET_NUMBER_GROUP_SET_PAGE_NUMBER:
            listener.setPageNumber(m_countNumbers);
            break;
        default:
            break;
        }
    }
}

