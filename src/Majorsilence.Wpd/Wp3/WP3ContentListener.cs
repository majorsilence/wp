// Ported from libwpd (src/lib/WP3ContentListener.h, WP3ContentListener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004-2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP3ContentParsingState
{
    internal ushort m_colSpan;
    internal ushort m_rowSpan;
    internal string m_textBuffer = "";
    internal RgbsColor m_cellFillColor;
    internal string m_noteReference = "";
    internal WpxTableList m_tableList = new();
    internal WP3ContentParsingState()
    {
        m_colSpan = 1;
        m_rowSpan = 1;

    }
}

internal class WP3ContentListener : WpxContentListener, WP3Listener
{
    internal WP3ResourceFork m_resourceFork;

    public void setResourceFork(WP3ResourceFork resourceFork) => m_resourceFork = resourceFork;

    public WP3ResourceFork getResourceFork() => m_resourceFork;

    internal WP3ContentParsingState m_parseState;
    public void startDocument()
    {
        base.startDocument();
    }
    public void startSubDocument()
    {
        base.startSubDocument();
    }
    public void insertBreak(byte breakType)
    {
        base.insertBreak(breakType);
    }
    public void lineSpacingChange(double lineSpacing)
    {
        base.lineSpacingChange(lineSpacing);
    }
    public void pageMarginChange(byte _unnamed0, ushort _unnamed1)
    {

    }
    public void pageFormChange(ushort _unnamed0, ushort _unnamed1, WpxFormOrientation _unnamed2)
    {

    }
    public void endDocument()
    {
        base.endDocument();
    }
    public void endSubDocument()
    {
        base.endSubDocument();
    }
    public void suppressPage(ushort _unnamed0)
    {

    }
    internal override void _changeList()
    {

    }
    internal WP3ContentListener(List<WpxPageSpan> pageList, IRvngTextInterface documentInterface) : base(pageList, documentInterface)
    {
        m_parseState = new WP3ContentParsingState();

    }
    public void insertCharacter(uint character)
    {
        if (!isUndoOn())
        {
            uint tmpCharacter = _mapNonUnicodeCharacter(character);
            if (!m_ps.m_isSpanOpened)
                _openSpan();
            Wpx.AppendUcs4(ref m_parseState.m_textBuffer, tmpCharacter);
        }
    }
    public void insertTab()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                if (m_ps.m_tabStops.Count == 0)
                    m_ps.m_textIndentByTabs += 0.5;
                else
                    m_ps.m_textIndentByTabs = _getNextTabStop() - (m_ps.m_leftMarginByTabs  + m_ps.m_textIndentByParagraphIndentChange);
                m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                              + m_ps.m_textIndentByTabs;
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange + m_ps.m_leftMarginByTabs;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange + m_ps.m_rightMarginByTabs;

                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
            }
            else
            {
                if (!m_ps.m_isSpanOpened)
                    _openSpan();
                else
                    _flushText();
                m_documentInterface.InsertTab();
            }
        }
    }
    public void insertTab(byte tabType, double _unnamed1)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                switch (tabType)
                {
                case WP3_TAB_GROUP_CENTER:
                    m_ps.m_tempParagraphJustification = WPX_PARAGRAPH_JUSTIFICATION_CENTER;
                    return;
                case WP3_TAB_GROUP_FLUSH_RIGHT:
                    m_ps.m_tempParagraphJustification = WPX_PARAGRAPH_JUSTIFICATION_RIGHT;
                    return;
                default:
                    insertTab();
                    return;
                }
            }
            else
                insertTab();
        }
    }
    public void insertEOL()
    {
        if (!isUndoOn())
        {
            if (m_ps.m_isTableOpened)
            {
                if (!m_ps.m_isTableRowOpened)
                    insertRow();

                if (!m_ps.m_isTableCellOpened)
                {
                    insertCell();
                }
            }

            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
                _openSpan();
            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();
        }
    }
    public void defineTable(byte position, ushort leftOffset)
    {
        if (!isUndoOn())
        {
            switch (position & 0x07)
            {
            case 0:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_ALIGN_WITH_LEFT_MARGIN;
                break;
            case 1:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_CENTER_BETWEEN_MARGINS;
                break;
            case 2:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_ALIGN_WITH_RIGHT_MARGIN;
                break;
            case 3:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_FULL;
                break;
            case 4:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_ABSOLUTE_FROM_LEFT_MARGIN;
                break;
            default:

                break;
            }

            m_ps.m_tableDefinition.m_leftOffset = _movePositionToFirstColumn((double)((double)leftOffset / (double)WPX_NUM_WPUS_PER_INCH)) - m_ps.m_paragraphMarginLeft;


            m_ps.m_tableDefinition.m_columns.Clear();
            m_ps.m_tableDefinition.m_columnsProperties.Clear();
            m_ps.m_numRowsToSkip.Clear();
        }
    }
    public void addTableColumnDefinition(uint width, uint _unnamed1, uint _unnamed2, uint attributes, byte alignment)
    {
        if (!isUndoOn())
        {

            WpxColumnDefinition colDef = new();
            colDef.m_width = (double)((double)width / (double)WPX_NUM_WPUS_PER_INCH);
            colDef.m_leftGutter = (double)((double)width / (double)WPX_NUM_WPUS_PER_INCH);
            colDef.m_rightGutter = (double)((double)width / (double)WPX_NUM_WPUS_PER_INCH);


            m_ps.m_tableDefinition.m_columns.Add(colDef);

            WpxColumnProperties colProp = new();
            colProp.m_attributes = attributes;
            colProp.m_alignment = alignment;

            m_ps.m_tableDefinition.m_columnsProperties.Add(colProp);


            m_ps.m_numRowsToSkip.Add(0);
        }
    }
    public void startTable()
    {
        if (!isUndoOn())
        {

            m_ps.m_paragraphJustificationBeforeTable = m_ps.m_paragraphJustification;
            if (m_ps.m_sectionAttributesChanged && !m_ps.m_isTableOpened && !m_ps.m_inSubDocument)
            {
                _closeSection();
                _openSection();
                m_ps.m_sectionAttributesChanged = false;
            }
            if (!m_ps.m_isPageSpanOpened && !m_ps.m_inSubDocument)
            {
                _openPageSpan();
                _openSection();
            }
            _openTable();
        }
    }
    public void insertRow()
    {
        if (!isUndoOn())
            _openTableRow(0, true, false);
    }
    public void insertCell()
    {
        if (!isUndoOn())
        {
            if (m_ps.m_currentTableRow < 0)
                throw new WpdParseException();

            RgbsColor tmpCellBorderColor = new RgbsColor(0x00, 0x00, 0x00, 0x64);
            _openTableCell((byte)m_parseState.m_colSpan, (byte)m_parseState.m_rowSpan, 0x00000000,
                           m_parseState.m_cellFillColor, null, tmpCellBorderColor, WpxVerticalAlignment.Top);
            m_parseState.m_cellFillColor = null;

            m_ps.m_isCellWithoutParagraph = true;
            m_ps.m_cellAttributeBits = 0x00000000;
        }
    }
    public void closeCell()
    {
        if (!isUndoOn())
        {
            insertEOL();
            _closeTableCell();
            m_parseState.m_rowSpan = 1;
            m_parseState.m_colSpan = 1;
        }
    }
    public void closeRow()
    {
        if (!isUndoOn())
        {
            closeCell();

            _closeTableRow();
        }
    }
    public void setTableCellSpan(ushort colSpan, ushort rowSpan)
    {
        if (!isUndoOn())
        {
            m_parseState.m_colSpan=colSpan;
            m_parseState.m_rowSpan=rowSpan;
        }
    }
    public void setTableCellFillColor(RgbsColor cellFillColor)
    {
        if (!isUndoOn())
            m_parseState.m_cellFillColor = new RgbsColor(cellFillColor);
    }
    public void endTable()
    {
        if (!isUndoOn())
        {
            _flushText();
            _closeTable();

            m_ps.m_paragraphJustification = m_ps.m_paragraphJustificationBeforeTable;
        }
    }
    public void attributeChange(bool isOn, byte attribute)
    {
        if (!isUndoOn())
        {
            _closeSpan();

            uint textAttributeBit = 0;


            switch (attribute)
            {
            case WP3_ATTRIBUTE_BOLD:
                textAttributeBit = WPX_BOLD_BIT;
                break;
            case WP3_ATTRIBUTE_ITALICS:
                textAttributeBit = WPX_ITALICS_BIT;
                break;
            case WP3_ATTRIBUTE_UNDERLINE:
                textAttributeBit = WPX_UNDERLINE_BIT;
                break;
            case WP3_ATTRIBUTE_OUTLINE:
                textAttributeBit = WPX_OUTLINE_BIT;
                break;
            case WP3_ATTRIBUTE_SHADOW:
                textAttributeBit = WPX_SHADOW_BIT;
                break;
            case WP3_ATTRIBUTE_REDLINE:
                textAttributeBit = WPX_REDLINE_BIT;
                break;
            case WP3_ATTRIBUTE_STRIKE_OUT:
                textAttributeBit = WPX_STRIKEOUT_BIT;
                break;
            case WP3_ATTRIBUTE_SUBSCRIPT:
                textAttributeBit = WPX_SUBSCRIPT_BIT;
                break;
            case WP3_ATTRIBUTE_SUPERSCRIPT:
                textAttributeBit = WPX_SUPERSCRIPT_BIT;
                break;
            case WP3_ATTRIBUTE_DOUBLE_UNDERLINE:
                textAttributeBit = WPX_DOUBLE_UNDERLINE_BIT;
                break;
            case WP3_ATTRIBUTE_EXTRA_LARGE:
                textAttributeBit = WPX_EXTRA_LARGE_BIT;
                break;
            case WP3_ATTRIBUTE_VERY_LARGE:
                textAttributeBit = WPX_VERY_LARGE_BIT;
                break;
            case WP3_ATTRIBUTE_LARGE:
                textAttributeBit = WPX_LARGE_BIT;
                break;
            case WP3_ATTRIBUTE_SMALL_PRINT:
                textAttributeBit = WPX_SMALL_PRINT_BIT;
                break;
            case WP3_ATTRIBUTE_FINE_PRINT:
                textAttributeBit = WPX_FINE_PRINT_BIT;
                break;
            case WP3_ATTRIBUTE_SMALL_CAPS:
                textAttributeBit = WPX_SMALL_CAPS_BIT;
                break;
            default:
                break;
            }

            if (isOn)
                m_ps.m_textAttributeBits |= textAttributeBit;
            else

                m_ps.m_textAttributeBits &= ~textAttributeBit;
        }
    }
    public void undoChange(byte undoType, ushort _unnamed1)
    {
        if (undoType == 0x00)
            setUndoOn(true);
        else if (undoType == 0x01)
            setUndoOn(false);
    }
    public void marginChange(byte side, ushort margin)
    {
        if (!isUndoOn())
        {
            var marginInch = (double)((double)margin/ (double)WPX_NUM_WPUS_PER_INCH);

            switch (side)
            {
            case WPX_LEFT:
                if (m_ps.m_numColumns > 1)
                {
                    m_ps.m_leftMarginByPageMarginChange = 0.0;
                    m_ps.m_sectionMarginLeft = marginInch - m_ps.m_pageMarginLeft;
                }
                else
                {
                    m_ps.m_leftMarginByPageMarginChange = marginInch - m_ps.m_pageMarginLeft;
                    m_ps.m_sectionMarginLeft = 0.0;
                }
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange
                                              + m_ps.m_leftMarginByTabs;
                break;
            case WPX_RIGHT:
                if (m_ps.m_numColumns > 1)
                {
                    m_ps.m_rightMarginByPageMarginChange = 0.0;
                    m_ps.m_sectionMarginRight = marginInch - m_ps.m_pageMarginRight;
                }
                else
                {
                    m_ps.m_rightMarginByPageMarginChange = marginInch - m_ps.m_pageMarginRight;
                    m_ps.m_sectionMarginRight = 0.0;
                }
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange
                                               + m_ps.m_rightMarginByTabs;
                break;
            default:
                break;
            }
            m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void justificationChange(byte justification)
    {
        if (!isUndoOn())
        {


            switch (justification)
            {
            case 0x01:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_CENTER;
                break;
            case 0x02:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_RIGHT;
                break;
            case 0x03:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_FULL;
                break;
            case 0x04:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_FULL_ALL_LINES;
                break;
            case 0x05:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_DECIMAL_ALIGNED;
                break;
            default:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_LEFT;
                break;
            }
        }
    }
    public void indentFirstLineChange(double offset)
    {
        if (!isUndoOn())
        {
            m_ps.m_textIndentByParagraphIndentChange = offset;



            m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                          + m_ps.m_textIndentByTabs;
            m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void setTabs(bool isRelative, List<WpxTabStop> tabStops)
    {
        if (!isUndoOn())
        {
            m_ps.m_isTabPositionRelative = isRelative;
            m_ps.m_tabStops = new(tabStops);   // a copy, as the C++ vector assignment makes
        }
    }
    public void columnChange(WpxTextColumnType _unnamed0, byte numColumns, List<double> columnWidth, List<bool> isFixedWidth)
    {
        if (!isUndoOn())
        {
            _openPageSpan();

            uint oldColumnNum = m_ps.m_numColumns;



            m_ps.m_isParagraphColumnBreak = false;
            m_ps.m_isTextColumnWithoutParagraph = false;

            double remainingSpace = m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_sectionMarginLeft
                                    - m_ps.m_pageMarginRight - m_ps.m_sectionMarginRight
                                    - m_ps.m_leftMarginByPageMarginChange - m_ps.m_rightMarginByPageMarginChange;

            List<WpxColumnDefinition> tmpColumnDefinition = new();
            tmpColumnDefinition.Clear();
            if (numColumns > 1)
            {
                size_t i;
                for (i=0; i<columnWidth.Count; i++)
                {
                    if (isFixedWidth[i])
                        remainingSpace -= columnWidth[i];
                }
                WpxColumnDefinition tmpColumn = new();
                for (i=0; i<numColumns; i++)
                {
                    if (i == 0)
                        tmpColumn.m_leftGutter = 0.0;
                    else if (isFixedWidth[2*i-1])
                        tmpColumn.m_leftGutter = 0.5f * columnWidth[2*i-1];
                    else
                        tmpColumn.m_leftGutter = 0.5f * remainingSpace * columnWidth[2*i-1];

                    if (i >= (uint)(numColumns - 1))
                        tmpColumn.m_rightGutter = 0.0;
                    else if (isFixedWidth[2*i+1])
                        tmpColumn.m_rightGutter = 0.5f * columnWidth[2*i+1];
                    else
                        tmpColumn.m_rightGutter = 0.5f * remainingSpace * columnWidth[2*i+1];

                    if (isFixedWidth[2*i])
                        tmpColumn.m_width = columnWidth[2*i];
                    else
                        tmpColumn.m_width = remainingSpace * columnWidth[2*i];

                    tmpColumn.m_width += tmpColumn.m_leftGutter + tmpColumn.m_rightGutter;

                    tmpColumnDefinition.Add(tmpColumn);
                }
            }

            if (!m_ps.m_inSubDocument && !m_ps.m_isTableOpened)
                _closeSection();
            else
                m_ps.m_sectionAttributesChanged = true;
            m_ps.m_numColumns = numColumns;
            m_ps.m_textColumns = new(tmpColumnDefinition);
            m_ps.m_isTextColumnWithoutParagraph = true;
            if ((m_ps.m_numColumns > 1 && oldColumnNum <= 1) || (m_ps.m_numColumns <= 1 && oldColumnNum > 1))
            {
                m_ps.m_paragraphMarginLeft -= m_ps.m_leftMarginByPageMarginChange;
                m_ps.m_listReferencePosition -= m_ps.m_leftMarginByPageMarginChange;
                m_ps.m_paragraphMarginRight -= m_ps.m_rightMarginByPageMarginChange;
                (m_ps.m_leftMarginByPageMarginChange, m_ps.m_sectionMarginLeft) = (m_ps.m_sectionMarginLeft, m_ps.m_leftMarginByPageMarginChange);
                (m_ps.m_rightMarginByPageMarginChange, m_ps.m_sectionMarginRight) = (m_ps.m_sectionMarginRight, m_ps.m_rightMarginByPageMarginChange);
                m_ps.m_paragraphMarginLeft += m_ps.m_leftMarginByPageMarginChange;
                m_ps.m_listReferencePosition += m_ps.m_leftMarginByPageMarginChange;
                m_ps.m_paragraphMarginRight += m_ps.m_rightMarginByPageMarginChange;
            }
        }
    }
    public void setTextColor(RgbsColor fontColor)
    {
        if (!isUndoOn())
        {
            _closeSpan();

            m_ps.m_fontColor = new RgbsColor(fontColor);
        }
    }
    public void setTextFont(string fontName)
    {
        if (!isUndoOn())
        {
            _closeSpan();

            m_ps.m_fontName = fontName;
        }
    }
    public void setFontSize(ushort fontSize)
    {
        if (!isUndoOn())
        {
            _closeSpan();

            m_ps.m_fontSize=(double)(fontSize);
        }
    }
    public void insertPageNumber(string pageNumber)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isSpanOpened)
                _openSpan();
            m_parseState.m_textBuffer += pageNumber;
        }
    }
    public void insertNoteReference(string noteReference)
    {
        if (!isUndoOn())
        {
            m_parseState.m_noteReference = noteReference;
        }
    }
    public void insertNote(WpxNoteType noteType, WP3SubDocument subDocument)
    {
        if (!isUndoOn() && !m_ps.m_isNote)
        {
            if (!m_ps.m_isParagraphOpened)
                _openParagraph();
            else
            {
                _flushText();
                _closeSpan();
            }
            m_ps.m_isNote = true;
            WpxNumberingType numberingType = Wpx.ExtractNumberingTypeFromBuf(m_parseState.m_noteReference, WpxNumberingType.Arabic);
            int number = Wpx.ExtractDisplayReferenceNumberFromBuf(m_parseState.m_noteReference, numberingType);
            m_parseState.m_noteReference = "";

            RvngPropertyList propList = new();
            propList.Insert("librevenge:number", number);

            if (noteType == WpxNoteType.Footnote)
                m_documentInterface.OpenFootnote(propList);
            else
                m_documentInterface.OpenEndnote(propList);

            handleSubDocument(subDocument, WpxSubDocumentType.Note, m_parseState.m_tableList, 0);

            if (noteType == WpxNoteType.Footnote)
                m_documentInterface.CloseFootnote();
            else
                m_documentInterface.CloseEndnote();
            m_ps.m_isNote = false;
        }
    }
    public void backTab()
    {
        if (!isUndoOn() && !m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
        {
            if (m_ps.m_tabStops.Count == 0)
                m_ps.m_textIndentByTabs -= 0.5f;
            else
                m_ps.m_textIndentByTabs = _getPreviousTabStop() - (m_ps.m_leftMarginByTabs  + m_ps.m_textIndentByParagraphIndentChange);

            m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                          + m_ps.m_textIndentByTabs;
            m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                          + m_ps.m_leftMarginByParagraphMarginChange + m_ps.m_leftMarginByTabs;
            m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                           + m_ps.m_rightMarginByParagraphMarginChange + m_ps.m_rightMarginByTabs;

            m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void leftIndent()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                if (m_ps.m_tabStops.Count == 0)
                    m_ps.m_leftMarginByTabs += 0.5f;
                else
                    m_ps.m_leftMarginByTabs = _getNextTabStop() - (m_ps.m_textIndentByTabs + m_ps.m_textIndentByParagraphIndentChange);

                if (m_ps.m_paragraphTextIndent != 0.0)
                    m_ps.m_textIndentByTabs -= m_ps.m_paragraphTextIndent;

                m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                              + m_ps.m_textIndentByTabs;
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange + m_ps.m_leftMarginByTabs;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange + m_ps.m_rightMarginByTabs;

                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
            }
            else
                insertTab();
        }
    }
    public void leftIndent(double offset)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                if (offset == 0.0)
                    m_ps.m_leftMarginByTabs += 0.5f;
                else
                    m_ps.m_leftMarginByTabs += (offset / 72.0);

                if (m_ps.m_paragraphTextIndent != 0.0)
                    m_ps.m_textIndentByTabs -= m_ps.m_paragraphTextIndent;

                m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                              + m_ps.m_textIndentByTabs;
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange + m_ps.m_leftMarginByTabs;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange + m_ps.m_rightMarginByTabs;

                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
            }
            else
                insertTab();
        }
    }
    public void leftRightIndent()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                if (m_ps.m_tabStops.Count == 0)
                    m_ps.m_leftMarginByTabs += 0.5f;
                else
                    m_ps.m_leftMarginByTabs = _getNextTabStop() - (m_ps.m_textIndentByTabs + m_ps.m_textIndentByParagraphIndentChange);

                if (m_ps.m_paragraphTextIndent != 0.0)
                    m_ps.m_textIndentByTabs -= m_ps.m_paragraphTextIndent;

                m_ps.m_rightMarginByTabs = m_ps.m_leftMarginByTabs;

                m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                              + m_ps.m_textIndentByTabs;
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange + m_ps.m_leftMarginByTabs;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange + m_ps.m_rightMarginByTabs;

                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
            }
            else
                insertTab();
        }
    }
    public void leftRightIndent(double offset)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                if (offset == 0.0)
                    m_ps.m_leftMarginByTabs += 0.5f;
                else
                    m_ps.m_leftMarginByTabs += (offset / 72.0);

                if (m_ps.m_paragraphTextIndent != 0.0)
                    m_ps.m_textIndentByTabs -= m_ps.m_paragraphTextIndent;

                m_ps.m_rightMarginByTabs = m_ps.m_leftMarginByTabs;

                m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                              + m_ps.m_textIndentByTabs;
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange + m_ps.m_leftMarginByTabs;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange + m_ps.m_rightMarginByTabs;

                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
            }
            else
                insertTab();
        }
    }
    public void insertPicture(double height, double width, double verticalOffset, double horizontalOffset, byte leftColumn, byte rightColumn, ushort figureFlags, RvngBinaryData binaryData)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isSpanOpened)
                _openSpan();

            RvngPropertyList propList = new();
            _handleFrameParameters(propList, height, width, verticalOffset, horizontalOffset, leftColumn, rightColumn, figureFlags);
            m_documentInterface.OpenFrame(propList);

            propList.Clear();
            propList.Insert("librevenge:mime-type", "image/pict");
            propList.Insert("office:binary-data", binaryData);
            m_documentInterface.InsertBinaryObject(propList);

            m_documentInterface.CloseFrame();
        }
    }
    public void insertTextBox(double height, double width, double verticalOffset, double horizontalOffset, byte leftColumn, byte rightColumn, ushort figureFlags, WP3SubDocument subDocument, WP3SubDocument caption)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isSpanOpened)
                _openSpan();

            RvngPropertyList propList = new();
            _handleFrameParameters(propList, height, width, verticalOffset, horizontalOffset, leftColumn, rightColumn, figureFlags);
            m_documentInterface.OpenFrame(propList);

            propList.Clear();

            if (subDocument != null || caption != null)
            {
                m_documentInterface.OpenTextBox(propList);



                if (subDocument != null)
                    handleSubDocument(subDocument, WpxSubDocumentType.TextBox, m_parseState.m_tableList, 0);
                if (caption != null)
                    handleSubDocument(caption, WpxSubDocumentType.TextBox, m_parseState.m_tableList, 0);

                m_documentInterface.CloseTextBox();
            }

            m_documentInterface.CloseFrame();
        }
    }
    public void insertWP51Table(double height, double width, double verticalOffset, double horizontalOffset, byte leftColumn, byte rightColumn, ushort figureFlags, WP3SubDocument subDocument, WP3SubDocument caption)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isSpanOpened)
                _openSpan();

            RvngPropertyList propList = new();
            _handleFrameParameters(propList, height, width, verticalOffset, horizontalOffset, leftColumn, rightColumn, figureFlags);
            m_documentInterface.OpenFrame(propList);

            propList.Clear();

            if (subDocument != null || caption != null)
            {
                m_documentInterface.OpenTextBox(propList);



                if (subDocument != null)
                    WpdDocument.ParseEmbeddedWp5(subDocument.getStream(), m_documentInterface);

                if (caption != null)
                    handleSubDocument(caption, WpxSubDocumentType.TextBox, m_parseState.m_tableList, 0);

                m_documentInterface.CloseTextBox();
            }

            m_documentInterface.CloseFrame();
        }
    }
    internal void _handleFrameParameters(RvngPropertyList propList, double height, double width, double verticalOffset, double horizontalOffset, byte _unnamed5, byte _unnamed6, ushort figureFlags)
    {
        propList.Insert("svg:width", (double)((double)width/72.0));
        propList.Insert("svg:height", (double)((double)height/72.0));

        if ((figureFlags & 0x0080) != 0)
            propList.Insert("style:wrap", "dynamic");
        else
            propList.Insert("style:wrap", "none");

        if ((figureFlags & 0x0300) == 0x0000)
        {
            propList.Insert("text:anchor-type", "paragraph");
            propList.Insert("style:vertical-rel", "paragraph");
            propList.Insert("style:horizontal-rel", "paragraph");
            switch (figureFlags & 0x0003)
            {
            case 0x01:
                if (horizontalOffset == 0.0)
                    propList.Insert("style:horizontal-pos", "right");
                else
                {
                    propList.Insert("style:horizontal-pos", "from-left");
                    propList.Insert("svg:x", (double)((double)horizontalOffset/72.0 - (double)width/72.0 +
                                                      (double)(m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_pageMarginRight - m_ps.m_sectionMarginLeft
                                                               - m_ps.m_sectionMarginRight - m_ps.m_paragraphMarginLeft - m_ps.m_paragraphMarginRight)));
                }
                break;
            case 0x02:
                if (horizontalOffset == 0.0)
                    propList.Insert("style:horizontal-pos", "center");
                else
                {
                    propList.Insert("style:horizontal-pos", "from-left");
                    propList.Insert("svg:x", (double)((double)horizontalOffset/72.0 - (double)width/(2.0*72.0) +
                                                      (double)(m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_pageMarginRight - m_ps.m_sectionMarginLeft
                                                               - m_ps.m_sectionMarginRight - m_ps.m_paragraphMarginLeft - m_ps.m_paragraphMarginRight)/2.0));
                }
                break;
            case 0x03:
                propList.Insert("svg:width", (double)(m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_pageMarginRight - m_ps.m_sectionMarginLeft
                                                      - m_ps.m_sectionMarginRight - m_ps.m_paragraphMarginLeft - m_ps.m_paragraphMarginRight));
                propList.Insert("style:horizontal-pos", "center");
                break;
            case 0x00:
            default:
                if (horizontalOffset == 0.0)
                    propList.Insert("style:horizontal-pos", "left");
                else
                {
                    propList.Insert("style:horizontal-pos", "from-left");
                    propList.Insert("svg:x", (double)((double)horizontalOffset/72.0));
                }
                break;
            }

            if (verticalOffset == 0.0)
                propList.Insert("style:vertical-pos", "top");
            else
            {
                propList.Insert("style:vertical-pos", "from-top");
                propList.Insert("svg:y", (double)((double)verticalOffset/72.0));
            }

        }
        else if ((figureFlags & 0x0300) == 0x0100)
        {
            propList.Insert("text:anchor-type", "char");

            if ((figureFlags & 0x1f08) == 0x0100)
            {
                propList.Insert("svg:width", (double)(m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_pageMarginRight));
                propList.Insert("svg:height", (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom));
                propList.Insert("style:vertical-rel", "page-content");
                propList.Insert("style:vertical-pos", "middle");
                propList.Insert("style:horizontal-rel", "page-content");
                propList.Insert("style:horizontal-pos", "center");
            }
            else if ((figureFlags & 0x1f08) == 0x1108)
            {
                propList.Insert("style:vertical-rel", "page");
                propList.Insert("style:vertical-pos", "from-top");
                propList.Insert("svg:y", (double)((double)verticalOffset/72.0));
                propList.Insert("style:horizontal-rel", "page-start-margin");
                propList.Insert("style:horizontal-pos", "from-left");
                propList.Insert("svg:x", (double)((double)horizontalOffset/72.0));
            }
            else
            {
                propList.Insert("style:vertical-rel", "page-content");
                propList.Insert("style:horizontal-rel", "page-content");
                switch ((figureFlags & 0x1c00) >> 10)
                {
                case 0x00:
                    propList.Insert("svg:height", (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom));
                    propList.Insert("style:vertical-rel", "page-content");
                    propList.Insert("style:vertical-pos", "middle");
                    break;
                case 0x01:
                    if (verticalOffset == 0.0)
                        propList.Insert("style:vertical-pos", "top");
                    else
                    {
                        propList.Insert("style:vertical-pos", "from-top");
                        var newPosition = (double)((double)verticalOffset/72.0);
                        if (newPosition > (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                   - (double)height/72.0))
                            newPosition = (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                   - (double)height/72.0);
                        propList.Insert("svg:y", newPosition);
                    }
                    break;
                case 0x02:
                    if (verticalOffset == 0.0)
                        propList.Insert("style:vertical-pos", "middle");
                    else
                    {
                        propList.Insert("style:vertical-pos", "from-top");
                        var newPosition = (double)((m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                     - (double)height/72.0)/2.0);
                        if (newPosition > (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                   - (double)height/72.0))
                            newPosition = (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                   - (double)height/72.0);
                        propList.Insert("svg:y", newPosition);
                    }
                    break;
                case 0x03:
                    if (verticalOffset == 0.0)
                        propList.Insert("style:vertical-pos", "bottom");
                    else
                    {
                        propList.Insert("style:vertical-pos", "from-top");
                        var newPosition = (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                    - (double)height/72.0 + (double)verticalOffset/72.0);
                        if (newPosition > (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                   - (double)height/72.0))
                            newPosition = (double)(m_ps.m_pageFormLength - m_ps.m_pageMarginTop - m_ps.m_pageMarginBottom
                                                   - (double)height/72.0);
                        propList.Insert("svg:y", newPosition);
                    }
                    break;
                case 0x04:
                    propList.Insert("style:vertical-rel", "page");
                    propList.Insert("style:vertical-pos", "from-top");
                    propList.Insert("svg:y", (double)((double)verticalOffset/72.0));
                    break;
                default:
                    break;
                }

                switch (figureFlags & 0x0003)
                {
                case 0x00:
                    if (horizontalOffset == 0.0)
                        propList.Insert("style:horizontal-pos", "left");
                    else
                    {
                        propList.Insert("style:horizontal-pos", "from-left");
                        propList.Insert("svg:x", (double)((double)horizontalOffset/72.0));
                    }
                    break;
                case 0x01:
                    if (horizontalOffset == 0.0)
                        propList.Insert("style:horizontal-pos", "right");
                    else
                    {
                        propList.Insert("style:horizontal-pos", "from-left");
                        propList.Insert("svg:x", (double)(m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_pageMarginRight
                                                          - (double)width/72.0 + (double)horizontalOffset/72.0));
                    }
                    break;
                case 0x02:
                    if (horizontalOffset == 0.0)
                        propList.Insert("style:horizontal-pos", "center");
                    else
                    {
                        propList.Insert("style:horizontal-pos", "from-left");
                        propList.Insert("svg:x", (double)((m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_pageMarginRight
                                                           - (double)width/72.0)/2.0 + (double)horizontalOffset/72.0));
                    }
                    break;
                case 0x03:
                    propList.Insert("svg:width", (double)(m_ps.m_pageFormWidth - m_ps.m_pageMarginLeft - m_ps.m_pageMarginRight));
                    propList.Insert("style:horizontal-rel", "page-content");
                    propList.Insert("style:horizontal-pos", "center");
                    break;
                default:
                    break;
                }
            }
        }
        else if ((figureFlags & 0x0300) == 0x0200)
        {
            propList.Insert("text:anchor-type", "as-char");
            if ((figureFlags & 0x1c00) == 0x0000)
                propList.Insert("style:vertical-rel", "baseline");
            else
                propList.Insert("style:vertical-rel", "line");
            switch ((figureFlags & 0x1c00) >> 10)
            {
            case 0x01:
                if (verticalOffset == 0.0)
                    propList.Insert("style:vertical-pos", "top");
                else
                {
                    propList.Insert("style:vertical-pos", "from-top");
                    propList.Insert("svg:y", (double)((double)verticalOffset/72.0));
                }
                break;
            case 0x02:
                if (verticalOffset == 0.0)
                    propList.Insert("style:vertical-pos", "middle");
                else
                {
                    propList.Insert("style:vertical-pos", "from-top");
                    propList.Insert("svg:y", (double)((double)verticalOffset/72.0 - (double)height/(2.0*72.0)));
                }
                break;
            case 0x00:
            case 0x03:
                if (verticalOffset == 0.0)
                    propList.Insert("style:vertical-pos", "bottom");
                else
                {
                    propList.Insert("style:vertical-pos", "from-top");
                    propList.Insert("svg:y", (double)((double)verticalOffset/72.0 - (double)height/72.0));
                }
                break;
            case 0x04:
                break;
            default:
                break;
            }
        }
    }
    internal override void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList _unnamed2, uint _unnamed3 = 0)
    {
        var oldParseState = m_parseState;

        m_parseState = new WP3ContentParsingState();
        if (subDocumentType == WpxSubDocumentType.TextBox || subDocumentType == WpxSubDocumentType.CommentAnnotation)
        {
            m_ps.m_pageMarginRight = 0.0;
            m_ps.m_pageMarginLeft = 0.0;
        }

        bool oldIsUndoOn = isUndoOn();
        setUndoOn(false);

        if (subDocumentType == WpxSubDocumentType.HeaderFooter)
        {
            marginChange(WPX_LEFT, WPX_NUM_WPUS_PER_INCH);
            marginChange(WPX_RIGHT, WPX_NUM_WPUS_PER_INCH);
        }

        if (subDocument != null)
            ((WP3SubDocument)subDocument).parse(this);
        else
            _openSpan();


        if (m_ps.m_isParagraphOpened)
            _closeParagraph();
        if (m_ps.m_isListElementOpened)
            _closeListElement();

        m_ps.m_currentListLevel = 0;
        _changeList();



        m_parseState = oldParseState;
        setUndoOn(oldIsUndoOn);
    }
    public void headerFooterGroup(byte _unnamed0, byte _unnamed1, WP3SubDocument _unnamed2)
    {

    }
    internal override void _openParagraph()
    {
        if (m_ps.m_isTableOpened)
        {
            if (!m_ps.m_isTableRowOpened)
                insertRow();

            if (!m_ps.m_isTableCellOpened)
            {
                insertCell();
            }
        }

        base._openParagraph();
    }
    internal override void _flushText()
    {
        _insertText(m_parseState.m_textBuffer);
        m_parseState.m_textBuffer = "";
    }
}

