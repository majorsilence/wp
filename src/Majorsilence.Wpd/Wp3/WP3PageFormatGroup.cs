// Ported from libwpd (src/lib/WP3PageFormatGroup.h, WP3PageFormatGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3PageFormatGroup : WP3VariableLengthGroup
{
    internal uint m_leftMargin;
    internal uint m_rightMargin;
    internal double m_lineSpacing;
    internal bool m_isRelative;
    internal List<WpxTabStop> m_tabStops = new();
    internal uint m_topMargin;
    internal uint m_bottomMargin;
    internal byte m_justification;
    internal ushort m_suppressCode;
    internal uint m_indent;
    internal WP3PageFormatGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_leftMargin = 0;
        m_rightMargin = 0;
        m_lineSpacing = 1.0;
        m_isRelative = false;
        m_topMargin = 0;
        m_bottomMargin = 0;
        m_justification = 0;
        m_suppressCode = 0;
        m_indent = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        byte tmpTmp = 0xff;
        sbyte tmpTabType = 0;
        double tmpTabPosition = 0.0;
        WpxTabStop tmpTabStop = new WpxTabStop();

        switch (getSubGroup())
        {
        case WP3_PAGE_FORMAT_GROUP_HORIZONTAL_MARGINS:

            input.Seek(8, RvngSeek.Current);
            m_leftMargin = Wpx.U32(input, encryption, true);
            m_rightMargin = Wpx.U32(input, encryption, true);

            break;

        case WP3_PAGE_FORMAT_GROUP_LINE_SPACING:

            input.Seek(4, RvngSeek.Current);
            {
                uint lineSpacing = Wpx.U32(input, encryption, true);
                var lineSpacingIntegerPart = (short)((lineSpacing & 0xFFFF0000) >> 16);
                var lineSpacingFractionalPart = (double)((double)(lineSpacing & 0xFFFF)/(double)0xFFFF);

                m_lineSpacing = lineSpacingIntegerPart + lineSpacingFractionalPart;
            }
            break;

        case WP3_PAGE_FORMAT_GROUP_SET_TABS:

            if (0xFF != Wpx.U8(input, encryption))
            {
                while (Wpx.U8(input, encryption) != 0xFF)
                    input.Seek(4, RvngSeek.Current);
            }

            m_isRelative = ((Wpx.U8(input, encryption) & 0x01) != 0);

            while ((tmpTmp = Wpx.U8(input, encryption)) != 0xff)
            {
                tmpTabType = (sbyte) tmpTmp;
                if (input.IsEnd)
                    throw new WpdFileException();
                tmpTabPosition = Wpx.FixedPointToDouble(Wpx.U32(input, encryption, true)) / 72.0;

                if (tmpTabType < 0)
                {
                    for (sbyte i = tmpTabType; i < 0; i++)
                    {
                        tmpTabStop.m_position += tmpTabPosition;
                        m_tabStops.Add(tmpTabStop);
                    }
                }
                else
                {
                    tmpTabStop.m_position = tmpTabPosition;

                    switch (tmpTabType & 0x0f)
                    {
                    case 0:
                        tmpTabStop.m_alignment = WpxTabAlignment.Left;
                        break;
                    case 1:
                        tmpTabStop.m_alignment = WpxTabAlignment.Center;
                        break;
                    case 2:
                        tmpTabStop.m_alignment = WpxTabAlignment.Right;
                        break;
                    case 3:
                        tmpTabStop.m_alignment = WpxTabAlignment.Decimal;
                        break;
                    case 4:
                        tmpTabStop.m_alignment = WpxTabAlignment.Bar;
                        break;
                    default:
                        tmpTabStop.m_alignment = WpxTabAlignment.Left;
                        break;
                    }

                    switch ((tmpTabType & 0x70) >> 4)
                    {
                    case 0:
                        tmpTabStop.m_leaderCharacter = '\0';
                        tmpTabStop.m_leaderNumSpaces = 0;
                        break;
                    case 1:
                        tmpTabStop.m_leaderCharacter = '.';
                        tmpTabStop.m_leaderNumSpaces = 1;
                        break;
                    case 2:
                        tmpTabStop.m_leaderCharacter = '.';
                        tmpTabStop.m_leaderNumSpaces = 0;
                        break;
                    case 3:
                        tmpTabStop.m_leaderCharacter = '-';
                        tmpTabStop.m_leaderNumSpaces = 1;
                        break;
                    case 4:
                        tmpTabStop.m_leaderCharacter = '_';
                        tmpTabStop.m_leaderNumSpaces = 0;
                        break;
                    default:
                        tmpTabStop.m_leaderCharacter = '.';
                        tmpTabStop.m_leaderNumSpaces = 0;
                        break;
                    }

                    m_tabStops.Add(tmpTabStop);
                }

                if (m_tabStops.Count > WPX_MAX_TAB_STOPS)
                    throw new WpdFileException();
            }
            break;

        case WP3_PAGE_FORMAT_GROUP_VERTICAL_MARGINS:

            input.Seek(8, RvngSeek.Current);
            m_topMargin = Wpx.U32(input, encryption, true);
            m_bottomMargin = Wpx.U32(input, encryption, true);

            break;

        case WP3_PAGE_FORMAT_GROUP_JUSTIFICATION_MODE:

            input.Seek(1, RvngSeek.Current);
            m_justification = Wpx.U8(input, encryption);
            break;

        case WP3_PAGE_FORMAT_GROUP_SUPPRESS_PAGE:

            input.Seek(2, RvngSeek.Current);
            m_suppressCode = Wpx.U16(input, encryption, true);
            break;

        case WP3_PAGE_FORMAT_GROUP_INDENT_AT_BEGINNING_OF_PARAGRAPH:

            input.Seek(4, RvngSeek.Current);
            m_indent = Wpx.U32(input, encryption, true);
            break;

        default:
            break;
        }
    }
    internal override void parse(WP3Listener listener)
    {

        switch (getSubGroup())
        {
        case WP3_PAGE_FORMAT_GROUP_HORIZONTAL_MARGINS:
            if (m_leftMargin != 0x80000000)
            {
                listener.marginChange(WPX_LEFT, Wpx.FixedPointToWpUs(m_leftMargin));

            }
            if (m_rightMargin != 0x8000000)
            {
                listener.marginChange(WPX_RIGHT, Wpx.FixedPointToWpUs(m_rightMargin));

            }
            break;

        case WP3_PAGE_FORMAT_GROUP_LINE_SPACING:

            listener.lineSpacingChange(m_lineSpacing);
            break;

        case WP3_PAGE_FORMAT_GROUP_SET_TABS:

            listener.setTabs(m_isRelative, m_tabStops);
            break;

        case WP3_PAGE_FORMAT_GROUP_VERTICAL_MARGINS:
            if (m_topMargin != 0x80000000)
                listener.pageMarginChange(WPX_TOP, Wpx.FixedPointToWpUs(m_topMargin));
            if (m_bottomMargin != 0x80000000)
                listener.pageMarginChange(WPX_BOTTOM, Wpx.FixedPointToWpUs(m_bottomMargin));
            break;

        case WP3_PAGE_FORMAT_GROUP_JUSTIFICATION_MODE:
            listener.justificationChange(m_justification);
            break;

        case WP3_PAGE_FORMAT_GROUP_SUPPRESS_PAGE:
            listener.suppressPage(m_suppressCode);
            break;

        case WP3_PAGE_FORMAT_GROUP_INDENT_AT_BEGINNING_OF_PARAGRAPH:
            listener.indentFirstLineChange(Wpx.FixedPointToDouble(m_indent) / 72.0);
            break;


        default:
            break;
        }
    }
}

