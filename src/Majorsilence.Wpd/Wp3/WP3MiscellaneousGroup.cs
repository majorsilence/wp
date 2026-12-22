// Ported from libwpd (src/lib/WP3MiscellaneousGroup.h, WP3MiscellaneousGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3MiscellaneousGroup : WP3VariableLengthGroup
{
    internal ushort m_pageWidth;
    internal ushort m_pageHeight;
    internal WpxFormOrientation m_pageOrientation;
    internal WP3MiscellaneousGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_pageWidth = 0;
        m_pageHeight = 0;
        m_pageOrientation = WpxFormOrientation.Portrait;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP3_MISCELLANEOUS_GROUP_PAGE_SIZE_OVERRIDE:
            ushort tmpPageOrientation;


            input.Seek(20, RvngSeek.Current);


            tmpPageOrientation = Wpx.U16(input, encryption, true);
            m_pageWidth = Wpx.FixedPointToWpUs(Wpx.U32(input, encryption, true));
            m_pageHeight = Wpx.FixedPointToWpUs(Wpx.U32(input, encryption, true));


            if ((tmpPageOrientation & 0x0001) == 0x0000)
                m_pageOrientation = WpxFormOrientation.Portrait;
            else
                m_pageOrientation = WpxFormOrientation.Landscape;

            break;

        default:
            break;
        }
    }
    internal override void parse(WP3Listener listener)
    {
        switch (getSubGroup())
        {
        case WP3_MISCELLANEOUS_GROUP_PAGE_SIZE_OVERRIDE:
            listener.pageFormChange(m_pageHeight, m_pageWidth, m_pageOrientation);
            break;
        default:
            break;
        }
    }
}

