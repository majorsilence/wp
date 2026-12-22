// Ported from libwpd (src/lib/WP6VariableLengthGroup.h, WP6VariableLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal abstract class WP6VariableLengthGroup_SubGroup
{
    internal abstract void parse(WP6Listener listener, byte numPrefixIDs, ushort[] prefixIDs);
}

internal abstract class WP6VariableLengthGroup : WP6Part
{
    internal byte m_subGroup;
    internal ushort m_size;
    internal byte m_flags;
    internal List<ushort> m_prefixIDs = new();
    internal ushort m_sizeNonDeletable;
    internal ushort m_sizeDeletable;
    internal virtual void _readContents(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
    internal byte getSubGroup()
    {
        return m_subGroup;
    }
    internal ushort getSize()
    {
        return m_size;
    }
    internal byte getFlags()
    {
        return m_flags;
    }
    internal byte getNumPrefixIDs()
    {
        return (byte)(m_prefixIDs.Count);;
    }
    internal ushort[] getPrefixIDs()
    {
        return m_prefixIDs.ToArray();
    }
    internal ushort getSizeNonDeletable()
    {
        return m_sizeNonDeletable;
    }
    internal ushort getSizeDeletable()
    {
        return m_sizeDeletable;
    }
    internal WP6VariableLengthGroup()
    {
        m_subGroup = 0;
        m_size = 0;
        m_flags = 0;
        m_sizeNonDeletable = 0;
        m_sizeDeletable = 0;

    }
    internal static WP6VariableLengthGroup constructVariableLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte groupID)
    {
        switch (groupID)
        {
        case WP6_TOP_NUMBERING_METHOD_GROUP:
            return new WP6NumberingMethodGroup(input, encryption);
        case WP6_TOP_SET_NUMBER_GROUP:
            return new WP6SetNumberGroup(input, encryption);
        case WP6_TOP_PAGE_GROUP:
            return new WP6PageGroup(input, encryption);
        case WP6_TOP_EOL_GROUP:
            return new WP6EOLGroup(input, encryption);
        case WP6_TOP_CHARACTER_GROUP:
            return new WP6CharacterGroup(input, encryption);
        case WP6_TOP_COLUMN_GROUP:
            return new WP6ColumnGroup(input, encryption);
        case WP6_TOP_PARAGRAPH_GROUP:
            return new WP6ParagraphGroup(input, encryption);
        case WP6_TOP_FOOTNOTE_ENDNOTE_GROUP:
            return new WP6FootnoteEndnoteGroup(input, encryption);
        case WP6_TOP_HEADER_FOOTER_GROUP:
            return new WP6HeaderFooterGroup(input, encryption);
        case WP6_TOP_DISPLAY_NUMBER_REFERENCE_GROUP:
            return new WP6DisplayNumberReferenceGroup(input, encryption);
        case WP6_TOP_STYLE_GROUP:
            return new WP6StyleGroup(input, encryption);
        case WP6_TOP_TAB_GROUP:
            return new WP6TabGroup(input, encryption);
        case WP6_TOP_BOX_GROUP:
            return new WP6BoxGroup(input, encryption);
        default:

            return new WP6UnsupportedVariableLengthGroup(input, encryption);
        }
    }
    internal static bool isGroupConsistent(IRvngInputStream input, WpdEncryption encryption, byte groupID)
    {
        int startPosition = (int)(input.Tell());

        try
        {
            input.Seek(1, RvngSeek.Current);
            ushort size = Wpx.U16(input, encryption);

            if (input.Seek((startPosition + size - 4), RvngSeek.Set) != 0 || input.IsEnd)
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (size != Wpx.U16(input, encryption))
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

        m_subGroup = Wpx.U8(input, encryption);
        if ((m_size = Wpx.U16(input, encryption)) == 0)
            throw new WpdFileException();
        m_flags = Wpx.U8(input, encryption);

        if ((m_flags & WP6_VARIABLE_GROUP_PREFIX_ID_BIT) != 0)
        {
             size_t numPrefixIDs = Wpx.U8(input, encryption);
            if (numPrefixIDs > 0)
            {

                for (uint i = 0; i < numPrefixIDs; i++)
                {
                    m_prefixIDs.Add(Wpx.U16(input, encryption));
                }
            }
        }

        m_sizeNonDeletable = Wpx.U16(input, encryption);
        if (m_sizeNonDeletable > m_size || ((m_sizeNonDeletable & 0x8000)) != 0)
        {

            throw new WpdFileException();
        }

        int tmpPosition = (int)(input.Tell());
        input.Seek(m_sizeNonDeletable, RvngSeek.Current);
        m_sizeDeletable = (ushort)(startPosition + m_size - 4 - input.Tell());
        input.Seek(tmpPosition, RvngSeek.Set);



        _readContents(input, encryption);

        input.Seek((startPosition + m_size - 4), RvngSeek.Set);

        if (m_size != Wpx.U16(input, encryption))
        {

            throw new WpdFileException();
        }

        input.Seek((startPosition + m_size - 1), RvngSeek.Set);
    }
}

