// Ported from libwpd (src/lib/WP6FixedLengthGroup.h, WP6FixedLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002-2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// First pass produced by a script, then fixed by hand.
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

#nullable disable
#pragma warning disable
using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using static Majorsilence.Wpd.Defs;
using static Majorsilence.Wpd.Cxx;
using static Majorsilence.Wpd.WP6FileStructure;

namespace Majorsilence.Wpd;


internal abstract class WP6FixedLengthGroup : WP6Part
{
    internal byte m_group;
    internal byte getGroup()
    {
        return m_group;
    }
    internal WP6FixedLengthGroup(byte groupID)
    {
        m_group = groupID;

    }
    internal static WP6FixedLengthGroup constructFixedLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID)
    {
        switch (groupID)
        {
        case WP6_TOP_EXTENDED_CHARACTER:
            return new WP6ExtendedCharacterGroup(input, encryption, groupID);

        case WP6_TOP_UNDO_GROUP:
            return new WP6UndoGroup(input, encryption, groupID);

        case WP6_TOP_ATTRIBUTE_ON:
            return new WP6AttributeOnGroup(input, encryption, groupID);

        case WP6_TOP_ATTRIBUTE_OFF:
            return new WP6AttributeOffGroup(input, encryption, groupID);

        case WP6_TOP_HIGHLIGHT_ON:
            return new WP6HighlightOnGroup(input, encryption, groupID);

        case WP6_TOP_HIGHLIGHT_OFF:
            return new WP6HighlightOffGroup(input, encryption, groupID);


        default:
            return new WP6UnsupportedFixedLengthGroup(input, encryption, groupID);
        }
    }
    internal static bool isGroupConsistent(IRvngInputStream input, WpdEncryption encryption, byte groupID)
    {
        if (groupID == (byte)0xFF)
            return false;

        int startPosition = (int)(input.Tell());

        try
        {
            uint size = WP6_FIXED_LENGTH_FUNCTION_GROUP_SIZE[(byte)groupID-0xF0];
            if (input.Seek((startPosition + size - 2), RvngSeek.Set) != 0 || input.IsEnd)
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (input.IsEnd || groupID != Wpx.U8(input, encryption))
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

        if (m_group >= 0xF0 && m_group < 0xFF)
        {
            int size = WP6_FIXED_LENGTH_FUNCTION_GROUP_SIZE[m_group-0xF0];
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

