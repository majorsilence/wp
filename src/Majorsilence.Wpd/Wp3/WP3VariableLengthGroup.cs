// Ported from libwpd (src/lib/WP3VariableLengthGroup.h, WP3VariableLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal abstract class WP3VariableLengthGroup : WP3Part
{
    internal byte m_subGroup;
    internal ushort m_size;
    internal int m_contentsEnd;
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
    internal WP3VariableLengthGroup()
    {
        m_subGroup = 0;
        m_size = 0;
        m_contentsEnd = 0;

    }
    internal static WP3VariableLengthGroup constructVariableLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        switch (group)
        {
        case WP3_PAGE_FORMAT_GROUP:
            return new WP3PageFormatGroup(input, encryption);
        case WP3_END_OF_LINE_PAGE_GROUP:
            return new WP3EndOfLinePageGroup(input, encryption);
        case WP3_MISCELLANEOUS_GROUP:
            return new WP3MiscellaneousGroup(input, encryption);
        case WP3_TABLES_GROUP:
            return new WP3TablesGroup(input, encryption);
        case WP3_FONT_GROUP:
            return new WP3FontGroup(input, encryption);
        case WP3_DEFINITION_GROUP:
            return new WP3DefinitionGroup(input, encryption);
        case WP3_HEADER_FOOTER_GROUP:
            return new WP3HeaderFooterGroup(input, encryption);
        case WP3_FOOTNOTE_ENDNOTE_GROUP:
            return new WP3FootnoteEndnoteGroup(input, encryption);
        case WP3_DISPLAY_GROUP:
            return new WP3DisplayGroup(input, encryption);
        case WP3_WINDOW_GROUP:
            return new WP3WindowGroup(input, encryption);
        default:

            return new WP3UnsupportedVariableLengthGroup(input, encryption);
        }
    }
    internal static bool isGroupConsistent(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        int startPosition = (int)(input.Tell());

        try
        {
            byte subGroup = Wpx.U8(input, encryption);
            ushort size = Wpx.U16(input, encryption, true);
            if (startPosition + size < startPosition)
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }

            if ((input.Seek((startPosition + size - 1), RvngSeek.Set)) != 0 || input.IsEnd)
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (size != Wpx.U16(input, encryption, true))
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (subGroup != Wpx.U8(input, encryption))
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (group != Wpx.U8(input, encryption))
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
    internal uint _limitToContents(IRvngInputStream input, uint length)
    {
         int left = (int)(m_contentsEnd - input.Tell());
        if (left <= 0)
            return 0;
        return length < (ulong)left ? length : (uint)left;
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        int startPosition = (int)(input.Tell());



        m_subGroup = Wpx.U8(input, encryption);
        m_size = (ushort)(Wpx.U16(input, encryption, true) + 4);



        m_contentsEnd = startPosition + m_size - 5;

        _readContents(input, encryption);

        input.Seek(m_contentsEnd, RvngSeek.Set);

        if (m_size != (Wpx.U16(input, encryption, true) + 4))
        {

            throw new WpdFileException();
        }
        if (m_subGroup != Wpx.U8(input, encryption))
        {

            throw new WpdFileException();
        }

        input.Seek((startPosition + m_size - 1), RvngSeek.Set);
    }
}

