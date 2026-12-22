// Ported from libwpd (src/lib/WP5FixedLengthGroup.h, WP5FixedLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004-2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal abstract class WP5FixedLengthGroup : WP5Part
{
    internal byte m_group;
    internal byte getGroup()
    {
        return m_group;
    }
    internal WP5FixedLengthGroup(byte groupID)
    {
        m_group = groupID;

    }
    internal static WP5FixedLengthGroup constructFixedLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID)
    {
        switch (groupID)
        {
        case WP5_TOP_EXTENDED_CHARACTER:
            return new WP5ExtendedCharacterGroup(input, encryption, groupID);

        case WP5_TOP_TAB_GROUP:
            return new WP5TabGroup(input, encryption, groupID);

        case WP5_TOP_INDENT_GROUP:
            return new WP5IndentGroup(input, encryption, groupID);

        case WP5_TOP_ATTRIBUTE_ON:
            return new WP5AttributeOnGroup(input, encryption, groupID);

        case WP5_TOP_ATTRIBUTE_OFF:
            return new WP5AttributeOffGroup(input, encryption, groupID);


        default:
            return new WP5UnsupportedFixedLengthGroup(input, encryption, groupID);
        }
    }
    internal static bool isGroupConsistent(IRvngInputStream input, WpdEncryption encryption, byte groupID)
    {
        int startPosition = (int)(input.Tell());

        try
        {
            int size = WP5FileStructure.WP5_FIXED_LENGTH_FUNCTION_GROUP_SIZE[groupID-0xC0];
            if ((input.Seek((startPosition + size - 2), RvngSeek.Set)) != 0 || input.IsEnd)
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (groupID != Wpx.U8(input, encryption))
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }

            input.Seek(startPosition, RvngSeek.Set);
            return true;
        }
        catch (Exception)
        {
            input.Seek(startPosition, RvngSeek.Set);
            return false;
        }
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        int startPosition = (int)(input.Tell());
        _readContents(input, encryption);

        if (m_group >= 0xC0 && m_group <= 0xCF)
        {
            int size = WP5FileStructure.WP5_FIXED_LENGTH_FUNCTION_GROUP_SIZE[m_group-0xC0];
            input.Seek((startPosition + size - 2), RvngSeek.Set);
            if (m_group != Wpx.U8(input, encryption))
            {

                throw new WpdFileException();
            }
        }
        else
            throw new WpdFileException();
    }
    internal abstract void _readContents(IRvngInputStream input, WpdEncryption encryption);
}

