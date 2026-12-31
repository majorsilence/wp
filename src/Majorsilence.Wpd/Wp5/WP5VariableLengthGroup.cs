// Ported from libwpd (src/lib/WP5VariableLengthGroup.h, WP5VariableLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2003-2004 Marc Maurer (uwog@uwog.net)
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


internal abstract class WP5VariableLengthGroup_SubGroup
{
    internal abstract void parse(WP5Listener listener);
}

internal abstract class WP5VariableLengthGroup : WP5Part
{
    internal byte m_subGroup;
    internal ushort m_size;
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
    internal WP5VariableLengthGroup()
    {
        m_subGroup = 0;
        m_size = 0;

    }
    internal static WP5VariableLengthGroup constructVariableLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        switch (group)
        {
        case WP5_TOP_DEFINITION_GROUP:
            return new WP5DefinitionGroup(input, encryption);
        case WP5_TOP_PAGE_FORMAT_GROUP:
            return new WP5PageFormatGroup(input, encryption);
        case WP5_TOP_HEADER_FOOTER_GROUP:
            return new WP5HeaderFooterGroup(input, encryption);
        case WP5_TOP_FONT_GROUP:
            return new WP5FontGroup(input, encryption);
        case WP5_TOP_FOOTNOTE_ENDNOTE_GROUP:
            return new WP5FootnoteEndnoteGroup(input, encryption);
        case WP5_TOP_BOX_GROUP:
            return new WP5BoxGroup(input, encryption);
        case WP5_TOP_TABLE_EOL_GROUP:
            return new WP5TableEOLGroup(input, encryption);
        case WP5_TOP_TABLE_EOP_GROUP:
            return new WP5TableEOPGroup(input, encryption);
        case 0xD7:
            return new WP5GenerateGroup(input, encryption);
        case 0xD8:
            return new WP5PageNumberGroup(input, encryption);
        default:

            return new WP5UnsupportedVariableLengthGroup(input, encryption);
        }
    }
    internal static bool isGroupConsistent(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        int startPosition = (int)(input.Tell());

        try
        {
            byte subGroup = Wpx.U8(input, encryption);
            ushort size = Wpx.U16(input, encryption);

            if ((input.Seek((startPosition + size - 1), RvngSeek.Set)) != 0 || input.IsEnd)
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (size != Wpx.U16(input, encryption))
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
    internal void _read(IRvngInputStream input, WpdEncryption encryption)
    {
        int startPosition = (int)(input.Tell());

        m_subGroup = Wpx.U8(input, encryption);
        m_size = (ushort)(Wpx.U16(input, encryption) + 4);



        _readContents(input, encryption);

        input.Seek((startPosition + m_size - 5), RvngSeek.Set);

        if (m_size != (Wpx.U16(input, encryption) + 4))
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

