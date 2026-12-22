// Ported from libwpd (src/lib/WP5StylesListener.h, WP5StylesListener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006-2007 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP5StylesListener : WpxStylesListener, WP5Listener
{
    internal WP5PrefixData m_prefixData;

    public void setPrefixData(WP5PrefixData prefixData) => m_prefixData = prefixData;

    public WP5GeneralPacketData getGeneralPacketData(int type) => m_prefixData?.getGeneralPacketData(type);

    internal WpxPageSpan m_currentPage = new();
    internal WpxPageSpan m_nextPage = new();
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
    public void setFont(string _unnamed0, double _unnamed1)
    {

    }
    public void setTabs(List<WpxTabStop> _unnamed0, ushort _unnamed1)
    {

    }
    public void insertCharacter(uint _unnamed0)
    {
         m_currentPageHasContent = true;
    }
    public void insertTab(byte _unnamed0, double _unnamed1)
    {
         m_currentPageHasContent = true;
    }
    public void insertIndent(byte _unnamed0, double _unnamed1)
    {
         m_currentPageHasContent = true;
    }
    public void characterColorChange(byte _unnamed0, byte _unnamed1, byte _unnamed2)
    {

    }
    public void insertPageNumber() { }
    public void insertEOL()
    {
         m_currentPageHasContent = true;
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
    public void defineTable(byte _unnamed0, ushort _unnamed1)
    {

    }
    public void addTableColumnDefinition(uint _unnamed0, uint _unnamed1, uint _unnamed2, uint _unnamed3, byte _unnamed4)
    {

    }
    public void endTable()
    {

    }
    public void insertNoteReference(string _unnamed0)
    {

    }
    public void insertNote(WpxNoteType _unnamed0, WP5SubDocument _unnamed1)
    {

    }
    public void boxOn(byte _unnamed0, byte _unnamed1, ushort _unnamed2, ushort _unnamed3, ushort _unnamed4, ushort _unnamed5)
    {

    }
    public void boxOff()
    {

    }
    public void insertGraphicsData(RvngBinaryData _unnamed0)
    {

    }
    internal WP5StylesListener(List<WpxPageSpan> pageList, WpxTableList tableList) : base(pageList)
    {
        m_tableList = tableList;
        m_currentTable = null;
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
                    m_pageListHardPageMark = m_pageList.Count - 1;
            }
            m_currentPage = new WpxPageSpan(m_pageList[^1], 0.0, 0.0);
            m_currentPage.setPageSpan(1);

            List<WpxHeaderFooter> headerFooterList = m_nextPage.getHeaderFooterList();
            foreach (var hf in headerFooterList)
            {
                if (hf.getOccurrence() != WpxHeaderFooterOccurrence.Never)
                {
                    m_currentPage.setHeaderFooter(hf.getType(), hf.getInternalType(),
                                                  hf.getOccurrence(), hf.getSubDocument(), hf.getTableList());
                    _handleSubDocument(hf.getSubDocument(), WpxSubDocumentType.HeaderFooter, hf.getTableList());
                }
                else
                    m_currentPage.setHeaderFooter(hf.getType(), hf.getInternalType(),
                                                  hf.getOccurrence(), null, hf.getTableList());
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
    public void pageMarginChange(byte side, ushort margin)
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
    public void pageFormChange(ushort length, ushort width, WpxFormOrientation orientation)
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
    public void headerFooterGroup(byte headerFooterType, byte occurrenceBits, WP5SubDocument subDocument)
    {
        if (!isUndoOn())
        {

            bool tempCurrentPageHasContent = m_currentPageHasContent;
            if (headerFooterType <= WP5_HEADER_FOOTER_GROUP_FOOTER_B)
            {
                WpxHeaderFooterType wpxType = ((headerFooterType <= WP5_HEADER_FOOTER_GROUP_HEADER_B) ? WpxHeaderFooterType.Header : WpxHeaderFooterType.Footer);

                WpxHeaderFooterOccurrence wpxOccurrence;
                if ((occurrenceBits & WP5_HEADER_FOOTER_GROUP_ALL_BIT) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.All;
                else if ((occurrenceBits & WP5_HEADER_FOOTER_GROUP_EVEN_BIT) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.Even;
                else if ((occurrenceBits & WP5_HEADER_FOOTER_GROUP_ODD_BIT) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.Odd;
                else
                    wpxOccurrence = WpxHeaderFooterOccurrence.Never;
                WpxTableList tableList = new();

                if ((wpxType == WpxHeaderFooterType.Header) && tempCurrentPageHasContent)
                {
                    if (wpxOccurrence != WpxHeaderFooterOccurrence.Never)
                        m_nextPage.setHeaderFooter(wpxType, headerFooterType, wpxOccurrence, subDocument, tableList);
                    else
                        m_nextPage.setHeaderFooter(wpxType, headerFooterType, wpxOccurrence, null, tableList);
                }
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
            }
            m_currentPageHasContent = tempCurrentPageHasContent;
        }
    }
    public void suppressPageCharacteristics(byte suppressCode)
    {
        if (!isUndoOn())
        {

            if ((suppressCode & WP5_PAGE_GROUP_SUPPRESS_HEADER_A) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_A, true);
            if ((suppressCode & WP5_PAGE_GROUP_SUPPRESS_HEADER_B) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_B, true);
            if ((suppressCode & WP5_PAGE_GROUP_SUPPRESS_FOOTER_A) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_A, true);
            if ((suppressCode & WP5_PAGE_GROUP_SUPPRESS_FOOTER_B) != 0)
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
    public void insertRow(ushort _unnamed0, bool _unnamed1, bool _unnamed2)
    {
        if (!isUndoOn())
        {
            m_currentPageHasContent = true;
            if (m_currentTable == null)
                throw new WpdParseException();
            m_currentTable.insertRow();
        }
    }
    public void insertCell(byte colSpan, byte rowSpan, byte borderBits, RgbsColor _unnamed3, RgbsColor _unnamed4, RgbsColor _unnamed5, WpxVerticalAlignment _unnamed6, bool _unnamed7, uint _unnamed8)
    {
        if (!isUndoOn())
        {
            m_currentPageHasContent = true;
            if (m_currentTable == null)
                throw new WpdParseException();
            m_currentTable.insertCell(colSpan, rowSpan, borderBits);
        }
    }
    internal void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList tableList, int _unnamed3 = 0)
    {
        if (!isUndoOn())
        {
            bool oldIsSubDocument = m_isSubDocument;
            m_isSubDocument = true;
            if (subDocumentType == WpxSubDocumentType.HeaderFooter)
            {
                bool oldCurrentPageHasContent = m_currentPageHasContent;
                var oldCurrentTable = m_currentTable;
                WpxTableList oldTableList = m_tableList;
                m_tableList = tableList;

                if (subDocument != null)
                    ((WP5SubDocument)subDocument).parse(this);

                m_tableList = oldTableList;
                m_currentTable = oldCurrentTable;
                m_currentPageHasContent = oldCurrentPageHasContent;
            }
            else
            {
                if (subDocument != null)
                    ((WP5SubDocument)subDocument).parse(this);
            }
            m_isSubDocument = oldIsSubDocument;
        }
    }
}

