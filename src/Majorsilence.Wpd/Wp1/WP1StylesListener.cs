// Ported from libwpd (src/lib/WP1StylesListener.h, WP1StylesListener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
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


internal class WP1StylesListener : WpxStylesListener, WP1Listener
{
    internal WpxPageSpan m_currentPage = new();
    internal WpxPageSpan m_nextPage = new();
    internal double m_tempMarginLeft;
    internal double m_tempMarginRight;
    internal bool m_currentPageHasContent;
    internal bool m_isSubDocument;
    internal int m_pageListHardPageMark;   // index into m_pageList; -1 is end()
    public void startDocument()
    {

    }
    public void startSubDocument()
    {

    }
    public void insertCharacter(uint _unnamed0)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertExtendedCharacter(byte _unnamed0)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertTab()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertEOL()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertNote(WpxNoteType _unnamed0, WP1SubDocument _unnamed1)
    {

    }
    public void attributeChange(bool _unnamed0, byte _unnamed1)
    {

    }
    public void fontPointSize(byte _unnamed0)
    {

    }
    public void fontId(ushort _unnamed0)
    {

    }
    public void leftIndent(ushort _unnamed0)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void leftRightIndent(ushort _unnamed0)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void leftMarginRelease(ushort _unnamed0)
    {

    }
    public void setTabs(List<WpxTabStop> _unnamed0)
    {

    }
    public void justificationChange(byte _unnamed0)
    {

    }
    public void lineSpacingChange(byte _unnamed0)
    {

    }
    public void flushRightOn()
    {

    }
    public void flushRightOff()
    {

    }
    public void centerOn()
    {

    }
    public void centerOff()
    {

    }
    public void insertPicture(ushort _unnamed0, ushort _unnamed1, RvngBinaryData _unnamed2)
    {

    }
    internal WP1StylesListener(List<WpxPageSpan> pageList) : base(pageList)
    {
        m_tempMarginLeft = 1.0;
        m_tempMarginRight = 1.0;
        m_currentPageHasContent = false;
        m_isSubDocument = false;
        m_pageListHardPageMark = -1;

    }
    public void endDocument()
    {
        insertBreak(WPX_SOFT_PAGE_BREAK);
    }
    public void endSubDocument()
    {
        insertBreak(WPX_SOFT_PAGE_BREAK);
    }
    public void insertBreak(byte breakType)
    {
        if (m_isSubDocument)
            return;

        if (!isUndoOn())
        {
            WpxTableList tableList;
            switch (breakType)
            {
            case WPX_PAGE_BREAK:
            case WPX_SOFT_PAGE_BREAK:
            {
                if ((m_pageList.Count > 0) && m_currentPage.SameAs(m_pageList[^1])
                        && (m_pageListHardPageMark != -1))
                {
                    m_pageList[^1].setPageSpan(m_pageList[^1].getPageSpan() + 1);
                }
                else
                {
                    m_pageList.Add(m_currentPage.Clone());
                    if (m_pageListHardPageMark == -1)
                    {
                        m_pageListHardPageMark = m_pageList.Count - 1;
                    }
                }
                m_currentPage = new WpxPageSpan(m_pageList[^1], 0.0, 0.0);
                m_currentPage.setPageSpan(1);

                var headerFooterList = m_nextPage.getHeaderFooterList();
                foreach (var hf in headerFooterList)
                {
                    if (hf.getOccurrence() != WpxHeaderFooterOccurrence.Never)
                    {
                        m_currentPage.setHeaderFooter(hf.getType(), hf.getInternalType(),
                                                      hf.getOccurrence(), hf.getSubDocument(), hf.getTableList());
                        _handleSubDocument(hf.getSubDocument(), WpxSubDocumentType.HeaderFooter, hf.getTableList());
                    }
                    else
                    {
                        m_currentPage.setHeaderFooter(hf.getType(), hf.getInternalType(),
                                                      hf.getOccurrence(), null, hf.getTableList());
                    }
                }
                m_nextPage = new WpxPageSpan();
                m_currentPageHasContent = false;
            }
            break;
            default:
                break;
            }
            if (breakType == WPX_PAGE_BREAK)
            {
                m_pageListHardPageMark = -1;
                m_currentPage.setMarginLeft(m_tempMarginLeft);
                m_currentPage.setMarginRight(m_tempMarginRight);
            }
        }
    }
    public void marginReset(ushort leftMargin, ushort rightMargin)
    {
        if (!isUndoOn())
        {
            if (m_isSubDocument)
                return;
            double marginInch = 0.0;

            if (leftMargin != 0)
            {
                marginInch = (double)((double)leftMargin / 72.0);

                if (!m_currentPageHasContent && (m_pageListHardPageMark == -1))
                    m_currentPage.setMarginLeft(marginInch);
                else if (m_currentPage.getMarginLeft() > marginInch)
                {

                    m_currentPage.setMarginLeft(marginInch);
                    for (var Iter = m_pageListHardPageMark < 0 ? m_pageList.Count : m_pageListHardPageMark; Iter < m_pageList.Count; ++Iter)
                    {
                        m_pageList[Iter].setMarginLeft(marginInch);
                    }
                }
                m_tempMarginLeft = marginInch;
            }

            if (rightMargin != 0)
            {
                marginInch = (double)((double)rightMargin / 72.0);

                if (!m_currentPageHasContent && (m_pageListHardPageMark == -1))
                    m_currentPage.setMarginRight(marginInch);
                else if (m_currentPage.getMarginRight() > marginInch)
                {

                    m_currentPage.setMarginRight(marginInch);
                    for (var Iter = m_pageListHardPageMark < 0 ? m_pageList.Count : m_pageListHardPageMark; Iter < m_pageList.Count; ++Iter)
                    {
                        m_pageList[Iter].setMarginRight(marginInch);
                    }
                }
                m_tempMarginRight = marginInch;
            }
        }
    }
    public void topMarginSet(ushort topMargin)
    {
        if (!isUndoOn())
        {
            if (topMargin == 0) return;
            var marginInch = (double)((double)topMargin / 72.0);
            m_currentPage.setMarginTop(marginInch);
        }
    }
    public void bottomMarginSet(ushort bottomMargin)
    {
        if (!isUndoOn())
        {
            if (bottomMargin == 0) return;
            var marginInch = (double)((double)bottomMargin / 72.0);
            m_currentPage.setMarginBottom(marginInch);
        }
    }
    public void headerFooterGroup(byte headerFooterDefinition, WP1SubDocument subDocument)
    {
        if (!isUndoOn())
        {
            bool tempCurrentPageHasContent = m_currentPageHasContent;

            var headerFooterType = (byte)(headerFooterDefinition & 0x03);
            WpxHeaderFooterType wpxType = ((headerFooterType <= WPX_HEADER_B) ? WpxHeaderFooterType.Header : WpxHeaderFooterType.Footer);

            var occurrenceBits = (byte)((headerFooterDefinition & 0x1C) >> 2);



            WpxHeaderFooterOccurrence wpxOccurrence;

            if ((occurrenceBits & WP1_HEADER_FOOTER_GROUP_ALL_BIT) != 0)
                wpxOccurrence = WpxHeaderFooterOccurrence.All;
            else if ((occurrenceBits & WP1_HEADER_FOOTER_GROUP_EVEN_BIT) != 0)
                wpxOccurrence = WpxHeaderFooterOccurrence.Even;
            else if ((occurrenceBits & WP1_HEADER_FOOTER_GROUP_ODD_BIT) != 0)
                wpxOccurrence = WpxHeaderFooterOccurrence.Odd;
            else
                wpxOccurrence = WpxHeaderFooterOccurrence.Never;

            WpxTableList tableList = new();

            if ((wpxType == WpxHeaderFooterType.Header) && tempCurrentPageHasContent)
                m_nextPage.setHeaderFooter(wpxType, headerFooterType, wpxOccurrence, subDocument, tableList);
            else
            {
                if (wpxOccurrence != WpxHeaderFooterOccurrence.Never)
                {
                    m_currentPage.setHeaderFooter(wpxType, headerFooterType, wpxOccurrence, subDocument, tableList);
                    _handleSubDocument(subDocument, WpxSubDocumentType.HeaderFooter, tableList);
                }
                else
                    m_currentPage.setHeaderFooter(wpxType, headerFooterType, wpxOccurrence, null, tableList);
            }
            m_currentPageHasContent = tempCurrentPageHasContent;
        }
    }
    public void suppressPageCharacteristics(byte suppressCode)
    {
        if (!isUndoOn())
        {
            if ((suppressCode & 0x01) != 0)
            {
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_A, true);
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_B, true);
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_A, true);
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_B, true);
            }
            if ((suppressCode & 0x10) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_A, true);
            if ((suppressCode & 0x20) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_B, true);
            if ((suppressCode & 0x40) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_A, true);
            if ((suppressCode & 0x80) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_B, true);
        }
    }
    internal void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList _unnamed2, int _unnamed3 = 0)
    {
        if (!isUndoOn())
        {
            bool oldIsSubDocument = m_isSubDocument;
            m_isSubDocument = true;
            if (subDocumentType == WpxSubDocumentType.HeaderFooter)
            {
                bool oldCurrentPageHasContent = m_currentPageHasContent;

                if (subDocument != null)
                    ((WP1SubDocument)subDocument).parse(this);

                m_currentPageHasContent = oldCurrentPageHasContent;
            }
            else
            {
                if (subDocument != null)
                    ((WP1SubDocument)subDocument).parse(this);
            }
            m_isSubDocument = oldIsSubDocument;
        }
    }
}

