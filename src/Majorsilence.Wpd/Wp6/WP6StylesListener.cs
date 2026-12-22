// Ported from libwpd (src/lib/WP6StylesListener.h, WP6StylesListener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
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


internal class WP6StylesListener : WpxStylesListener, WP6Listener
{
    internal WP6PrefixData m_prefixData;

    public void setPrefixData(WP6PrefixData prefixData) => m_prefixData = prefixData;

    public WP6PrefixDataPacket getPrefixDataPacket(int prefixID) => m_prefixData?.getPrefixDataPacket(prefixID);

    public string getFontNameForPID(int prefixID) => getPrefixDataPacket(prefixID) is WP6FontDescriptorPacket p ? p.getFontName() : "";

    internal WpxPageSpan m_currentPage = new();
    internal WpxTableList m_tableList = new();
    internal WpxTable m_currentTable;
    internal double m_tempMarginLeft;
    internal double m_tempMarginRight;
    internal bool m_currentPageHasContent;
    internal bool m_isTableDefined;
    internal bool m_isSubDocument;
    internal HashSet<WpxSubDocument> m_subDocuments = new();
    /// Index of the first page span after the last hard page break; -1 stands for the list's end().
    internal int m_pageListHardPageMark;
    public void setDate(ushort _unnamed0, ushort _unnamed1, byte _unnamed2, byte _unnamed3, byte _unnamed4, byte _unnamed5, byte _unnamed6, byte _unnamed7, byte _unnamed8, byte _unnamed9)
    {

    }
    public void setExtendedInformation(ushort _unnamed0, string _unnamed1)
    {

    }
    public void startDocument()
    {

    }
    public void startSubDocument()
    {

    }
    public void setAlignmentCharacter(uint _unnamed0)
    {

    }
    public void setLeaderCharacter(uint _unnamed0, byte _unnamed1)
    {

    }
    public void defineTabStops(bool _unnamed0, List<WpxTabStop> _unnamed1, List<bool> _unnamed2)
    {

    }
    public void insertCharacter(uint _unnamed0)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertTab(byte _unnamed0, double _unnamed1)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void handleLineBreak()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void insertEOL()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void characterColorChange(byte _unnamed0, byte _unnamed1, byte _unnamed2)
    {

    }
    public void characterShadingChange(byte _unnamed0)
    {

    }
    public void highlightChange(bool _unnamed0, RgbsColor _unnamed1)
    {

    }
    public void fontChange(ushort _unnamed0, ushort _unnamed1, string _unnamed2)
    {

    }
    public void attributeChange(bool _unnamed0, byte _unnamed1)
    {

    }
    public void lineSpacingChange(double _unnamed0)
    {

    }
    public void spacingAfterParagraphChange(double _unnamed0, double _unnamed1)
    {

    }
    public void justificationChange(byte _unnamed0)
    {

    }
    public void paragraphMarginChange(byte _unnamed0, short _unnamed1)
    {

    }
    public void indentFirstLineChange(short _unnamed0)
    {

    }
    public void columnChange(WpxTextColumnType _unnamed0, byte _unnamed1, List<double> _unnamed2, List<bool> _unnamed3)
    {

    }
    public void updateOutlineDefinition(ushort _unnamed0, byte[] _unnamed1, byte _unnamed2)
    {

    }
    public void paragraphNumberOn(ushort _unnamed0, byte _unnamed1, byte _unnamed2)
    {

    }
    public void paragraphNumberOff()
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void displayNumberReferenceGroupOn(byte _unnamed0, byte _unnamed1)
    {

    }
    public void displayNumberReferenceGroupOff(byte _unnamed0)
    {
        if (!isUndoOn()) m_currentPageHasContent = true;
    }
    public void styleGroupOn(byte _unnamed0)
    {

    }
    public void styleGroupOff(byte _unnamed0)
    {

    }
    public void globalOn(byte _unnamed0)
    {

    }
    public void globalOff()
    {

    }
    public void noteOff(WpxNoteType _unnamed0)
    {

    }
    public void addTableColumnDefinition(uint _unnamed0, uint _unnamed1, uint _unnamed2, uint _unnamed3, byte _unnamed4)
    {

    }
    public void boxOn(byte _unnamed0, byte _unnamed1, byte _unnamed2, short _unnamed3, byte _unnamed4, byte _unnamed5, byte _unnamed6, short _unnamed7, byte _unnamed8, ushort _unnamed9, byte _unnamed10, ushort _unnamed11, byte _unnamed12, ushort _unnamed13, ushort _unnamed14, string _unnamed15)
    {

    }
    public void boxOff()
    {

    }
    public void insertGraphicsData(ushort _unnamed0)
    {

    }
    internal void _flushText()
    {

    }
    internal void _changeList()
    {

    }
    internal WP6StylesListener(List<WpxPageSpan> pageList, WpxTableList tableList) : base(pageList)
    {
        m_tableList = tableList;
        m_currentTable = null;
        m_tempMarginLeft = 1.0;
        m_tempMarginRight = 1.0;
        m_currentPageHasContent = false;
        m_isTableDefined = false;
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
                    m_pageList.Add(m_currentPage);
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
    public void pageNumberingChange(WpxPageNumberPosition pageNumberingPosition, ushort pageNumberFontPointSize, ushort pageNumberFontPID)
    {
        if (!isUndoOn())
        {
            m_currentPage.setPageNumberPosition(pageNumberingPosition);

            if (pageNumberFontPID != 0)
            {
                string pidFontName = getFontNameForPID(pageNumberFontPID);
                if (pidFontName.Length != 0)
                    m_currentPage.setPageNumberingFontName(pidFontName);
            }

            m_currentPage.setPageNumberingFontSize(Wpx.WpuToFontPointSize(pageNumberFontPointSize));
        }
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
    public void headerFooterGroup(byte headerFooterType, byte occurrenceBits, ushort textPID)
    {
        if (!isUndoOn())
        {

            bool tempCurrentPageHasContent = m_currentPageHasContent;
            if (headerFooterType <= WP6_HEADER_FOOTER_GROUP_FOOTER_B)
            {
                WpxHeaderFooterType wpxType = ((headerFooterType <= WP6_HEADER_FOOTER_GROUP_HEADER_B) ? WpxHeaderFooterType.Header : WpxHeaderFooterType.Footer);

                WpxHeaderFooterOccurrence wpxOccurrence;
                if ((occurrenceBits & WP6_HEADER_FOOTER_GROUP_EVEN_BIT) != 0 && (occurrenceBits & WP6_HEADER_FOOTER_GROUP_ODD_BIT) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.All;
                else if ((occurrenceBits & WP6_HEADER_FOOTER_GROUP_EVEN_BIT) != 0)
                    wpxOccurrence = WpxHeaderFooterOccurrence.Even;
                else
                    wpxOccurrence = WpxHeaderFooterOccurrence.Odd;

                WpxTableList tableList = new();
                m_currentPage.setHeaderFooter(wpxType, headerFooterType, wpxOccurrence,
                                              ((textPID != 0 && getPrefixDataPacket(textPID) != null) ? getPrefixDataPacket(textPID).getSubDocument() : null), tableList);
                _handleSubDocument(((textPID != 0 && getPrefixDataPacket(textPID) != null) ? getPrefixDataPacket(textPID).getSubDocument() : null), WpxSubDocumentType.HeaderFooter, tableList);
            }
            m_currentPageHasContent = tempCurrentPageHasContent;
        }
    }
    public void suppressPageCharacteristics(byte suppressCode)
    {
        if (!isUndoOn())
        {


            if ((suppressCode & WP6_PAGE_GROUP_SUPPRESS_PAGE_NUMBER) != 0)
                m_currentPage.setPageNumberSuppression(true);

            if ((suppressCode & WP6_PAGE_GROUP_SUPPRESS_HEADER_A) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_A, true);
            if ((suppressCode & WP6_PAGE_GROUP_SUPPRESS_HEADER_B) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_HEADER_B, true);
            if ((suppressCode & WP6_PAGE_GROUP_SUPPRESS_FOOTER_A) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_A, true);
            if ((suppressCode & WP6_PAGE_GROUP_SUPPRESS_FOOTER_B) != 0)
                m_currentPage.setHeadFooterSuppression(WPX_FOOTER_B, true);
        }
    }
    public void setPageNumber(ushort pageNumber)
    {
        if (!isUndoOn())
        {
            m_currentPage.setPageNumber(pageNumber);
        }
    }
    public void setPageNumberingType(WpxNumberingType pageNumberingType)
    {
        if (!isUndoOn())
        {
            m_currentPage.setPageNumberingType(pageNumberingType);
        }
    }
    public void defineTable(byte _unnamed0, ushort _unnamed1)
    {
        if (!isUndoOn())
        {
            m_currentPageHasContent = true;
            m_currentTable = new WpxTable();
            m_tableList.add(m_currentTable);
            m_isTableDefined = true;
        }
    }
    public void startTable()
    {
        if (!isUndoOn() && !m_isTableDefined)
        {
            m_currentPageHasContent = true;
            m_currentTable = new WpxTable();
            m_tableList.add(m_currentTable);
            m_isTableDefined = false;
        }
    }
    public void endTable()
    {
        if (!isUndoOn())
        {
            m_isTableDefined = false;
            m_currentTable = null;
        }
    }
    public void insertRow(ushort _unnamed0, bool _unnamed1, bool _unnamed2)
    {
        if (!isUndoOn() && m_currentTable != null)
        {
            m_currentPageHasContent = true;
            m_currentTable.insertRow();
        }
    }
    public void insertCell(byte colSpan, byte rowSpan, byte borderBits, RgbsColor _unnamed3, RgbsColor _unnamed4, RgbsColor _unnamed5, WpxVerticalAlignment _unnamed6, bool _unnamed7, uint _unnamed8)
    {
        if (!isUndoOn() && m_currentTable != null)
        {
            m_currentPageHasContent = true;
            m_currentTable.insertCell(colSpan, rowSpan, borderBits);
        }
    }
    public void noteOn(ushort textPID)
    {
        if (!isUndoOn())
        {
            m_currentPageHasContent = true;
            _handleSubDocument(((textPID != 0 && getPrefixDataPacket(textPID) != null) ? getPrefixDataPacket(textPID).getSubDocument() : null), WpxSubDocumentType.Note, m_tableList);
        }
    }
    public void insertTextBox(WP6SubDocument subDocument)
    {
        if (!isUndoOn() && subDocument != null)
        {
            m_currentPageHasContent = true;
            _handleSubDocument(subDocument, WpxSubDocumentType.TextBox, m_tableList);
        }
    }
    public void commentAnnotation(ushort textPID)
    {
        if (!isUndoOn())
        {
            m_currentPageHasContent = true;
            _handleSubDocument(((textPID != 0 && getPrefixDataPacket(textPID) != null) ? getPrefixDataPacket(textPID).getSubDocument() : null), WpxSubDocumentType.CommentAnnotation, m_tableList);
        }
    }
    internal void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList tableList, int _unnamed3 = 0)
    {
        var oldSubDocuments = new HashSet<WpxSubDocument>(m_subDocuments);

        if (subDocument != null && !oldSubDocuments.Contains(subDocument))
        {
            m_subDocuments.Add(subDocument);
            bool oldIsSubDocument = m_isSubDocument;
            m_isSubDocument = true;
            var oldCurrentTable = m_currentTable;
            if (subDocumentType == WpxSubDocumentType.HeaderFooter)
            {
                bool oldCurrentPageHasContent = m_currentPageHasContent;
                WpxTableList oldTableList = m_tableList;
                m_tableList = tableList;

                if (subDocument != null)
                    ((WP6SubDocument)subDocument).parse(this);
                endTable();

                m_tableList = oldTableList;
                m_currentPageHasContent = oldCurrentPageHasContent;
            }
            else
            {
                if (subDocument != null)
                    ((WP6SubDocument)subDocument).parse(this);
                endTable();
            }
            m_currentTable = oldCurrentTable;
            m_isSubDocument = oldIsSubDocument;
            m_subDocuments = oldSubDocuments;
        }
    }
    public void undoChange(byte undoType, ushort _unnamed1)
    {
        if (undoType == WP6_UNDO_GROUP_INVALID_TEXT_START)
            setUndoOn(true);
        else if (undoType == WP6_UNDO_GROUP_INVALID_TEXT_END)
            setUndoOn(false);
    }
}

