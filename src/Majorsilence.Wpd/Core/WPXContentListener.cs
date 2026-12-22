// Ported from libwpd (src/lib/WPXContentListener.h, WPXContentListener.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WpxTableDefinition
{
    internal byte m_positionBits;
    internal double m_leftOffset;
    internal List<WpxColumnDefinition> m_columns = new();
    internal List<WpxColumnProperties> m_columnsProperties = new();
    internal WpxTableDefinition()
    {

    }
}

internal class WpxContentParsingState
{
    internal uint m_textAttributeBits;
    internal double m_fontSize;
    internal string m_fontName;
    internal RgbsColor m_fontColor;
    internal RgbsColor m_highlightColor;
    internal bool m_isParagraphColumnBreak;
    internal bool m_isParagraphPageBreak;
    internal byte m_paragraphJustification;
    internal byte m_tempParagraphJustification;
    internal double m_paragraphLineSpacing;
    internal bool m_isDocumentStarted;
    internal bool m_isPageSpanOpened;
    internal bool m_isSectionOpened;
    internal bool m_isPageSpanBreakDeferred;
    internal bool m_isHeaderFooterWithoutParagraph;
    internal bool m_isSpanOpened;
    internal bool m_isParagraphOpened;
    internal bool m_isListElementOpened;
    internal bool m_firstParagraphInPageSpan;
    internal List<uint> m_numRowsToSkip = new();
    internal WpxTableDefinition m_tableDefinition = new();
    internal int m_currentTableCol;
    internal int m_currentTableRow;
    internal int m_currentTableCellNumberInRow;
    internal bool m_isTableOpened;
    internal bool m_isTableRowOpened;
    internal bool m_isTableColumnOpened;
    internal bool m_isTableCellOpened;
    internal bool m_wasHeaderRow;
    internal bool m_isCellWithoutParagraph;
    internal bool m_isRowWithoutCell;
    internal uint m_cellAttributeBits;
    internal byte m_paragraphJustificationBeforeTable;
    internal uint m_currentPage;
    internal uint m_numPagesRemainingInSpan;
    internal uint m_currentPageNumber;
    internal bool m_sectionAttributesChanged;
    internal uint m_numColumns;
    internal List<WpxColumnDefinition> m_textColumns = new();
    internal bool m_isTextColumnWithoutParagraph;
    internal double m_pageFormLength;
    internal double m_pageFormWidth;
    internal WpxFormOrientation m_pageFormOrientation;
    internal double m_pageMarginLeft;
    internal double m_pageMarginRight;
    internal double m_pageMarginTop;
    internal double m_pageMarginBottom;
    internal double m_paragraphMarginLeft;
    internal double m_paragraphMarginRight;
    internal double m_paragraphMarginTop;
    internal double m_paragraphMarginBottom;
    internal double m_leftMarginByPageMarginChange;
    internal double m_rightMarginByPageMarginChange;
    internal double m_sectionMarginLeft;
    internal double m_sectionMarginRight;
    internal double m_leftMarginByParagraphMarginChange;
    internal double m_rightMarginByParagraphMarginChange;
    internal double m_leftMarginByTabs;
    internal double m_rightMarginByTabs;
    internal double m_listReferencePosition;
    internal double m_listBeginPosition;
    internal double m_paragraphTextIndent;
    internal double m_textIndentByParagraphIndentChange;
    internal double m_textIndentByTabs;
    internal byte m_currentListLevel;
    internal uint m_alignmentCharacter;
    internal List<WpxTabStop> m_tabStops = new();
    internal bool m_isTabPositionRelative;
    internal HashSet<WpxSubDocument> m_subDocuments = new();
    internal bool m_inSubDocument;
    internal bool m_isNote;
    internal WpxSubDocumentType m_subDocumentType;
    internal WpxContentParsingState()
    {
        m_textAttributeBits = 0;
        m_fontSize = 12.0;
        m_fontName = new string("Times New Roman");
        m_fontColor = new RgbsColor(0x00,0x00,0x00,0x64);
        m_isParagraphColumnBreak = false;
        m_isParagraphPageBreak = false;
        m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_LEFT;
        m_tempParagraphJustification = 0;
        m_paragraphLineSpacing = 1.0;
        m_isDocumentStarted = false;
        m_isPageSpanOpened = false;
        m_isSectionOpened = false;
        m_isPageSpanBreakDeferred = false;
        m_isHeaderFooterWithoutParagraph = false;
        m_isSpanOpened = false;
        m_isParagraphOpened = false;
        m_isListElementOpened = false;
        m_firstParagraphInPageSpan = true;
        m_currentTableCol = 0;
        m_currentTableRow = 0;
        m_currentTableCellNumberInRow = 0;
        m_isTableOpened = false;
        m_isTableRowOpened = false;
        m_isTableColumnOpened = false;
        m_isTableCellOpened = false;
        m_wasHeaderRow = false;
        m_isCellWithoutParagraph = false;
        m_isRowWithoutCell = false;
        m_cellAttributeBits = 0x00000000;
        m_paragraphJustificationBeforeTable = WPX_PARAGRAPH_JUSTIFICATION_LEFT;
        m_currentPage = 0;
        m_numPagesRemainingInSpan = 0;
        m_currentPageNumber = 1;
        m_sectionAttributesChanged = false;
        m_numColumns = 1;
        m_isTextColumnWithoutParagraph = false;
        m_pageFormLength = 11.0;
        m_pageFormWidth = 8.5f;
        m_pageFormOrientation = WpxFormOrientation.Portrait;
        m_pageMarginLeft = 1.0;
        m_pageMarginRight = 1.0;
        m_pageMarginTop = 1.0;
        m_pageMarginBottom = 1.0;
        m_paragraphMarginLeft = 0.0;
        m_paragraphMarginRight = 0.0;
        m_paragraphMarginTop = 0.0;
        m_paragraphMarginBottom = 0.0;
        m_leftMarginByPageMarginChange = 0.0;
        m_rightMarginByPageMarginChange = 0.0;
        m_sectionMarginLeft = 0.0;
        m_sectionMarginRight = 0.0;
        m_leftMarginByParagraphMarginChange = 0.0;
        m_rightMarginByParagraphMarginChange = 0.0;
        m_leftMarginByTabs = 0.0;
        m_rightMarginByTabs = 0.0;
        m_listReferencePosition = 0.0;
        m_listBeginPosition = 0.0;
        m_paragraphTextIndent = 0.0;
        m_textIndentByParagraphIndentChange = 0.0;
        m_textIndentByTabs = 0.0;
        m_currentListLevel = 0;
        m_alignmentCharacter = '.';
        m_isTabPositionRelative = false;
        m_inSubDocument = false;
        m_isNote = false;
        m_subDocumentType = WpxSubDocumentType.None;

    }
}

