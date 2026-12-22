// Ported from libwpd (src/lib/WP5PageFormatGroup.h, WP5PageFormatGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004-2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2007 Novell, Inc. (http://www.novell.com)
// First pass produced by a script, then fixed by hand.
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

#nullable disable
#pragma warning disable
using System.Runtime.InteropServices;
using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using static Majorsilence.Wpd.Defs;
using static Majorsilence.Wpd.Cxx;

namespace Majorsilence.Wpd;


internal class WP5PageFormatGroup : WP5VariableLengthGroup
{
    internal ushort m_leftMargin;
    internal ushort m_rightMargin;
    internal double m_lineSpacing;
    internal List<WpxTabStop> m_tabStops = new();
    internal ushort m_marginOffset;
    internal ushort m_topMargin;
    internal ushort m_bottomMargin;
    internal byte m_justification;
    internal byte m_suppressCode;
    internal ushort m_formLength;
    internal ushort m_formWidth;
    internal WpxFormOrientation m_formOrientation;
    internal WP5PageFormatGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_leftMargin = 0;
        m_rightMargin = 0;
        m_lineSpacing = 1.0;
        m_marginOffset = 0xffff;
        m_topMargin = 0;
        m_bottomMargin = 0;
        m_justification = 0;
        m_suppressCode = 0;
        m_formLength = 0;
        m_formWidth = 0;
        m_formOrientation = WpxFormOrientation.Portrait;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP5_TOP_PAGE_FORMAT_GROUP_LEFT_RIGHT_MARGIN_SET:

            input.Seek(4, RvngSeek.Current);
            m_leftMargin = Wpx.U16(input, encryption);
            m_rightMargin = Wpx.U16(input, encryption);

            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_SPACING_SET:

            input.Seek(2, RvngSeek.Current);
            {
                ushort lineSpacing = Wpx.U16(input, encryption);
                var lineSpacingIntegerPart = (sbyte)((lineSpacing & 0xFF00) >> 8);
                double lineSpacingFractionalPart = (double)(lineSpacing & 0x00FF)/(double)0xFF;

                m_lineSpacing = lineSpacingIntegerPart + lineSpacingFractionalPart;
            }
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_TAB_SET:
            input.Seek(100, RvngSeek.Current);

