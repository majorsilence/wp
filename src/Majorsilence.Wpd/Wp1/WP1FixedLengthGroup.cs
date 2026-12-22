// Ported from libwpd (src/lib/WP1FixedLengthGroup.h, WP1FixedLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP1FixedLengthGroup : WP1Part
{
    internal byte m_group;
    internal virtual void _readContents(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
    internal byte getGroup()
    {
        return m_group;
    }
    internal WP1FixedLengthGroup(byte group)
    {
        m_group = group;

    }
    internal static WP1FixedLengthGroup constructFixedLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        switch (group)
        {
        case WP1_MARGIN_RESET_GROUP:
            return new WP1MarginResetGroup(input, encryption, group);
        case WP1_TOP_MARGIN_SET_GROUP:
            return new WP1TopMarginGroup(input, encryption, group);
        case WP1_BOTTOM_MARGIN_SET_GROUP:
            return new WP1BottomMarginGroup(input, encryption, group);
        case WP1_LEFT_INDENT_GROUP:
            return new WP1LeftIndentGroup(input, encryption, group);
        case WP1_SUPPRESS_PAGE_CHARACTERISTICS_GROUP:
            return new WP1SuppressPageCharacteristicsGroup(input, encryption, group);
        case WP1_LEFT_RIGHT_INDENT_GROUP:
            return new WP1LeftRightIndentGroup(input, encryption, group);
        case WP1_FONT_ID_GROUP:
            return new WP1FontIdGroup(input, encryption, group);
        case WP1_MARGIN_RELEASE_GROUP:
            return new WP1MarginReleaseGroup(input, encryption, group);
        case WP1_CENTER_TEXT_GROUP:
            return new WP1CenterTextGroup(input, encryption, group);
        case WP1_FLUSH_RIGHT_GROUP:
            return new WP1FlushRightGroup(input, encryption, group);
        case WP1_EXTENDED_CHARACTER_GROUP:
            return new WP1ExtendedCharacterGroup(input, encryption, group);
        case WP1_POINT_SIZE_GROUP:
            return new WP1PointSizeGroup(input, encryption, group);
        case WP1_JUSTIFICATION_GROUP:
            return new WP1JustificationGroup(input, encryption, group);
        case WP1_SPACING_RESET_GROUP:
            return new WP1SpacingResetGroup(input, encryption, group);
        default:

            return new WP1UnsupportedFixedLengthGroup(input, encryption, group);
        }
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        int startPosition = (int)(input.Tell());

        if (m_group >= 0xC0 && m_group <= 0xFE)
        {
            int size = WP1FileStructure.WP1_FUNCTION_GROUP_SIZE[m_group-0xC0];
            if (size == -1)
                return;

            _readContents(input, encryption);

            input.Seek((startPosition + size - 2), RvngSeek.Set);
            if (m_group != Wpx.U8(input, encryption))
            {

                throw new WpdFileException();
            }
        }
        else
            throw new WpdFileException();
    }
}

