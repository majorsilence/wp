// Ported from libwpd (src/lib/WP1VariableLengthGroup.h, WP1VariableLengthGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal abstract class WP1VariableLengthGroup : WP1Part
{
    internal byte m_group;
    internal uint m_size;
    internal byte getGroup()
    {
        return m_group;
    }
    internal uint getSize()
    {
        return m_size;
    }
    internal WP1VariableLengthGroup(byte group)
    {
        m_group = group;
        m_size = 0;

    }
    internal static WP1VariableLengthGroup constructVariableLengthGroup(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        switch (group)
        {
        case WP1_SET_TABS_GROUP:
            return new WP1SetTabsGroup(input, encryption, group);
        case WP1_HEADER_FOOTER_GROUP:
            return new WP1HeaderFooterGroup(input, encryption, group);
        case WP1_FOOTNOTE_ENDNOTE_GROUP:
            return new WP1FootnoteEndnoteGroup(input, encryption, group);
        case WP1_PICTURE_GROUP:
            return new WP1PictureGroup(input, encryption, group);
        default:

            return new WP1UnsupportedVariableLengthGroup(input, encryption, group);
        }
    }
    internal static bool isGroupConsistent(IRvngInputStream input, WpdEncryption encryption, byte group)
    {
        int startPosition = (int)(input.Tell());
        if (startPosition < 0)
            throw new WpdFileException();

        try
        {
            uint size = Wpx.U32(input, encryption, true);
            if (size > (uint.MaxValue / 2))
                return false;

            if ((input.Seek(size, RvngSeek.Current)) != 0 || input.IsEnd)
            {
                input.Seek(startPosition, RvngSeek.Set);
                return false;
            }
            if (size != Wpx.U32(input, encryption, true))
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
        if (startPosition < 0)
            throw new WpdFileException();



        m_size = Wpx.U32(input, encryption, true);

        if ((int)(m_size + startPosition) < startPosition)
            throw new WpdFileException();



        _readContents(input, encryption);

        if ((m_size + (ulong)startPosition + 4 < m_size + (ulong)startPosition) ||
                (m_size + (ulong)startPosition + 4) > (uint.MaxValue / 2))
            throw new WpdFileException();

        input.Seek(startPosition + m_size + 4, RvngSeek.Set);

        if (m_size != Wpx.U32(input, encryption, true))
        {

            throw new WpdFileException();
        }
        if (m_group != Wpx.U8(input, encryption))
        {

            throw new WpdFileException();
        }

        if ((m_size + (ulong)startPosition + 9 < m_size + (ulong)startPosition) ||
                (m_size + (ulong)startPosition + 9) > (uint.MaxValue / 2))
            throw new WpdFileException();
        input.Seek(startPosition + m_size + 9, RvngSeek.Set);
    }
    internal abstract void _readContents(IRvngInputStream input, WpdEncryption encryption);
}