            {

                ushort tmpTabPosition = 0;
                for (uint i=0; i < 40 && (tmpTabPosition = Wpx.U16(input, encryption)) != 0xFFFF; i++)
                {
                    m_tabStops.Add(new WpxTabStop());
                    CollectionsMarshal.AsSpan(m_tabStops)[(int)(i)].m_position = (double)((double)tmpTabPosition/(double)WPX_NUM_WPUS_PER_INCH);
                }
                if ((tmpTabPosition & 0xFFFF) == 0xFFFF)
                    input.Seek((39 - (int)m_tabStops.Count) * 2, RvngSeek.Current);
                else
                    input.Seek((40 - (int)m_tabStops.Count) * 2, RvngSeek.Current);

                for (uint j=0; (j < (m_tabStops.Count / 2) + (m_tabStops.Count % 2)) && (j < 20); j++)
                {
                    byte tmpTabType = Wpx.U8(input, encryption);
                    if (j*2 < m_tabStops.Count)
                    {
                        switch ((tmpTabType & 0x30) >> 4)
                        {
                        case 0x00:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2)].m_alignment = WpxTabAlignment.Left;
                            break;
                        case 0x01:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2)].m_alignment = WpxTabAlignment.Center;
                            break;
                        case 0x02:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2)].m_alignment = WpxTabAlignment.Right;
                            break;
                        case 0x03:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2)].m_alignment = WpxTabAlignment.Decimal;
                            break;
                        default:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2)].m_alignment = WpxTabAlignment.Left;
                            break;
                        }
                        if ((tmpTabType & 0x40) != 0)
                        {
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2)].m_leaderCharacter = '.';
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2)].m_leaderNumSpaces = 0;
                        }
                    }
                    if (j*2 + 1 < m_tabStops.Count)
                    {
                        switch (tmpTabType & 0x03)
                        {
                        case 0x00:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2+1)].m_alignment = WpxTabAlignment.Left;
                            break;
                        case 0x01:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2+1)].m_alignment = WpxTabAlignment.Center;
                            break;
                        case 0x02:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2+1)].m_alignment = WpxTabAlignment.Right;
                            break;
                        case 0x03:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2+1)].m_alignment = WpxTabAlignment.Decimal;
                            break;
                        default:
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2+1)].m_alignment = WpxTabAlignment.Left;
                            break;
                        }
                        if ((tmpTabType & 0x40) != 0)
                        {
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2+1)].m_leaderCharacter = '.';
                            CollectionsMarshal.AsSpan(m_tabStops)[(int)(j*2+1)].m_leaderNumSpaces = 0;
                        }
                    }
                }
                input.Seek(20 - (int)(m_tabStops.Count / 2) - (int)(m_tabStops.Count % 2), RvngSeek.Current);

                if ((getSize() > 4) && (getSize() - 4 == 0x00D0))
                {
                    input.Seek(2, RvngSeek.Current);
                    m_marginOffset = Wpx.U16(input, encryption);
                    if (0xFFFF != (m_marginOffset & 0xFFFF))
                    {
                        foreach (ref var tabStop in CollectionsMarshal.AsSpan(m_tabStops))
                            tabStop.m_position -= (double)((double)m_marginOffset/(double)WPX_NUM_WPUS_PER_INCH);
                    }
                }
                else
                    m_marginOffset = 0xFFFF;
            }
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_TOP_BOTTOM_MARGIN_SET:

            input.Seek(4, RvngSeek.Current);
            m_topMargin = Wpx.U16(input, encryption);
            m_bottomMargin = Wpx.U16(input, encryption);

            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_JUSTIFICATION:

            input.Seek(1, RvngSeek.Current);
            m_justification = Wpx.U8(input, encryption);


            if (m_justification == 0x04)
                m_justification = 0x05;

            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_SUPPRESS_PAGE_CHARACTERISTICS:

            input.Seek(1, RvngSeek.Current);
            m_suppressCode = Wpx.U8(input, encryption);
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_FORM:
            byte tmpOrientation;

            input.Seek(95, RvngSeek.Current);
            m_formLength = Wpx.U16(input, encryption);
            m_formWidth = Wpx.U16(input, encryption);

            input.Seek(90, RvngSeek.Current);
            tmpOrientation = Wpx.U8(input, encryption);
            switch (tmpOrientation)
            {
            case 0x01:
                m_formOrientation = WpxFormOrientation.Landscape;
                break;
            case 0x00:
                m_formOrientation = WpxFormOrientation.Portrait;
                break;
            default:
                m_formOrientation = WpxFormOrientation.Portrait;
                break;
            }

            break;
        default:
            break;
        }
    }
    internal override void parse(WP5Listener listener)
    {
        switch (getSubGroup())
        {
        case WP5_TOP_PAGE_FORMAT_GROUP_LEFT_RIGHT_MARGIN_SET:
            listener.marginChange(WPX_LEFT, m_leftMargin);
            listener.marginChange(WPX_RIGHT, m_rightMargin);
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_SPACING_SET:

            listener.lineSpacingChange(m_lineSpacing);
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_TAB_SET:

            listener.setTabs(m_tabStops, m_marginOffset);
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_TOP_BOTTOM_MARGIN_SET:
            listener.pageMarginChange(WPX_TOP, m_topMargin);
            listener.pageMarginChange(WPX_BOTTOM, m_bottomMargin);
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_JUSTIFICATION:
            listener.justificationChange(m_justification);
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_SUPPRESS_PAGE_CHARACTERISTICS:
            listener.suppressPageCharacteristics(m_suppressCode);
            break;
        case WP5_TOP_PAGE_FORMAT_GROUP_FORM:
            listener.pageFormChange(m_formLength, m_formWidth, m_formOrientation);
            break;
        default:
            break;
        }
    }
}

