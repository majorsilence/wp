// Ported from libwpd (src/lib/WP6PageGroup.h, WP6PageGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6PageGroup : WP6VariableLengthGroup
{
    internal ushort m_margin;
    internal byte m_suppressedCode;
    internal ushort m_pageNumberTypefaceDesc;
    internal byte m_pageNumberUseFlag;
    internal ushort m_pageNumberingFontPIDCopy;
    internal ushort m_pageNumberPointSize;
    internal byte m_pageNumberPosition;
    internal ushort m_pageNumberMatchedFontIndex;
    internal ushort m_pageNumberMatchedFontPointSize;
    internal ushort m_pageNumberAttributes1;
    internal ushort m_pageNumberAttributes2;
    internal RgbsColor m_pageNumberColor = new();
    internal ushort m_pageNumberHeight;
    internal byte m_pageNumberNewPagePosition;
    internal ushort m_formLength;
    internal ushort m_formWidth;
    internal byte m_formType;
    internal WpxFormOrientation m_formOrientation;
    internal WP6PageGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_margin = 0;
        m_suppressedCode = 0;
        m_pageNumberTypefaceDesc = 0;
        m_pageNumberUseFlag = 0x00;
        m_pageNumberingFontPIDCopy = 0;
        m_pageNumberPointSize = 0;
        m_pageNumberPosition = 0x00;
        m_pageNumberMatchedFontIndex = 0;
        m_pageNumberMatchedFontPointSize = 0;
        m_pageNumberAttributes1 = 0;
        m_pageNumberAttributes2 = 0;
        m_pageNumberHeight = 0;
        m_pageNumberNewPagePosition = 0x00;
        m_formLength = 0;
        m_formWidth = 0;
        m_formType = 0;
        m_formOrientation = WpxFormOrientation.Portrait;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP6_PAGE_GROUP_TOP_MARGIN_SET:
        case WP6_PAGE_GROUP_BOTTOM_MARGIN_SET:
            m_margin = Wpx.U16(input, encryption);

            break;
        case WP6_PAGE_GROUP_SUPPRESS_PAGE_CHARACTERISTICS:
            m_suppressedCode = Wpx.U8(input, encryption);

            break;
        case WP6_PAGE_GROUP_PAGE_NUMBER_POSITION:
            m_pageNumberTypefaceDesc = Wpx.U16(input, encryption);
            m_pageNumberUseFlag = Wpx.U8(input, encryption);
            m_pageNumberingFontPIDCopy = Wpx.U16(input, encryption);
            m_pageNumberPointSize = Wpx.U16(input, encryption);
            m_pageNumberPosition = Wpx.U8(input, encryption);
            m_pageNumberMatchedFontIndex = Wpx.U16(input, encryption);
            m_pageNumberMatchedFontPointSize = Wpx.U16(input, encryption);
            m_pageNumberAttributes1 = Wpx.U16(input, encryption);
            m_pageNumberAttributes2 = Wpx.U16(input, encryption);
            m_pageNumberColor.m_r = Wpx.U8(input, encryption);
            m_pageNumberColor.m_g = Wpx.U8(input, encryption);
            m_pageNumberColor.m_b = Wpx.U8(input, encryption);
            m_pageNumberColor.m_s = Wpx.U8(input, encryption);
            m_pageNumberHeight = Wpx.U16(input, encryption);
            m_pageNumberNewPagePosition = Wpx.U8(input, encryption);
            break;
        case WP6_PAGE_GROUP_FORM:
            byte tmpOrientation;

            input.Seek(3, RvngSeek.Current);
            m_formLength = Wpx.U16(input, encryption);
            m_formWidth = Wpx.U16(input, encryption);
            m_formType = Wpx.U8(input, encryption);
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
    internal override void parse(WP6Listener listener)
    {
        switch (getSubGroup())
        {
        case WP6_PAGE_GROUP_PAGE_NUMBER_POSITION:
        {
             WpxPageNumberPosition position = m_pageNumberPosition <= (int)WpxPageNumberPosition.BottomInsideLeftAndRight ?
                                                   (WpxPageNumberPosition)m_pageNumberPosition : WpxPageNumberPosition.None;
            if (m_pageNumberUseFlag == 0 || getNumPrefixIDs() == 0)
                listener.pageNumberingChange(position, 0, 0);
            else
                listener.pageNumberingChange(position, m_pageNumberMatchedFontPointSize, getPrefixIDs()[0]);
            break;
        }
        case WP6_PAGE_GROUP_TOP_MARGIN_SET:
            listener.pageMarginChange(WPX_TOP, m_margin);
            break;
        case WP6_PAGE_GROUP_BOTTOM_MARGIN_SET:
            listener.pageMarginChange(WPX_BOTTOM, m_margin);
            break;
        case WP6_PAGE_GROUP_SUPPRESS_PAGE_CHARACTERISTICS:
            listener.suppressPageCharacteristics(m_suppressedCode);
            break;
        case WP6_PAGE_GROUP_FORM:
            listener.pageFormChange(m_formLength, m_formWidth, m_formOrientation);
            break;
        default:
            break;
        }
    }
}

