// Ported from libwpd (src/lib/WP42MultiByteFunctionGroup.h, WP42MultiByteFunctionGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (c) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal abstract class WP42MultiByteFunctionGroup : WP42Part
{
    internal byte m_group;
    internal byte getGroup()
    {
        return m_group;
    }
    internal WP42MultiByteFunctionGroup(byte group)
    {
        m_group = group;

    }
    internal static WP42MultiByteFunctionGroup constructMultiByteFunctionGroup(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        switch (group)
        {
        case WP42_MARGIN_RESET_GROUP:
            return new WP42MarginResetGroup(input, encryption, group);
        case WP42_SUPPRESS_PAGE_CHARACTERISTICS_GROUP:
            return new WP42SuppressPageCharacteristicsGroup(input, encryption, group);
        case WP42_HEADER_FOOTER_GROUP:
            return new WP42HeaderFooterGroup(input, encryption, group);
        case WP42_EXTENDED_CHARACTER_GROUP:
            return new WP42ExtendedCharacterGroup(input, encryption, group);
        case WP42_DEFINE_COLUMNS_OLD_GROUP:
        case WP42_DEFINE_COLUMNS_NEW_GROUP:
            return new WP42DefineColumnsGroup(input, encryption, group);
        default:

            return new WP42UnsupportedMultiByteFunctionGroup(input, encryption, group);
        }
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        _readContents(input, encryption);


        while (!input.IsEnd && (Wpx.U8(input, encryption) != m_group))
        {
        }
    }
    internal abstract void _readContents(IRvngInputStream input, WpdEncryption encryption);
}

