// Ported from libwpd (src/lib/WP3StylesListener.h, WP3StylesListener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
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


internal class WP3StylesListener : WpxStylesListener, WP3Listener
{
    internal WP3ResourceFork m_resourceFork;

    public void setResourceFork(WP3ResourceFork resourceFork) => m_resourceFork = resourceFork;

    public WP3ResourceFork getResourceFork() => m_resourceFork;

    internal WpxPageSpan m_currentPage = new();
    internal WpxTableList m_tableList = new();
    internal WpxTable m_currentTable;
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
    public void insertTab()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertTab(byte _unnamed0, double _unnamed1)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertEOL()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void attributeChange(bool _unnamed0, byte _unnamed1)
    {

    }
    public void lineSpacingChange(double _unnamed0)
    {

    }
    public void justificationChange(byte _unnamed0)
    {

    }
    public void indentFirstLineChange(double _unnamed0)
    {

    }
    public void setTabs(bool _unnamed0, List<WpxTabStop> _unnamed1)
    {

    }
    public void columnChange(WpxTextColumnType _unnamed0, byte _unnamed1, List<double> _unnamed2, List<bool> _unnamed3)
    {

    }
    public void defineTable(byte _unnamed0, ushort _unnamed1)
    {

    }
    public void addTableColumnDefinition(uint _unnamed0, uint _unnamed1, uint _unnamed2, uint _unnamed3, byte _unnamed4)
    {

    }
    public void closeCell()
    {

    }
    public void closeRow()
    {

    }
    public void setTableCellSpan(ushort _unnamed0, ushort _unnamed1)
    {

    }
    public void setTableCellFillColor(RgbsColor _unnamed0)
    {

    }
    public void endTable()
    {

    }
    public void setTextColor(RgbsColor _unnamed0)
    {

    }
    public void setTextFont(string _unnamed0)
    {

    }
    public void setFontSize(ushort _unnamed0)
    {

    }
    public void insertPageNumber(string _unnamed0)
    {

    }
    public void insertNoteReference(string _unnamed0)
    {

    }
    public void insertNote(WpxNoteType _unnamed0, WP3SubDocument _unnamed1)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void backTab()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void leftIndent()
    {

    }
    public void leftIndent(double _unnamed0)
    {

    }
    public void leftRightIndent()
    {

    }
    public void leftRightIndent(double _unnamed0)
    {

    }
    public void insertPicture(double _unnamed0, double _unnamed1, double _unnamed2, double _unnamed3, byte _unnamed4, byte _unnamed5, ushort _unnamed6, RvngBinaryData _unnamed7)
    {

    }
    public void insertTextBox(double _unnamed0, double _unnamed1, double _unnamed2, double _unnamed3, byte _unnamed4, byte _unnamed5, ushort _unnamed6, WP3SubDocument _unnamed7, WP3SubDocument _unnamed8)
    {

    }
    public void insertWP51Table(double _unnamed0, double _unnamed1, double _unnamed2, double _unnamed3, byte _unnamed4, byte _unnamed5, ushort _unnamed6, WP3SubDocument _unnamed7, WP3SubDocument _unnamed8)
    {

    }
    internal WP3StylesListener(List<WpxPageSpan> pageList, WpxTableList tableList) : base(pageList)
    {
        m_currentPage = new WpxPageSpan();
        m_tableList = tableList;
        m_currentTable = null;
        m_tempMarginLeft = 1.0;
        m_tempMarginRight = 1.0;
        m_currentPageHasContent = false;
        m_isSubDocument = false;
        m_pageListHardPageMark = -1;
        m_pageListHardPageMark = -1;
    }
    public void endDocument()
    {
        insertBreak(WPX_SOFT_PAGE_BREAK);
        setUndoOn(false);
    }
    public void endSubDocument()
    {
        insertBreak(WPX_SOFT_PAGE_BREAK);
        setUndoOn(false);
    }
    public void insertBreak(byte breakType)
    {
        if (m_isSubDocument)
            return;

        if (!isUndoOn())
        {
            m_currentPageHasContent = true;
            WpxTableList tableList;
            switch (breakType)
            {
            case WPX_PAGE_BREAK:
            case WPX_SOFT_PAGE_BREAK:
                if ((m_pageList.Count > 0) && m_currentPage.SameAs(m_pageList[^1])
                        && (m_pageListHardPageMark != -1))
                {
                    m_pageList[^1].setPageSpan(m_pageList[^1].getPageSpan() + 1);
                }
                else
                {
                    m_pageList.Add(m_currentPage.Clone());
                    if (m_pageListHardPageMark == -1)
                        m_pageListHardPageMark = m_pageList.Count - 1;
                }
                m_currentPage = new WpxPageSpan(m_pageList[^1], 0.0, 0.0);
                m_currentPage.setPageSpan(1);
                m_currentPageHasContent = false;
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
    public void undoChange(byte _unnamed0, ushort _unnamed1)
    {

    }
    public void pageMarginChange(byte side, ushort margin)
    {
        if (!isUndoOn())
        {
            var marginInch = (double)((double)margin / (double)WPX_NUM_WPUS_PER_INCH);
            switch (side)
            {
            case WPX_TOP:
                m_currentPage.setMarginTop(marginInch);
                break;
            case WPX_BOTTOM:
                m_currentPage.setMarginBottom(marginInch);
                break;
            default:
                break;
            }
        }
    }
    public void marginChange(byte side, ushort margin)
    {
        if (!isUndoOn())
        {
            if (m_isSubDocument)
                return;
            var marginInch = (double)((double)margin / (double)WPX_NUM_WPUS_PER_INCH);
            switch (side)
            {
            case WPX_LEFT:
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
                break;
            case WPX_RIGHT:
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
                break;
            default:
                break;
            }

        }
    }
    public void pageFormChange(ushort length, ushort width, WpxFormOrientation orientation)
    {
        if (!isUndoOn())
        {
            var lengthInch = (double)((double)length / (double)WPX_NUM_WPUS_PER_INCH);
            var widthInch = (double)((double)width / (double)WPX_NUM_WPUS_PER_INCH);
            if (!m_currentPageHasContent)
            {
                m_currentPage.setFormLength(lengthInch);
                m_currentPage.setFormWidth(widthInch);
                m_currentPage.setFormOrientation(orientation);
            }
        }
    }
    public void headerFooterGroup(byte headerFooterType, byte occurrenceBits, WP3SubDocument subDocument)
    {
        if (m_isSubDocument)
            return;

        if (!isUndoOn())
        {

            bool tempCurrentPageHasContent = m_currentPageHasContent;
            if (headerFooterType <= WP3_HEADER_FOOTER_GROUP_FOOTER_B)
            {
                WpxHeaderFooterType wpxType = ((headerFooterType <= WP3_HEADER_FOOTER_GROUP_HEADER_B) ? WpxHeaderFooterType.Header : WpxHeaderFooterType.Footer);

                WpxHeaderFooterOccurrence wpxOccurrence;
                if (((occurrenceBits & WP3_HEADER_FOOTER_GROUP_EVEN_BIT)) != 0 && ((occurrenceBits & WP3_HEADER_FOOTER_GROUP_ODD_BIT)) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.All;
                else if ((occurrenceBits & WP3_HEADER_FOOTER_GROUP_EVEN_BIT) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.Even;
                else if ((occurrenceBits & WP3_HEADER_FOOTER_GROUP_ODD_BIT) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.Odd;
                else
                    wpxOccurrence = WpxHeaderFooterOccurrence.Never;

                WpxTableList tableList = new();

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
    public void suppressPage(ushort suppressCode)
    {
        if (!isUndoOn())
        {

            if ((suppressCode & WP3_PAGE_GROUP_SUPPRESS_HEADER_A) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_A, true);
            if ((suppressCode & WP3_PAGE_GROUP_SUPPRESS_HEADER_B) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_B, true);
            if ((suppressCode & WP3_PAGE_GROUP_SUPPRESS_FOOTER_A) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_A, true);
            if ((suppressCode & WP3_PAGE_GROUP_SUPPRESS_FOOTER_B) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_B, true);
        }
    }
    public void startTable()
    {
        if (!isUndoOn())
        {
            m_currentPageHasContent = true;
            m_currentTable = new WpxTable();
            m_tableList.add(m_currentTable);
        }
    }
    internal void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList tableList, int _unnamed3 = 0)
    {
        bool oldIsSubDocument = m_isSubDocument;
        m_isSubDocument = true;
        bool oldIsUndoOn = isUndoOn();
        if (subDocumentType == WpxSubDocumentType.HeaderFooter)
        {
            bool oldCurrentPageHasContent = m_currentPageHasContent;
            var oldCurrentTable = m_currentTable;
            WpxTableList oldTableList = m_tableList;
            m_tableList = tableList;

            if (subDocument != null)
                ((WP3SubDocument)subDocument).parse(this);

            m_tableList = oldTableList;
            m_currentTable = oldCurrentTable;
            m_currentPageHasContent = oldCurrentPageHasContent;
        }
        else
        {
            if (subDocument != null)
                ((WP3SubDocument)subDocument).parse(this);
        }
        m_isSubDocument = oldIsSubDocument;
        setUndoOn(oldIsUndoOn);
    }
}

