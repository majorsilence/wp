// Ported from libwpd (src/lib/WP1SetTabsGroup.h, WP1SetTabsGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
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


internal class WP1SetTabsGroup : WP1VariableLengthGroup
{
    internal List<WpxTabStop> m_tabStops = new();
    internal WP1SetTabsGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_tabStops = new();
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        while (Wpx.U8(input, encryption) != 0xff && !input.IsEnd)
            input.Seek(2, RvngSeek.Current);


        sbyte tmpTabType = 0;
        double tmpTabPosition = 0.0;
        WpxTabStop tmpTabStop = new WpxTabStop();

        while (((tmpTabType = (sbyte)Wpx.U8(input, encryption)) & 0xff) != 0xff)
        {
            if (input.IsEnd)
                throw new WpdFileException();
            tmpTabPosition = (double)((double)Wpx.U16(input, encryption, true) / 72.0);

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

                switch (tmpTabType & 0x03)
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
                default:
                    tmpTabStop.m_alignment = WpxTabAlignment.Left;
                    break;
                }

                if ((tmpTabType & 0x04) != 0)
                {
                    tmpTabStop.m_leaderCharacter = '.';
                    tmpTabStop.m_leaderNumSpaces = 0;
                }
                else
                {
                    tmpTabStop.m_leaderCharacter = '\0';
                    tmpTabStop.m_leaderNumSpaces = 0;
                }

                m_tabStops.Add(tmpTabStop);
            }

            if (m_tabStops.Count > WPX_MAX_TAB_STOPS)
                throw new WpdFileException();
        }
    }
    internal override void parse(WP1Listener listener)
    {
        listener.setTabs(m_tabStops);
    }
}