internal abstract class WpxContentListener : WpxListener
{
    internal WpxContentParsingState m_ps;
    internal IRvngTextInterface m_documentInterface;
    internal RvngPropertyList m_metaData = new();
    internal uint m_subDocumentParses;
    internal WpxContentListener(List<WpxPageSpan> pageList, IRvngTextInterface documentInterface) : base(pageList)
    {
        m_ps = new WpxContentParsingState();
        m_documentInterface = documentInterface;
        m_subDocumentParses = 0;

    }
    internal void startDocument()
    {
        if (!m_ps.m_isDocumentStarted)
        {
            m_documentInterface.StartDocument(new RvngPropertyList());



            m_documentInterface.SetDocumentMetaData(m_metaData);

        }

        m_ps.m_isDocumentStarted = true;
    }
    internal void startSubDocument()
    {
        m_ps.m_isDocumentStarted = true;
        m_ps.m_inSubDocument = true;
    }
    internal void endDocument()
    {
        if (!m_ps.m_isPageSpanOpened)
            _openSpan();

        if (m_ps.m_isTableOpened)
            _closeTable();
        if (m_ps.m_isParagraphOpened)
            _closeParagraph();
        if (m_ps.m_isListElementOpened)
            _closeListElement();

        m_ps.m_currentListLevel = 0;
        _changeList();


        _closeSection();
        _closePageSpan();
        m_documentInterface.EndDocument();
    }
    internal void endSubDocument()
    {
        if (m_ps.m_isTableOpened)
            _closeTable();
        if (m_ps.m_isParagraphOpened)
            _closeParagraph();
        if (m_ps.m_isListElementOpened)
            _closeListElement();

        m_ps.m_currentListLevel = 0;
        _changeList();
    }
    internal void _openSection()
    {
        if (!m_ps.m_isSectionOpened)
        {
            if (!m_ps.m_isPageSpanOpened)
                _openPageSpan();

            RvngPropertyList propList = new();

            propList.Insert("fo:margin-left", m_ps.m_sectionMarginLeft);
            propList.Insert("fo:margin-right", m_ps.m_sectionMarginRight);
            if (m_ps.m_numColumns > 1)
            {
                propList.Insert("librevenge:margin-bottom", 1.0);
                propList.Insert("text:dont-balance-text-columns", false);
            }
            else
                propList.Insert("librevenge:margin-bottom", 0.0);

            RvngPropertyListVector columns = new();
            foreach (var textColumn in m_ps.m_textColumns)
            {
                RvngPropertyList column = new();

                column.Insert("style:rel-width", textColumn.m_width * 1440.0, RvngUnit.Twip);
                column.Insert("fo:start-indent", textColumn.m_leftGutter);
                column.Insert("fo:end-indent", textColumn.m_rightGutter);
                columns.Append(column);
            }
            if (columns.Count != 0)
                propList.Insert("style:columns", columns);
            if (!m_ps.m_isSectionOpened)
                m_documentInterface.OpenSection(propList);

            m_ps.m_sectionAttributesChanged = false;
            m_ps.m_isSectionOpened = true;
        }
    }
    internal void _closeSection()
    {
        if (m_ps.m_isSectionOpened && !m_ps.m_isTableOpened)
        {
            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();
            _changeList();

            m_documentInterface.CloseSection();

            m_ps.m_sectionAttributesChanged = false;
            m_ps.m_isSectionOpened = false;
        }
    }
    internal void _insertPageNumberParagraph(WpxPageNumberPosition position, WpxNumberingType numberingType, string fontName, double fontSize)
    {
        RvngPropertyList propList = new();
        switch (position)
        {
        case WpxPageNumberPosition.TopLeft:
        case WpxPageNumberPosition.BottomLeft:

            propList.Insert("fo:text-align", "left");
            break;
        case WpxPageNumberPosition.TopRight:
        case WpxPageNumberPosition.BottomRight:
            propList.Insert("fo:text-align", "end");
            break;
        case WpxPageNumberPosition.TopCenter:
        case WpxPageNumberPosition.BottomCenter:
        case WpxPageNumberPosition.None:
        case WpxPageNumberPosition.TopLeftAndRight:
        case WpxPageNumberPosition.BottomLeftAndRight:
        case WpxPageNumberPosition.TopInsideLeftAndRight:
        case WpxPageNumberPosition.BottomInsideLeftAndRight:
        default:
            propList.Insert("fo:text-align", "center");
            break;
        }

        m_documentInterface.OpenParagraph(propList);

        propList.Clear();
        propList.Insert("style:font-name", fontName);
        propList.Insert("fo:font-size", fontSize, RvngUnit.Point);
        m_documentInterface.OpenSpan(propList);


        propList.Clear();
        propList.Insert("style:num-format", Wpx.NumberingTypeToString(numberingType));
        propList.Insert("librevenge:field-type", "text:page-number");
        m_documentInterface.InsertField(propList);

        propList.Clear();
        m_documentInterface.CloseSpan();

        m_documentInterface.CloseParagraph();
    }
    internal void _openPageSpan()
    {
        if (m_ps.m_isPageSpanOpened)
            return;

        if (!m_ps.m_isDocumentStarted)
            startDocument();


        if (m_ps.m_leftMarginByPageMarginChange != 0)
            m_ps.m_leftMarginByPageMarginChange += m_ps.m_pageMarginLeft;
        if (m_ps.m_rightMarginByPageMarginChange != 0)
            m_ps.m_rightMarginByPageMarginChange += m_ps.m_pageMarginRight;
        if (m_ps.m_sectionMarginLeft != 0)
            m_ps.m_sectionMarginLeft += m_ps.m_pageMarginLeft;
        if (m_ps.m_sectionMarginRight != 0)
            m_ps.m_sectionMarginRight += m_ps.m_pageMarginRight;
        m_ps.m_listReferencePosition += m_ps.m_pageMarginLeft;
        m_ps.m_listBeginPosition += m_ps.m_pageMarginLeft;

        if (m_pageList.Count == 0 || (m_ps.m_currentPage >= m_pageList.Count))
        {

            throw new WpdParseException();
        }

        WpxPageSpan currentPage = m_pageList[(int)m_ps.m_currentPage];

        RvngPropertyList propList = new();
        propList.Insert("librevenge:num-pages", currentPage.getPageSpan());

        propList.Insert("librevenge:is-last-page-span", ((m_ps.m_currentPage + 1 == m_pageList.Count) ? true : false));
        propList.Insert("fo:page-height", currentPage.getFormLength());
        propList.Insert("fo:page-width", currentPage.getFormWidth());
        if (currentPage.getFormOrientation() == WpxFormOrientation.Landscape)
            propList.Insert("style:print-orientation", "landscape");
        else
            propList.Insert("style:print-orientation", "portrait");
        propList.Insert("fo:margin-left", currentPage.getMarginLeft());
        propList.Insert("fo:margin-right", currentPage.getMarginRight());
        propList.Insert("fo:margin-top", currentPage.getMarginTop());
        propList.Insert("fo:margin-bottom", currentPage.getMarginBottom());

        if (!m_ps.m_isPageSpanOpened)
            m_documentInterface.OpenPageSpan(propList);

        m_ps.m_isPageSpanOpened = true;

        m_ps.m_pageFormWidth = currentPage.getFormWidth();
        m_ps.m_pageMarginLeft = currentPage.getMarginLeft();
        m_ps.m_pageMarginRight = currentPage.getMarginRight();
        m_ps.m_pageMarginTop = currentPage.getMarginTop();
        m_ps.m_pageMarginBottom = currentPage.getMarginBottom();



        if (m_ps.m_leftMarginByPageMarginChange != 0)
            m_ps.m_leftMarginByPageMarginChange -= m_ps.m_pageMarginLeft;
        if (m_ps.m_rightMarginByPageMarginChange != 0)
            m_ps.m_rightMarginByPageMarginChange -= m_ps.m_pageMarginRight;
        if (m_ps.m_sectionMarginLeft != 0)
            m_ps.m_sectionMarginLeft -= m_ps.m_pageMarginLeft;
        if (m_ps.m_sectionMarginRight != 0)
            m_ps.m_sectionMarginRight -= m_ps.m_pageMarginRight;
        m_ps.m_listReferencePosition -= m_ps.m_pageMarginLeft;
        m_ps.m_listBeginPosition -= m_ps.m_pageMarginLeft;

        m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange + m_ps.m_leftMarginByParagraphMarginChange
                                      + m_ps.m_leftMarginByTabs;
        m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange + m_ps.m_rightMarginByParagraphMarginChange
                                       + m_ps.m_rightMarginByTabs;




        bool pageNumberInserted = false;

        List<WpxHeaderFooter> headerFooterList = currentPage.getHeaderFooterList();
        foreach (var hf in headerFooterList)
        {
            if ((hf.getOccurrence() != WpxHeaderFooterOccurrence.Never) && !currentPage.getHeaderFooterSuppression(hf.getInternalType()))
            {
                propList.Clear();
                switch (hf.getOccurrence())
                {
                case WpxHeaderFooterOccurrence.Odd:
                    propList.Insert("librevenge:occurrence", "odd");
                    break;
                case WpxHeaderFooterOccurrence.Even:
                    propList.Insert("librevenge:occurrence", "even");
                    break;
                case WpxHeaderFooterOccurrence.All:
                    propList.Insert("librevenge:occurrence", "all");
                    break;
                case WpxHeaderFooterOccurrence.Never:
                default:
                    break;
                }

                if (hf.getType() == WpxHeaderFooterType.Header)
                {
                    m_documentInterface.OpenHeader(propList);
                    if (!currentPage.getPageNumberSuppression() &&
                            ((currentPage.getPageNumberPosition() >= WpxPageNumberPosition.TopLeft &&
                              currentPage.getPageNumberPosition() <= WpxPageNumberPosition.TopLeftAndRight) ||
                             currentPage.getPageNumberPosition() == WpxPageNumberPosition.TopInsideLeftAndRight))
                    {
                        _insertPageNumberParagraph(currentPage.getPageNumberPosition(), currentPage.getPageNumberingType(),
                                                   currentPage.getPageNumberingFontName(), currentPage.getPageNumberingFontSize());
                        pageNumberInserted = true;
                    }
                }
                else
                    m_documentInterface.OpenFooter(propList);


                handleSubDocument(hf.getSubDocument(), WpxSubDocumentType.HeaderFooter, hf.getTableList(), 0);

                if (hf.getType() == WpxHeaderFooterType.Header)
                    m_documentInterface.CloseHeader();
                else
                {
                    if (currentPage.getPageNumberPosition() >= WpxPageNumberPosition.BottomLeft &&
                            currentPage.getPageNumberPosition() != WpxPageNumberPosition.TopInsideLeftAndRight &&
                            !currentPage.getPageNumberSuppression())
                    {
                        _insertPageNumberParagraph(currentPage.getPageNumberPosition(), currentPage.getPageNumberingType(),
                                                   currentPage.getPageNumberingFontName(), currentPage.getPageNumberingFontSize());
                        pageNumberInserted = true;
                    }
                    m_documentInterface.CloseFooter();
                }


            }
        }

        if (!pageNumberInserted && currentPage.getPageNumberPosition() != WpxPageNumberPosition.None && !currentPage.getPageNumberSuppression())
        {
            if (currentPage.getPageNumberPosition() >= WpxPageNumberPosition.BottomLeft &&
                    currentPage.getPageNumberPosition() != WpxPageNumberPosition.TopInsideLeftAndRight)
            {
                propList.Clear();
                propList.Insert("librevenge:occurrence", "all");
                m_documentInterface.OpenFooter(propList);
                _insertPageNumberParagraph(currentPage.getPageNumberPosition(), currentPage.getPageNumberingType(),
                                           currentPage.getPageNumberingFontName(), currentPage.getPageNumberingFontSize());
                m_documentInterface.CloseFooter();
            }
            else
            {
                propList.Clear();
                propList.Insert("librevenge:occurrence", "all");
                m_documentInterface.OpenHeader(propList);
                _insertPageNumberParagraph(currentPage.getPageNumberPosition(), currentPage.getPageNumberingType(),
                                           currentPage.getPageNumberingFontName(), currentPage.getPageNumberingFontSize());
                m_documentInterface.CloseHeader();
            }
        }


        m_ps.m_firstParagraphInPageSpan = true;


        m_ps.m_pageFormLength = currentPage.getFormLength();
        m_ps.m_pageFormWidth = currentPage.getFormWidth();
        m_ps.m_pageFormOrientation = currentPage.getFormOrientation();
        m_ps.m_pageMarginLeft = currentPage.getMarginLeft();
        m_ps.m_pageMarginRight = currentPage.getMarginRight();

        m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange + m_ps.m_leftMarginByParagraphMarginChange
                                      + m_ps.m_leftMarginByTabs;
        m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange + m_ps.m_rightMarginByParagraphMarginChange
                                       + m_ps.m_rightMarginByTabs;

        m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange + m_ps.m_textIndentByTabs;

        m_ps.m_numPagesRemainingInSpan = (uint)(currentPage.getPageSpan() - 1);
        m_ps.m_currentPage++;
    }
    internal void _closePageSpan()
    {
        if (m_ps.m_isPageSpanOpened)
        {
            if (m_ps.m_isSectionOpened)
                _closeSection();

            m_documentInterface.ClosePageSpan();
        }

        m_ps.m_isPageSpanOpened = false;
        m_ps.m_isPageSpanBreakDeferred = false;
    }
    internal virtual void _openParagraph()
    {
        if (m_ps.m_isTableOpened && !m_ps.m_isTableCellOpened)
            return;

        if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
        {
            if (!m_ps.m_isTableOpened && (!m_ps.m_inSubDocument || m_ps.m_subDocumentType == WpxSubDocumentType.TextBox))
            {
                if (m_ps.m_sectionAttributesChanged)
                    _closeSection();

                if (!m_ps.m_isSectionOpened)
                    _openSection();
            }

            RvngPropertyListVector tabStops = new();
            _getTabStops(tabStops);

            RvngPropertyList propList = new();
            _appendParagraphProperties(propList);
            if (tabStops.Count != 0)
                propList.Insert("style:tab-stops", tabStops);

            if (!m_ps.m_isParagraphOpened)
                m_documentInterface.OpenParagraph(propList);

            _resetParagraphState();
            m_ps.m_firstParagraphInPageSpan = false;
        }
    }
    internal void _resetParagraphState(bool isListElement = false)
    {
        m_ps.m_isParagraphColumnBreak = false;
        m_ps.m_isParagraphPageBreak = false;
        if (isListElement)
        {
            m_ps.m_isListElementOpened = true;
            m_ps.m_isParagraphOpened = false;
        }
        else
        {
            m_ps.m_isListElementOpened = false;
            m_ps.m_isParagraphOpened = true;
        }
        m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange + m_ps.m_leftMarginByParagraphMarginChange;
        m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange + m_ps.m_rightMarginByParagraphMarginChange;
        m_ps.m_leftMarginByTabs = 0.0;
        m_ps.m_rightMarginByTabs = 0.0;
        m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange;
        m_ps.m_textIndentByTabs = 0.0;
        m_ps.m_isCellWithoutParagraph = false;
        m_ps.m_isTextColumnWithoutParagraph = false;
        m_ps.m_isHeaderFooterWithoutParagraph = false;
        m_ps.m_tempParagraphJustification = 0;
        m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        m_ps.m_listBeginPosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
    }
    internal static void _appendJustification(RvngPropertyList propList, int justification)
    {
        switch (justification)
        {
        case WPX_PARAGRAPH_JUSTIFICATION_LEFT:

            propList.Insert("fo:text-align", "left");
            break;
        case WPX_PARAGRAPH_JUSTIFICATION_CENTER:
            propList.Insert("fo:text-align", "center");
            break;
        case WPX_PARAGRAPH_JUSTIFICATION_RIGHT:
            propList.Insert("fo:text-align", "end");
            break;
        case WPX_PARAGRAPH_JUSTIFICATION_FULL:
            propList.Insert("fo:text-align", "justify");
            break;
        case WPX_PARAGRAPH_JUSTIFICATION_FULL_ALL_LINES:
            propList.Insert("fo:text-align", "justify");
            propList.Insert("fo:text-align-last", "justify");
            break;
        default:
            break;
        }
    }
    internal void _appendParagraphProperties(RvngPropertyList propList, bool isListElement = false)
    {
        int justification;
        if (m_ps.m_tempParagraphJustification != 0)
            justification = m_ps.m_tempParagraphJustification;
        else
            justification = m_ps.m_paragraphJustification;
        _appendJustification(propList, justification);

        if (!m_ps.m_isTableOpened)
        {

            if (isListElement)
            {
                propList.Insert("fo:margin-left", (m_ps.m_listBeginPosition - m_ps.m_paragraphTextIndent));
                propList.Insert("fo:text-indent", m_ps.m_paragraphTextIndent);
            }
            else
            {
                propList.Insert("fo:margin-left", m_ps.m_paragraphMarginLeft);
                propList.Insert("fo:text-indent", m_ps.m_listReferencePosition - m_ps.m_paragraphMarginLeft);
            }
            propList.Insert("fo:margin-right", m_ps.m_paragraphMarginRight);
        }
        propList.Insert("fo:margin-top", m_ps.m_paragraphMarginTop);
        propList.Insert("fo:margin-bottom", m_ps.m_paragraphMarginBottom);
        propList.Insert("fo:line-height", m_ps.m_paragraphLineSpacing, RvngUnit.Percent);

        if (!m_ps.m_inSubDocument && m_ps.m_firstParagraphInPageSpan)
        {
            var currentPageSpanIter = 0;
            for (uint i = 0; i < (uint)(m_ps.m_currentPage - 1); i += (uint)m_pageList[currentPageSpanIter].getPageSpan())
                ++currentPageSpanIter;

            WpxPageSpan currentPage = m_pageList[currentPageSpanIter];
            if (currentPage.getPageNumberOverriden())
                propList.Insert("style:page-number", currentPage.getPageNumberOverride());
        }

        _insertBreakIfNecessary(propList);
    }
    internal void _insertText(string textBuffer)
    {
        if (textBuffer.Length <= 0)
            return;

        string tmpText = "";
        const char ASCII_SPACE = (char)0x0020;

        int numConsecutiveSpaces = 0;
        foreach (var ch in textBuffer)
        {
            if (ch == ASCII_SPACE)
                numConsecutiveSpaces++;
            else
                numConsecutiveSpaces = 0;

            if (numConsecutiveSpaces > 1)
            {
                if (tmpText.Length > 0)
                {
                    m_documentInterface.InsertText(tmpText);
                    tmpText = "";
                }

                m_documentInterface.InsertSpace();
            }
            else
            {
                tmpText += ch;
            }
        }

        m_documentInterface.InsertText(tmpText);
    }
    internal void _insertBreakIfNecessary(RvngPropertyList propList)
    {
        if (m_ps.m_isParagraphPageBreak && !m_ps.m_inSubDocument)
            propList.Insert("fo:break-before", "page");
        else if (m_ps.m_isParagraphColumnBreak)
        {
            if (m_ps.m_numColumns > 1)
                propList.Insert("fo:break-before", "column");
            else
                propList.Insert("fo:break-before", "page");
        }
    }
    internal void _getTabStops(RvngPropertyListVector tabStops)
    {
        for (size_t i=0; i<m_ps.m_tabStops.Count; i++)
        {
            double position = m_ps.m_tabStops[i].m_position;
            if (m_ps.m_isTabPositionRelative)
                position -= m_ps.m_leftMarginByTabs;
            else
                position -= m_ps.m_paragraphMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_pageMarginLeft;
            if (position < 0.00005f && position > -0.00005f)
                position = 0.0;

            if (m_ps.m_pageFormWidth > 0 && fabs(position) > 10*m_ps.m_pageFormWidth)
                continue;

            RvngPropertyList tmpTabStop = new();


            switch (m_ps.m_tabStops[i].m_alignment)
            {
            case WpxTabAlignment.Right:
                tmpTabStop.Insert("style:type", "right");
                break;
            case WpxTabAlignment.Center:
                tmpTabStop.Insert("style:type", "center");
                break;
            case WpxTabAlignment.Decimal:
                tmpTabStop.Insert("style:type", "char");
                tmpTabStop.Insert("style:char", ".");
                break;
            case WpxTabAlignment.Left:
            case WpxTabAlignment.Bar:
            default:
                break;
            }


            if (m_ps.m_tabStops[i].m_leaderCharacter != 0x0000)
            {
                string sLeader;
                sLeader = ((char)(m_ps.m_tabStops[i].m_leaderCharacter & 0xFF)).ToString();
                tmpTabStop.Insert("style:leader-text", sLeader);
                tmpTabStop.Insert("style:leader-style", "solid");
            }

            tmpTabStop.Insert("style:position", position);



            tabStops.Append(tmpTabStop);
        }
    }
    internal void _closeParagraph()
    {
        if (m_ps.m_isParagraphOpened)
        {
            if (m_ps.m_isSpanOpened)
                _closeSpan();

            m_documentInterface.CloseParagraph();
        }

        m_ps.m_isParagraphOpened = false;
        m_ps.m_currentListLevel = 0;

        if (!m_ps.m_isTableOpened && m_ps.m_isPageSpanBreakDeferred && !m_ps.m_inSubDocument)
            _closePageSpan();
    }
    internal void _openListElement()
    {
        if (m_ps.m_isTableOpened && !m_ps.m_isTableCellOpened)
            return;

        if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
        {
            if (!m_ps.m_isTableOpened && (!m_ps.m_inSubDocument || m_ps.m_subDocumentType == WpxSubDocumentType.TextBox))
            {
                if (m_ps.m_sectionAttributesChanged)
                    _closeSection();

                if (!m_ps.m_isSectionOpened)
                    _openSection();
            }

            RvngPropertyList propList = new();
            _appendParagraphProperties(propList, true);

            RvngPropertyListVector tabStops = new();
            _getTabStops(tabStops);
            if (tabStops.Count != 0)
                propList.Insert("style:tab-stops", tabStops);

            if (!m_ps.m_isListElementOpened)
                m_documentInterface.OpenListElement(propList);
            _resetParagraphState(true);
        }
    }
    internal void _closeListElement()
    {
        if (m_ps.m_isListElementOpened)
        {
            if (m_ps.m_isSpanOpened)
                _closeSpan();

            m_documentInterface.CloseListElement();
        }

        m_ps.m_isListElementOpened = false;
        m_ps.m_currentListLevel = 0;

        if (!m_ps.m_isTableOpened && m_ps.m_isPageSpanBreakDeferred && !m_ps.m_inSubDocument)
            _closePageSpan();
    }
    internal void _openSpan()
    {
        if (m_ps.m_isTableOpened && !m_ps.m_isTableCellOpened)
            return;

        if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            _changeList();
        if (m_ps.m_currentListLevel == 0)
            _openParagraph();
        else
            _openListElement();



        uint attributeBits = (m_ps.m_textAttributeBits | m_ps.m_cellAttributeBits);
        byte fontSizeAttributes;
        double fontSizeChange;

        if ((m_ps.m_cellAttributeBits & 0x0000001f) != 0x00000000)
            fontSizeAttributes = (byte)(m_ps.m_cellAttributeBits & 0x0000001f);
        else
            fontSizeAttributes = (byte)(m_ps.m_textAttributeBits & 0x0000001f);
        switch (fontSizeAttributes)
        {
        case 0x01:
            fontSizeChange = 2.0;
            break;
        case 0x02:
            fontSizeChange = 1.5f;
            break;
        case 0x04:
            fontSizeChange = 1.2f;
            break;
        case 0x08:
            fontSizeChange = 0.8f;
            break;
        case 0x10:
            fontSizeChange = 0.6f;
            break;
        default:
            fontSizeChange = 1.0;
            break;
        }

        RvngPropertyList propList = new();
        if ((attributeBits & WPX_SUPERSCRIPT_BIT) != 0)
        {
            string sSuperScript = new string("super ");
            sSuperScript += Wpx.DoubleToString(WPX_DEFAULT_SUPER_SUB_SCRIPT);
            sSuperScript += "%";
            propList.Insert("style:text-position", sSuperScript);
        }
        else if ((attributeBits & WPX_SUBSCRIPT_BIT) != 0)
        {
            string sSubScript = new string("sub ");
            sSubScript += Wpx.DoubleToString(WPX_DEFAULT_SUPER_SUB_SCRIPT);
            sSubScript += "%";
            propList.Insert("style:text-position", sSubScript);
        }
        if ((attributeBits & WPX_ITALICS_BIT) != 0)
            propList.Insert("fo:font-style", "italic");
        if ((attributeBits & WPX_BOLD_BIT) != 0)
            propList.Insert("fo:font-weight", "bold");
        if ((attributeBits & WPX_STRIKEOUT_BIT) != 0)
        {
            propList.Insert("style:text-line-through-type", "single");
            propList.Insert("style:text-line-through-style", "solid");
        }
        if ((attributeBits & WPX_DOUBLE_UNDERLINE_BIT) != 0)
        {
            propList.Insert("style:text-underline-type", "double");
            propList.Insert("style:text-underline-style", "solid");
        }
        else if ((attributeBits & WPX_UNDERLINE_BIT) != 0)
        {
            propList.Insert("style:text-underline-type", "single");
            propList.Insert("style:text-underline-style", "solid");
        }
        if ((attributeBits & WPX_OUTLINE_BIT) != 0)
            propList.Insert("style:text-outline", "true");
        if ((attributeBits & WPX_SMALL_CAPS_BIT) != 0)
            propList.Insert("fo:font-variant", "small-caps");
        if ((attributeBits & WPX_BLINK_BIT) != 0)
            propList.Insert("style:text-blinking", "true");
        if ((attributeBits & WPX_SHADOW_BIT) != 0)
            propList.Insert("fo:text-shadow", "1pt 1pt");

        if (m_ps.m_fontName != null)
            propList.Insert("style:font-name", m_ps.m_fontName);

        propList.Insert("fo:font-size", fontSizeChange*m_ps.m_fontSize, RvngUnit.Point);




        if ((attributeBits & WPX_REDLINE_BIT) != 0)
            propList.Insert("fo:color", "#ff3333");
        else if (m_ps.m_fontColor != null)
            propList.Insert("fo:color", _colorToString(m_ps.m_fontColor));
        if (m_ps.m_highlightColor != null)
            propList.Insert("fo:background-color", _colorToString(m_ps.m_highlightColor));

        if (!m_ps.m_isSpanOpened)
            m_documentInterface.OpenSpan(propList);

        m_ps.m_isSpanOpened = true;
    }
    internal void _closeSpan()
    {
        if (m_ps.m_isSpanOpened)
        {
            _flushText();

            m_documentInterface.CloseSpan();
        }

        m_ps.m_isSpanOpened = false;
    }
    internal void _openTable()
    {
        _closeTable();

        RvngPropertyList propList = new();
        switch (m_ps.m_tableDefinition.m_positionBits)
        {
        case WPX_TABLE_POSITION_ALIGN_WITH_LEFT_MARGIN:
            propList.Insert("table:align", "left");
            propList.Insert("fo:margin-left", 0.0);
            break;
        case WPX_TABLE_POSITION_ALIGN_WITH_RIGHT_MARGIN:
            propList.Insert("table:align", "right");
            break;
        case WPX_TABLE_POSITION_CENTER_BETWEEN_MARGINS:
            propList.Insert("table:align", "center");
            break;
        case WPX_TABLE_POSITION_ABSOLUTE_FROM_LEFT_MARGIN:
            propList.Insert("table:align", "left");
            propList.Insert("fo:margin-left", _movePositionToFirstColumn(m_ps.m_tableDefinition.m_leftOffset) -
                            m_ps.m_pageMarginLeft - m_ps.m_sectionMarginLeft + m_ps.m_paragraphMarginLeft);
            break;
        case WPX_TABLE_POSITION_FULL:
            propList.Insert("table:align", "margins");
            propList.Insert("fo:margin-left", m_ps.m_paragraphMarginLeft);
            propList.Insert("fo:margin-right", m_ps.m_paragraphMarginRight);
            break;
        default:
            break;
        }


        _insertBreakIfNecessary(propList);
        m_ps.m_isParagraphColumnBreak = false;
        m_ps.m_isParagraphPageBreak = false;

        double tableWidth = 0.0;
        RvngPropertyListVector columns = new();
        foreach (var column in m_ps.m_tableDefinition.m_columns)
        {
            RvngPropertyList columnProps = new();

            columnProps.Insert("style:column-width", column.m_width);
            columns.Append(columnProps);

            tableWidth += column.m_width;
        }
        propList.Insert("style:width", tableWidth);
        propList.Insert("librevenge:table-columns", columns);

        m_documentInterface.OpenTable(propList);
        m_ps.m_isTableOpened = true;

        m_ps.m_currentTableRow = (-1);
        m_ps.m_currentTableCol = (-1);
        m_ps.m_currentTableCellNumberInRow = (-1);
    }
    internal void _closeTable()
    {
        if (m_ps.m_isTableOpened)
        {
            if (m_ps.m_isTableRowOpened)
                _closeTableRow();

            m_documentInterface.CloseTable();
        }

        m_ps.m_currentTableRow = (-1);
        m_ps.m_currentTableCol = (-1);
        m_ps.m_currentTableCellNumberInRow = (-1);
        m_ps.m_isTableOpened = false;
        m_ps.m_wasHeaderRow = false;

        _closeParagraph();
        _closeListElement();
        _changeList();


        if (m_ps.m_sectionAttributesChanged && !m_ps.m_inSubDocument)
            _closeSection();


        if (m_ps.m_isPageSpanBreakDeferred && !m_ps.m_inSubDocument)
            _closePageSpan();
    }
    internal void _openTableRow(double height, bool isMinimumHeight, bool isHeaderRow)
    {
        if (!m_ps.m_isTableOpened)
            throw new WpdParseException();

        if (m_ps.m_isTableRowOpened)
            _closeTableRow();

        m_ps.m_currentTableCol = 0;
        m_ps.m_currentTableCellNumberInRow = 0;


        RvngPropertyList propList = new();
        if (isMinimumHeight && height != 0.0)
            propList.Insert("style:min-row-height", height);
        else if (height != 0.0)
            propList.Insert("style:row-height", height);



        if (isHeaderRow & !m_ps.m_wasHeaderRow)
        {
            propList.Insert("librevenge:is-header-row", true);
            m_ps.m_wasHeaderRow = true;
        }
        else
            propList.Insert("librevenge:is-header-row", false);

        m_documentInterface.OpenTableRow(propList);

        m_ps.m_isTableRowOpened = true;
        m_ps.m_isRowWithoutCell = true;
        m_ps.m_currentTableRow++;
    }
    internal void _closeTableRow()
    {
        if (m_ps.m_isTableRowOpened)
        {
            if (m_ps.m_currentTableCol < 0)
                throw new WpdParseException();
            while ((ulong)m_ps.m_currentTableCol < (ulong)m_ps.m_numRowsToSkip.Count)
            {
                if (m_ps.m_numRowsToSkip[(size_t)(m_ps.m_currentTableCol)] == 0)
                {


                    RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
                    _openTableCell(1, 1, 0xFF, null, null, tmpCellBorderColor, WpxVerticalAlignment.Top);
                    _closeTableCell();
                }
                else
                    m_ps.m_numRowsToSkip[(size_t)(m_ps.m_currentTableCol++)]--;
            }

            if (m_ps.m_isTableCellOpened)
                _closeTableCell();

            if (m_ps.m_isRowWithoutCell)
            {
                m_ps.m_isRowWithoutCell = false;
                RvngPropertyList tmpBlankList = new();
                m_documentInterface.InsertCoveredTableCell(tmpBlankList);
            }
            m_documentInterface.CloseTableRow();
        }
        m_ps.m_isTableRowOpened = false;
    }
    internal void _openTableCell(byte colSpan, byte rowSpan, byte borderBits, RgbsColor cellFgColor, RgbsColor cellBgColor, RgbsColor cellBorderColor, WpxVerticalAlignment cellVerticalAlignment)
    {
        if (!m_ps.m_isTableOpened || !m_ps.m_isTableRowOpened)
            throw new WpdParseException();

        byte tmpColSpan = colSpan;
        if (m_ps.m_isTableCellOpened)
            _closeTableCell();

        if (m_ps.m_currentTableCol < 0)
            throw new WpdParseException();

        while ((ulong)m_ps.m_currentTableCol < (ulong)m_ps.m_numRowsToSkip.Count &&
                m_ps.m_numRowsToSkip[(size_t)(m_ps.m_currentTableCol)] != 0)
        {
            m_ps.m_numRowsToSkip[(size_t)(m_ps.m_currentTableCol)]--;
            m_ps.m_currentTableCol++;
        }

        RvngPropertyList propList = new();
        propList.Insert("librevenge:column", m_ps.m_currentTableCol);
        propList.Insert("librevenge:row", m_ps.m_currentTableRow);

        propList.Insert("table:number-columns-spanned", colSpan);
        propList.Insert("table:number-rows-spanned", rowSpan);

        string borderColor = _colorToString(cellBorderColor);
        addBorderProps("left", (borderBits & WPX_TABLE_CELL_LEFT_BORDER_OFF) == 0, borderColor, propList);
        addBorderProps("right", (borderBits & WPX_TABLE_CELL_RIGHT_BORDER_OFF) == 0, borderColor, propList);
        addBorderProps("top", (borderBits & WPX_TABLE_CELL_TOP_BORDER_OFF) == 0, borderColor, propList);
        addBorderProps("bottom", (borderBits & WPX_TABLE_CELL_BOTTOM_BORDER_OFF) == 0, borderColor, propList);

        switch (cellVerticalAlignment)
        {
        case WpxVerticalAlignment.Top:
            propList.Insert("style:vertical-align", "top");
            break;
        case WpxVerticalAlignment.Middle:
            propList.Insert("style:vertical-align", "middle");
            break;
        case WpxVerticalAlignment.Bottom:
            propList.Insert("style:vertical-align", "bottom");
            break;
        case WpxVerticalAlignment.Full:
        default:
            break;
        }
        propList.Insert("fo:background-color", _mergeColorsToString(cellFgColor, cellBgColor));
        m_documentInterface.OpenTableCell(propList);
        m_ps.m_currentTableCellNumberInRow++;
        m_ps.m_isTableCellOpened = true;
        m_ps.m_isCellWithoutParagraph = true;
        m_ps.m_isRowWithoutCell = false;

        if (m_ps.m_currentTableCol < 0)
            throw new WpdParseException();

        while ((ulong)m_ps.m_currentTableCol < (ulong)m_ps.m_numRowsToSkip.Count &&(tmpColSpan > 0))
        {
            if (m_ps.m_numRowsToSkip[(size_t)(m_ps.m_currentTableCol)] != 0)
            {
                m_ps.m_numRowsToSkip[(size_t)(m_ps.m_currentTableCol)]=0;
            }
            m_ps.m_numRowsToSkip[(size_t)(m_ps.m_currentTableCol)] += (uint)(rowSpan - 1);
            m_ps.m_currentTableCol++;
            tmpColSpan--;
        }
    }
    internal void _closeTableCell()
    {
        if (m_ps.m_isTableCellOpened)
        {
            if (m_ps.m_isCellWithoutParagraph)
                _openSpan();
            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();
            m_ps.m_currentListLevel = 0;
            _changeList();
            m_ps.m_cellAttributeBits = 0x00000000;

            m_documentInterface.CloseTableCell();
        }
        m_ps.m_isTableCellOpened = false;
    }
    internal void handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList tableList, uint nextTableIndice)
    {
        var oldPS = m_ps;
        m_ps = new WpxContentParsingState();

        m_ps.m_pageFormWidth = oldPS.m_pageFormWidth;
        m_ps.m_pageMarginLeft = oldPS.m_pageMarginLeft;
        m_ps.m_pageMarginRight = oldPS.m_pageMarginRight;
        m_ps.m_subDocuments = new(oldPS.m_subDocuments);
        m_ps.m_isNote = oldPS.m_isNote;
        m_ps.m_subDocumentType = subDocumentType;
        m_ps.m_isDocumentStarted = true;
        m_ps.m_isPageSpanOpened = true;
        if (m_ps.m_subDocumentType == WpxSubDocumentType.TextBox)
        {
            m_ps.m_pageMarginLeft = 0.0;
            m_ps.m_pageMarginRight = 0.0;
            m_ps.m_sectionAttributesChanged = true;
        }

        m_ps.m_inSubDocument = true;
        bool oldIsUndoOn = isUndoOn();
        setUndoOn(false);

        if ((subDocument != null) && (m_subDocumentParses < WPX_MAX_SUBDOCUMENT_PARSES)
                && (!m_ps.m_subDocuments.Contains(subDocument)))
        {
            ++m_subDocumentParses;
            m_ps.m_subDocuments.Add(subDocument);
            if (subDocumentType == WpxSubDocumentType.HeaderFooter)
                m_ps.m_isHeaderFooterWithoutParagraph = true;
            _handleSubDocument(subDocument, subDocumentType, tableList, nextTableIndice);
            if (m_ps.m_isHeaderFooterWithoutParagraph)
            {
                _openSpan();
                _closeParagraph();
            }
        }



        setUndoOn(oldIsUndoOn);
        if (m_ps.m_subDocumentType == WpxSubDocumentType.TextBox)
            _closeSection();
        m_ps = oldPS;
    }
    internal void insertBreak(byte breakType)
    {
        if (!isUndoOn())
        {
            switch (breakType)
            {
            case WPX_COLUMN_BREAK:
                if (!m_ps.m_isPageSpanOpened && !m_ps.m_inSubDocument)
                    _openSpan();
                if (m_ps.m_isParagraphOpened)
                    _closeParagraph();
                if (m_ps.m_isListElementOpened)
                    _closeListElement();
                m_ps.m_isParagraphColumnBreak = true;
                m_ps.m_isTextColumnWithoutParagraph = true;
                break;
            case WPX_PAGE_BREAK:
                if (!m_ps.m_isPageSpanOpened && !m_ps.m_inSubDocument)
                    _openSpan();
                if (m_ps.m_isParagraphOpened)
                    _closeParagraph();
                if (m_ps.m_isListElementOpened)
                    _closeListElement();
                m_ps.m_isParagraphPageBreak = true;
                break;

            default:
                break;
            }

            if (m_ps.m_inSubDocument)
                return;

            switch (breakType)
            {
            case WPX_PAGE_BREAK:
            case WPX_SOFT_PAGE_BREAK:
                if (m_ps.m_numPagesRemainingInSpan > 0)
                    m_ps.m_numPagesRemainingInSpan--;
                else
                {
                    if (!m_ps.m_isTableOpened && !m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
                        _closePageSpan();
                    else
                        m_ps.m_isPageSpanBreakDeferred = true;
                }
                m_ps.m_currentPageNumber++;
                break;
            default:
                break;
            }
        }
    }
    internal void lineSpacingChange(double lineSpacing)
    {
        if (!isUndoOn())
        {
            m_ps.m_paragraphLineSpacing = lineSpacing;
        }
    }
    internal void justificationChange(byte justification)
    {
        if (!isUndoOn())
        {



            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();

            m_ps.m_currentListLevel = 0;

            switch (justification)
            {
            case 0x00:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_LEFT;
                break;
            case 0x01:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_FULL;
                break;
            case 0x02:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_CENTER;
                break;
            case 0x03:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_RIGHT;
                break;
            case 0x04:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_FULL_ALL_LINES;
                break;
            case 0x05:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_DECIMAL_ALIGNED;
                break;
            default:
                break;
            }
        }
    }
    internal double _getNextTabStop()
    {
        for (var iter = 0; iter != m_ps.m_tabStops.Count - 1; ++iter)
        {
            if (m_ps.m_tabStops[iter].m_position
                    - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange))
                    == (m_ps.m_leftMarginByTabs + m_ps.m_textIndentByTabs + m_ps.m_textIndentByParagraphIndentChange))
                return m_ps.m_tabStops[iter+1].m_position
                       - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange));
            if (m_ps.m_tabStops[iter].m_position
                    - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange))
                    > (m_ps.m_leftMarginByTabs + m_ps.m_textIndentByTabs + m_ps.m_textIndentByParagraphIndentChange))
                return m_ps.m_tabStops[iter].m_position
                       - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange));
        }
        return 2.2250738585072014E-308;   // C++ numeric_limits<double>::min(): the smallest positive normal, not the most negative
    }
    internal double _getPreviousTabStop()
    {
        for (var riter = m_ps.m_tabStops.Count - 1; riter > 0; --riter)
        {
            if (m_ps.m_tabStops[riter].m_position
                    - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange))
                    == (m_ps.m_leftMarginByTabs + m_ps.m_textIndentByTabs + m_ps.m_textIndentByParagraphIndentChange))
                return m_ps.m_tabStops[riter - 1].m_position
                       - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange));
            if (m_ps.m_tabStops[riter].m_position
                    - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange))
                    < (m_ps.m_leftMarginByTabs + m_ps.m_textIndentByTabs + m_ps.m_textIndentByParagraphIndentChange))
                return m_ps.m_tabStops[riter].m_position
                       - (m_ps.m_isTabPositionRelative ? 0.0 : (m_ps.m_pageMarginLeft + m_ps.m_sectionMarginLeft + m_ps.m_leftMarginByParagraphMarginChange));
        }
        return double.MaxValue;
    }
    internal static string _colorToString(RgbsColor color)
    {
        string tmpString;

        if (color != null)
        {
            var fontShading = (double)((double)color.m_s/100.0);

            int fontRed = (int)0xFF + (int)((double)color.m_r*fontShading) - (int)((double)0xFF*fontShading);
            int fontGreen = (int)0xFF + (int)((double)color.m_g*fontShading) - (int)((double)0xFF*fontShading);
            int fontBlue = (int)0xFF + (int)((double)color.m_b*fontShading) - (int)((double)0xFF*fontShading);
            tmpString = $"#{fontRed:x2}{fontGreen:x2}{fontBlue:x2}";
        }
        else
            tmpString = $"#{0xFF:x2}{0xFF:x2}{0xFF:x2}";

        return tmpString;
    }
    internal static string _mergeColorsToString(RgbsColor fgColor, RgbsColor _unnamed1)
    {
        string tmpColor;
        RgbsColor tmpFgColor = new(), tmpBgColor = new();

        if (fgColor != null)
        {
            tmpFgColor.m_r = fgColor.m_r;
            tmpFgColor.m_g = fgColor.m_g;
            tmpFgColor.m_b = fgColor.m_b;
            tmpFgColor.m_s = fgColor.m_s;
        }
        else
        {
            tmpFgColor.m_r = tmpFgColor.m_g = tmpFgColor.m_b = 0xFF;
            tmpFgColor.m_s = 0x64;
        }

        double fgAmount = (double)tmpFgColor.m_s/100.0;
        double wtAmount = 255.0*(1.0-fgAmount);

        var bgRed   = (int)(((double)tmpFgColor.m_r*fgAmount)+wtAmount);
        var bgGreen = (int)(((double)tmpFgColor.m_g*fgAmount)+wtAmount);
        var bgBlue  = (int)(((double)tmpFgColor.m_b*fgAmount)+wtAmount);

        tmpColor = $"#{bgRed:x2}{bgGreen:x2}{bgBlue:x2}";

        return tmpColor;
    }
    internal double _movePositionToFirstColumn(double position)
    {
        if (m_ps.m_numColumns <= 1)
            return position;
        double tempSpaceRemaining = position - m_ps.m_pageMarginLeft - m_ps.m_sectionMarginLeft;
        position -= m_ps.m_textColumns[0].m_leftGutter;
        for (int i = 0; i < m_ps.m_textColumns.Count - 1; i++)
        {
            if ((tempSpaceRemaining -= m_ps.m_textColumns[i].m_width - m_ps.m_textColumns[i].m_rightGutter) > 0)
            {
                position -= m_ps.m_textColumns[i].m_width - m_ps.m_textColumns[i].m_leftGutter
                            + m_ps.m_textColumns[i+1].m_leftGutter;
                tempSpaceRemaining -= m_ps.m_textColumns[i].m_rightGutter;
            }
            else
                return position;
        }
        return position;
    }
    internal uint _mapNonUnicodeCharacter(uint character)
    {
        if (m_ps.m_fontName == "Symbol")
            return _mapSymbolFontCharacter(character);

        if (m_ps.m_fontName == "Dingbats")
            return _mapDingbatsFontCharacter(character);

        return character;
    }
    internal static uint _mapSymbolFontCharacter(uint character)
    {
        if (character >= 0x0020 && character <= 0x7E)
        {
            uint[] _symbolFontMap1 =
            {
                0x0020, 0x0021, 0x2200, 0x0023, 0x2203, 0x0025, 0x0026, 0x220D,
                0x0028, 0x0029, 0x2217, 0x002B, 0x002C, 0x2212, 0x002E, 0x002F,
                0x0030, 0x0031, 0x0032, 0x0033, 0x0034, 0x0035, 0x0036, 0x0037,
                0x0038, 0x0039, 0x003A, 0x003B, 0x003C, 0x003D, 0x003E, 0x003F,
                0x2245, 0x0391, 0x0392, 0x03A7, 0x0394, 0x0395, 0x03A6, 0x0393,
                0x0397, 0x0399, 0x03D1, 0x039A, 0x039B, 0x039C, 0x039D, 0x039F,
                0x03A0, 0x0398, 0x03A1, 0x03A3, 0x03A4, 0x03A5, 0x03C2, 0x03A9,
                0x039E, 0x03A8, 0x0396, 0x005B, 0x2234, 0x005D, 0x22A5, 0x005F,
                0xF8E5, 0x03B1, 0x03B2, 0x03C7, 0x03B4, 0x03B5, 0x03C6, 0x03B3,
                0x03B7, 0x03B9, 0x03D5, 0x03BA, 0x03BB, 0x03BC, 0x03BD, 0x03BF,
                0x03C0, 0x03B8, 0x03C1, 0x03C3, 0x03C4, 0x03C5, 0x03D6, 0x03C9,
                0x03BE, 0x03C8, 0x03B6, 0x007B, 0x007C, 0x007D, 0x223C
            };

            return _symbolFontMap1[character - 0x20];
        }
        if (character >= 0x00A0 && character <= 0xFE)
        {
            uint[] _symbolFontMap2 =
            {
                0x20AC, 0x03D2, 0x2032, 0x2264, 0x2044, 0x221E, 0x0192, 0x2663,
                0x2666, 0x2665, 0x2660, 0x2194, 0x2190, 0x2191, 0x2192, 0x2193,
                0x00B0, 0x00B1, 0x2033, 0x2265, 0x00D7, 0x221D, 0x2202, 0x2022,
                0x00F7, 0x2260, 0x2261, 0x2248, 0x2026, 0x23D0, 0x23AF, 0x21B5,
                0x2135, 0x2111, 0x211C, 0x2118, 0x2297, 0x2295, 0x2205, 0x2229,
                0x222A, 0x2283, 0x2287, 0x2284, 0x2282, 0x2286, 0x2208, 0x2209,
                0x2220, 0x2207, 0x00AE, 0x00A9, 0x2122, 0x220F, 0x221A, 0x22C5,
                0x00AC, 0x2227, 0x2228, 0x21D4, 0x21D0, 0x21D1, 0x21D2, 0x21D3,
                0x25CA, 0x3008, 0x00AE, 0x00A9, 0x2122, 0x2211, 0x239B, 0x239C,
                0x239D, 0x23A1, 0x23A2, 0x23A3, 0x23A7, 0x23A8, 0x23A9, 0x23AA,
                0xF8FF, 0x3009, 0x222B, 0x2320, 0x23AE, 0x2321, 0x239E, 0x239F,
                0x23A0, 0x23A4, 0x23A5, 0x23A6, 0x23AB, 0x23AC, 0x23AD
            };

            return _symbolFontMap2[character - 0xA0];
        }
        return character;
    }
    internal static uint _mapDingbatsFontCharacter(uint character)
    {
        if (character >= 0x20 && character <= 0x7E)
        {
            uint[] _dingbatsFontMap1 =
            {
                0x0020, 0x2701, 0x2702, 0x2703, 0x2704, 0x260E, 0x2706, 0x2707,
                0x2708, 0x2709, 0x261B, 0x261E, 0x270C, 0x270D, 0x270E, 0x270F,
                0x2710, 0x2711, 0x2712, 0x2713, 0x2714, 0x2715, 0x2716, 0x2717,
                0x2718, 0x2719, 0x271A, 0x271B, 0x271C, 0x271D, 0x271E, 0x271F,
                0x2720, 0x2721, 0x2722, 0x2723, 0x2724, 0x2725, 0x2726, 0x2727,
                0x2605, 0x2729, 0x272A, 0x272B, 0x272C, 0x272D, 0x272E, 0x272F,
                0x2730, 0x2731, 0x2732, 0x2733, 0x2734, 0x2735, 0x2736, 0x2737,
                0x2738, 0x2739, 0x273A, 0x273B, 0x273C, 0x273D, 0x273E, 0x273F,
                0x2740,	0x2741, 0x2742, 0x2743, 0x2744, 0x2745, 0x2746, 0x2747,
                0x2748, 0x2749, 0x274A, 0x274B, 0x25CF, 0x274D, 0x25A0, 0x274F,
                0x2750, 0x2751, 0x2752, 0x25B2, 0x25BC, 0x25C6, 0x2756, 0x25D7,
                0x2758, 0x2759, 0x275A, 0x275B, 0x275C, 0x275D, 0x275E
            };

            return _dingbatsFontMap1[character - 0x20];
        }
        if (character >= 0x80 && character <= 0x8D)
        {
            uint[] _dingbatsFontMap2 =
            {
                0x2768, 0x2769, 0x276A, 0x276B, 0x276C, 0x276D, 0x276E, 0x276F,
                0x2770, 0x2771, 0x2772, 0x2773, 0x2774, 0x2775
            };

            return _dingbatsFontMap2[character - 0x80];
        }
        if (character >= 0xA1 && character <= 0xEF)
        {
            uint[] _dingbatsFontMap3 =
            {
                0x2761, 0x2762, 0x2763, 0x2764, 0x2765, 0x2766, 0x2767, 0x2663,
                0x2666, 0x2665, 0x2660, 0x2460, 0x2461, 0x2462, 0x2463, 0x2464,
                0x2465, 0x2466, 0x2467, 0x2468, 0x2469, 0x2776, 0x2777, 0x2778,
                0x2779, 0x277A, 0x277B, 0x277C, 0x277D, 0x277E, 0x277F, 0x2780,
                0x2781, 0x2782, 0x2783, 0x2784, 0x2785, 0x2786, 0x2787, 0x2788,
                0x2789, 0x278A, 0x278B, 0x278C, 0x278D, 0x278E, 0x278F, 0x2790,
                0x2791, 0x2792, 0x2793, 0x2794, 0x2192, 0x2194, 0x2195, 0x2798,
                0x2799, 0x279A, 0x279B, 0x279C, 0x279D, 0x279E, 0x279F, 0x27A0,
                0x27A1, 0x27A2, 0x27A3, 0x27A4, 0x27A5, 0x27A6, 0x27A7, 0x27A8,
                0x27A9, 0x27AA, 0x27AB, 0x27AC, 0x27AD, 0x27AE, 0x27AF
            };

            return _dingbatsFontMap3[character - 0xA1];
        }
        if (character >= 0xF1 && character <=0xFE)
        {
            uint[] _dingbatsFontMap4 =
            {
                0x27B1, 0x27B2, 0x27B3, 0x27B4, 0x27B5, 0x27B6, 0x27B7, 0x27B8,
                0x27B9, 0x27BA, 0x27BB, 0x27BC, 0x27BD, 0x27BE
            };

            return _dingbatsFontMap4[character - 0xF1];
        }
        return character;
    }
    internal abstract void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList tableList, uint nextTableIndice);
    internal abstract void _flushText();
    internal abstract void _changeList();

    internal static void addBorderProps(string border, bool borderOn, string borderColor, RvngPropertyList propList)
    {
        string borderStyle;
        borderStyle = "fo:border-" + border;
        string props = "";
        if (borderOn)
        {
            props += Wpx.DoubleToString(WPX_DEFAULT_TABLE_BORDER_WIDTH);
            props += "in solid ";
            props += borderColor;
        }
        else
            props = "0.0in";
        propList.Insert(borderStyle, props);
    }
}
