// Ported from libwpd (src/lib/WP6TabGroup.h, WP6TabGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2004 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004-2005 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP6TabGroup : WP6VariableLengthGroup
{
    internal double m_position;
    internal bool m_ignoreFunction;
    internal WP6TabGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_position = 0.0;
        m_ignoreFunction = false;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        ushort tempPosition = 0xFFFF;
        if ((getFlags() & 0x40) == 0x40)
        {
            m_ignoreFunction = true;
        }



        if ((getSubGroup() & 0xC0) == 0x00)

        {
            tempPosition = Wpx.U16(input, encryption);
        }
        else if ((getSize() >= 12) && (getSize() <= 18))

        {
            input.Seek((getSize() - 12), RvngSeek.Current);
            tempPosition = Wpx.U16(input, encryption);
        }
        else if (getSize() > 18)
        {
            input.Seek(6, RvngSeek.Current);
            tempPosition = Wpx.U16(input, encryption);
        }


        if (tempPosition == 0)
            tempPosition = 0xFFFF;
        m_position = (double)((double)tempPosition/(double)WPX_NUM_WPUS_PER_INCH);
    }
    internal override void parse(WP6Listener listener)
    {
        if (!m_ignoreFunction)
        {

            listener.insertTab(getSubGroup(), m_position);
        }
    }
}

