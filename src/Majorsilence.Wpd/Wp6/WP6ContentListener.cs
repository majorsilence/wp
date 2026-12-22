// Ported from libwpd (src/lib/WP6ContentListener.h, WP6ContentListener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2002-2005 William Lachance (wrlach@gmail.com)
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
using static Majorsilence.Wpd.WP6StyleState;
using static Majorsilence.Wpd.WP6ListType;

namespace Majorsilence.Wpd;

internal enum WP6StyleState
{
    NORMAL, DOCUMENT_NOTE, DOCUMENT_NOTE_GLOBAL, BEGIN_BEFORE_NUMBERING, BEGIN_NUMBERING_BEFORE_DISPLAY_REFERENCING, DISPLAY_REFERENCING,
    BEGIN_NUMBERING_AFTER_DISPLAY_REFERENCING, BEGIN_AFTER_NUMBERING, STYLE_BODY, STYLE_END,
}

internal enum WP6ListType { ORDERED, UNORDERED }


internal class WP6StyleStateSequence
{
    internal List<WP6StyleState> m_stateSequence = new();
    internal WP6StyleStateSequence()
    {
        clear();
    }
    internal void setCurrentState(WP6StyleState state)
    {
        for (uint i=(STATE_MEMORY-1); i>0; i--) m_stateSequence[(int)(i)] = m_stateSequence[(int)(i-1)];
        m_stateSequence[0]=state;
    }
    internal WP6StyleState getCurrentState()
    {
        return m_stateSequence[0];
    }
    internal WP6StyleState getPreviousState()
    {
        return m_stateSequence[1];
    }
    internal void clear()
    {
        m_stateSequence.Clear();
        for (int i=0; i<STATE_MEMORY; i++) m_stateSequence.Add(NORMAL);
    }
}

internal class WP6ContentParsingState
{
    internal string m_bodyText = "";
    internal string m_textBeforeNumber = "";
    internal string m_textBeforeDisplayReference = "";
    internal string m_numberText = "";
    internal string m_textAfterDisplayReference = "";
    internal string m_textAfterNumber = "";
    internal double m_paragraphMarginBottomRelative;
    internal double m_paragraphMarginBottomAbsolute;
    internal uint m_numRemovedParagraphBreaks;
    internal uint m_numListExtraTabs;
    internal bool m_isListReference;
    internal WpxTableList m_tableList = new();
    internal WpxTable m_currentTable;
    internal uint m_nextTableIndice;
    internal Stack<uint> m_listLevelStack = new();
    internal Stack<WP6ListType> m_listTypeStack = new();
    internal ushort m_currentOutlineHash;
    internal byte m_oldListLevel;
    internal WP6StyleStateSequence m_styleStateSequence = new();
    internal bool m_putativeListElementHasParagraphNumber;
    internal bool m_putativeListElementHasDisplayReferenceNumber;
    internal uint m_noteTextPID;
    internal uint m_numNestedNotes;
    internal bool m_isFrameOpened;
    internal bool m_isLinkOpened;
    internal uint m_leaderCharacter;
    internal byte m_leaderNumSpaces;
    internal List<WpxTabStop> m_tempTabStops = new();
    internal List<bool> m_tempUsePreWP9LeaderMethod = new();
    internal WpxNumberingType m_currentPageNumberingType;
    internal WP6ContentParsingState(WpxTableList tableList, uint nextTableIndice = 0)
    {
        m_paragraphMarginBottomRelative = 1.0;
        m_paragraphMarginBottomAbsolute = 0.0;
        m_numRemovedParagraphBreaks = 0;
        m_numListExtraTabs = 0;
        m_isListReference = false;
        m_tableList = tableList;
        m_nextTableIndice = nextTableIndice;
        m_currentOutlineHash = 0;
        m_oldListLevel = 0;
        m_putativeListElementHasParagraphNumber = false;
        m_putativeListElementHasDisplayReferenceNumber = false;
        m_noteTextPID = 0;
        m_numNestedNotes = 0;
        m_isFrameOpened = false;
        m_isLinkOpened = false;
        m_leaderCharacter = '.';
        m_leaderNumSpaces = 0;
        m_currentPageNumberingType = WpxNumberingType.Arabic;

    }
}

internal class WP6ListLevel
{
    internal int m_level;
    internal bool m_isListElementOpenAtLevel;
}

internal class WP6OutlineDefinition
{
    internal WpxNumberingType[] m_listTypes = new WpxNumberingType[WP6_NUM_LIST_LEVELS];
    internal WpxNumberingType getListType(int level)
    {
        if (level >= 0 && (uint)(level) < m_listTypes.Length)
            return m_listTypes[level];
        return default;
    }
    internal WP6OutlineDefinition(byte[] numberingMethods, byte _unnamed1)
    {
        _updateNumberingMethods(numberingMethods);
    }
    internal WP6OutlineDefinition()
    {
        byte[] numberingMethods = new byte[WP6_NUM_LIST_LEVELS];
        for (var numberingMethodIndex = 0; numberingMethodIndex < numberingMethods.Length; numberingMethodIndex++)
            numberingMethods[numberingMethodIndex] = WP6_INDEX_HEADER_OUTLINE_STYLE_ARABIC_NUMBERING;

        _updateNumberingMethods(numberingMethods);
    }
    internal void update(byte[] numberingMethods, byte _unnamed1)
    {
        _updateNumberingMethods(numberingMethods);
    }
    internal void _updateNumberingMethods(byte[] numberingMethods)
    {
        for (int i=0; i<WP6_NUM_LIST_LEVELS; i++)
        {
            switch (numberingMethods[i])
            {
            case WP6_INDEX_HEADER_OUTLINE_STYLE_ARABIC_NUMBERING:
                m_listTypes[i] = WpxNumberingType.Arabic;
                break;
            case WP6_INDEX_HEADER_OUTLINE_STYLE_LOWERCASE_NUMBERING:
                m_listTypes[i] = WpxNumberingType.LowerCase;
                break;
            case WP6_INDEX_HEADER_OUTLINE_STYLE_UPPERCASE_NUMBERING:
                m_listTypes[i] = WpxNumberingType.UpperCase;
                break;
            case WP6_INDEX_HEADER_OUTLINE_STYLE_LOWERCASE_ROMAN_NUMBERING:
                m_listTypes[i] = WpxNumberingType.LowerCaseRoman;
                break;
            case WP6_INDEX_HEADER_OUTLINE_STYLE_UPPERCASE_ROMAN_NUMBERING:
                m_listTypes[i] = WpxNumberingType.UpperCaseRoman;
                break;


            default:
                m_listTypes[i] = WpxNumberingType.Arabic;
                break;
            }
        }
    }
}

internal class WP6ContentListener : WpxContentListener, WP6Listener
{
    internal WP6PrefixData m_prefixData;

    public void setPrefixData(WP6PrefixData prefixData) => m_prefixData = prefixData;

    public WP6PrefixDataPacket getPrefixDataPacket(int prefixID) => m_prefixData?.getPrefixDataPacket(prefixID);

    public string getFontNameForPID(int prefixID) => getPrefixDataPacket(prefixID) is WP6FontDescriptorPacket p ? p.getFontName() : "";

    internal WP6ContentParsingState m_parseState;
    internal Dictionary<ushort, WP6OutlineDefinition> m_outlineDefineHash = new();
    internal Dictionary<uint, RvngPropertyList> m_listDefinitions = new();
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
    public void justificationChange(byte justification)
    {
        base.justificationChange(justification);
    }
    public void pageNumberingChange(WpxPageNumberPosition _unnamed0, ushort _unnamed1, ushort _unnamed2)
    {

    }
    public void pageMarginChange(byte _unnamed0, ushort _unnamed1)
    {

    }
    public void pageFormChange(ushort _unnamed0, ushort _unnamed1, WpxFormOrientation _unnamed2)
    {

    }
    public void headerFooterGroup(byte _unnamed0, byte _unnamed1, ushort _unnamed2)
    {

    }
    public void suppressPageCharacteristics(byte _unnamed0)
    {

    }
    public void setPageNumber(ushort _unnamed0)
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
    internal WP6ContentListener(List<WpxPageSpan> pageList, WpxTableList tableList, IRvngTextInterface documentInterface) : base(pageList, documentInterface)
    {
        m_parseState = new WP6ContentParsingState(tableList);

    }
    public void setDate(ushort type, ushort year, byte month, byte day, byte hour, byte minute, byte second, byte dayOfWeek, byte _unnamed8, byte _unnamed9)
    {
        // upstream: strftime(dateBuffer, DATEBUFLEN, "%Y-%m-%dT%H:%M:%S", &tm), which prints the fields without normalising them
        string dateStr = $"{year}-{month:D2}-{day:D2}T{hour:D2}:{minute:D2}:{second:D2}";

        switch (type)
        {
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_CREATION_DATE):
            m_metaData.Insert("meta:creation-date", dateStr);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DATE_COMPLETED):
            m_metaData.Insert("dcterms:available", dateStr);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_RECORDED_DATE):
            m_metaData.Insert("librevenge:recorded-date", dateStr);
            break;







        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_VERSION_DATE):
            m_metaData.Insert("dcterms:issued", dateStr);
            break;
        default:
            break;
        }
    }
    public void setExtendedInformation(ushort type, string data)
    {
        switch (type)
        {
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_AUTHOR):
            m_metaData.Insert("meta:initial-creator", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_SUBJECT):
            m_metaData.Insert("dc:subject", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_PUBLISHER):
            m_metaData.Insert("dc:publisher", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_CATEGORY):
            m_metaData.Insert("dc:type", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_KEYWORDS):
            m_metaData.Insert("meta:keyword", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_LANGUAGE):
            m_metaData.Insert("dc:language", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_ABSTRACT):
            m_metaData.Insert("dc:description", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DESCRIPTIVE_NAME):
            m_metaData.Insert("librevenge:descriptive-name", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DESCRIPTIVE_TYPE):
            m_metaData.Insert("librevenge:descriptive-type", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_ACCOUNT):
            m_metaData.Insert("librevenge:account", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_ADDRESS):
            m_metaData.Insert("librevenge:address", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_ATTACHMENTS):
            m_metaData.Insert("librevenge:attachments", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_AUTHORIZATION):
            m_metaData.Insert("librevenge:authorization", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_BILL_TO):
            m_metaData.Insert("librevenge:bill-to", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_BLIND_COPY):
            m_metaData.Insert("librevenge:blind-copy", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_CARBON_COPY):
            m_metaData.Insert("librevenge:carbon-copy", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_CHECKED_BY):
            m_metaData.Insert("librevenge:checked-by", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_CLIENT):
            m_metaData.Insert("librevenge:client", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_COMMENTS):
            m_metaData.Insert("librevenge:comments", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DEPARTMENT):
            m_metaData.Insert("librevenge:department", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DESTINATION):
            m_metaData.Insert("librevenge:destination", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DISPOSITION):
            m_metaData.Insert("librevenge:disposition", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DIVISION):
            m_metaData.Insert("librevenge:division", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DOCUMENT_NUMBER):
            m_metaData.Insert("librevenge:document-number", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_EDITOR):
            m_metaData.Insert("librevenge:editor", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_FORWARD_TO):
            m_metaData.Insert("librevenge:forward-to", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_GROUP):
            m_metaData.Insert("librevenge:group", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_MAIL_STOP):
            m_metaData.Insert("librevenge:mail-stop", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_MATTER):
            m_metaData.Insert("librevenge:matter", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_OFFICE):
            m_metaData.Insert("librevenge:office", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_OWNER):
            m_metaData.Insert("librevenge:owner", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_PROJECT):
            m_metaData.Insert("librevenge:project", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_PURPOSE):
            m_metaData.Insert("librevenge:purpose", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_RECEIVED_FROM):
            m_metaData.Insert("librevenge:received-from", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_RECORDED_BY):
            m_metaData.Insert("librevenge:recorded-by", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_REFERENCE):
            m_metaData.Insert("librevenge:reference", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_REVISION_NOTES):
            m_metaData.Insert("librevenge:revision-notes", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_REVISION_NUMBER):
            m_metaData.Insert("librevenge:revision-number", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_SECTION):
            m_metaData.Insert("librevenge:section", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_SECURITY):
            m_metaData.Insert("librevenge:security", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_SOURCE):
            m_metaData.Insert("dc:source", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_STATUS):
            m_metaData.Insert("librevenge:status", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_TELEPHONE_NUMBER):
            m_metaData.Insert("librevenge:telephone-number", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_TYPIST):
            m_metaData.Insert("dc:creator", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_VERSION_NOTES):
            m_metaData.Insert("librevenge:version-notes", data);
            break;
        case (WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_VERSION_NUMBER):
            m_metaData.Insert("librevenge:version-number", data);
            break;
        default:
            break;
        }
    }
    public void setAlignmentCharacter(uint character)
    {
        if (!isUndoOn())
        {
            m_ps.m_alignmentCharacter = character;
        }
    }
    public void setLeaderCharacter(uint character, byte numSpaces)
    {
        System.Diagnostics.Debug.Assert(m_ps.m_tabStops.Count == m_parseState.m_tempUsePreWP9LeaderMethod.Count);

        if (!isUndoOn())
        {
            m_parseState.m_leaderCharacter = character;
            m_parseState.m_leaderNumSpaces = numSpaces;
            for (size_t i=0; i<m_ps.m_tabStops.Count; i++)
            {

                if (m_parseState.m_tempUsePreWP9LeaderMethod[i])
                {
                    var tabStop = m_ps.m_tabStops[i];
                    tabStop.m_leaderCharacter = m_parseState.m_leaderCharacter;
                    tabStop.m_leaderNumSpaces = m_parseState.m_leaderNumSpaces;
                    m_ps.m_tabStops[i] = tabStop;
                }
            }
        }
    }
    public void insertCharacter(uint character)
    {
        if (!isUndoOn())
        {
            uint tmpCharacter = _mapNonUnicodeCharacter(character);

            if (m_parseState.m_styleStateSequence.getCurrentState() == STYLE_BODY ||
                    m_parseState.m_styleStateSequence.getCurrentState() == NORMAL)
            {
                if (!m_ps.m_isSpanOpened)
                    _openSpan();
                m_parseState.m_isListReference = false;
                Wpx.AppendUcs4(ref m_parseState.m_bodyText, tmpCharacter);
            }
            else if (m_parseState.m_styleStateSequence.getCurrentState() == BEGIN_BEFORE_NUMBERING)
            {
                m_parseState.m_isListReference = true;
                Wpx.AppendUcs4(ref m_parseState.m_textBeforeNumber, tmpCharacter);
            }
            else if (m_parseState.m_styleStateSequence.getCurrentState() == BEGIN_NUMBERING_BEFORE_DISPLAY_REFERENCING)
            {

                Wpx.AppendUcs4(ref m_parseState.m_textBeforeDisplayReference, tmpCharacter);
                m_parseState.m_isListReference = true;
            }
            else if (m_parseState.m_styleStateSequence.getCurrentState() == DISPLAY_REFERENCING)
            {

                Wpx.AppendUcs4(ref m_parseState.m_numberText, tmpCharacter);
                m_parseState.m_isListReference = true;
            }
            else if (m_parseState.m_styleStateSequence.getCurrentState() == BEGIN_NUMBERING_AFTER_DISPLAY_REFERENCING)
            {

                Wpx.AppendUcs4(ref m_parseState.m_textAfterDisplayReference, tmpCharacter);
                m_parseState.m_isListReference = true;
            }
            else if (m_parseState.m_styleStateSequence.getCurrentState() == BEGIN_AFTER_NUMBERING)
            {
                Wpx.AppendUcs4(ref m_parseState.m_textAfterNumber, tmpCharacter);
                m_parseState.m_isListReference = true;
            }
        }
    }
    public void defineTabStops(bool isRelative, List<WpxTabStop> tabStops, List<bool> usePreWP9LeaderMethods)
    {
        if (!isUndoOn())
        {


            m_ps.m_isTabPositionRelative = isRelative;

            m_ps.m_tabStops = new(tabStops);
            m_parseState.m_tempTabStops = new(tabStops);
            m_parseState.m_tempUsePreWP9LeaderMethod = new(usePreWP9LeaderMethods);

            setLeaderCharacter(m_parseState.m_leaderCharacter, m_parseState.m_leaderNumSpaces);
        }
    }
    public void insertTab(byte tabType, double tabPosition)
    {
        bool tmpHasTabPositionInformation = true;
        if (tabPosition >= (double)((double)0xFFFE/(double)WPX_NUM_WPUS_PER_INCH))
            tmpHasTabPositionInformation = false;
        else
            tabPosition = _movePositionToFirstColumn(tabPosition);

        if (!isUndoOn())
        {

            if ((m_parseState.m_styleStateSequence.getCurrentState() == STYLE_BODY) ||
                    (m_parseState.m_styleStateSequence.getCurrentState() == NORMAL))
            {
                switch ((tabType & 0xF8) >> 3)
                {
                case WP6_TAB_GROUP_TABLE_TAB:
                case WP6_TAB_GROUP_BAR_TAB:



                case WP6_TAB_GROUP_CENTER_TAB:

                case WP6_TAB_GROUP_RIGHT_TAB:
                case WP6_TAB_GROUP_DECIMAL_TAB:
                    if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
                    {
                        if (m_ps.m_currentListLevel == 0)
                            _openParagraph();
                        else
                            _openListElement();
                    }
                    break;

                default:
                    break;
                }
            }


            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                switch ((tabType & 0xF8) >> 3)
                {

                case WP6_TAB_GROUP_CENTER_ON_MARGINS:
                case WP6_TAB_GROUP_CENTER_ON_CURRENT_POSITION:
                    m_ps.m_tempParagraphJustification = WPX_PARAGRAPH_JUSTIFICATION_CENTER;
                    break;

                case WP6_TAB_GROUP_FLUSH_RIGHT:
                    m_ps.m_tempParagraphJustification = WPX_PARAGRAPH_JUSTIFICATION_RIGHT;
                    break;


                case WP6_TAB_GROUP_LEFT_TAB:
                    if (!tmpHasTabPositionInformation)

                        m_ps.m_textIndentByTabs += 0.5f;
                    else
                        m_ps.m_textIndentByTabs = tabPosition - m_ps.m_paragraphMarginLeft - m_ps.m_pageMarginLeft
                                                   - m_ps.m_sectionMarginLeft - m_ps.m_textIndentByParagraphIndentChange;
                    if (m_parseState.m_isListReference)
                        m_parseState.m_numListExtraTabs++;
                    break;

                case WP6_TAB_GROUP_BACK_TAB:
                    if (!tmpHasTabPositionInformation)

                        m_ps.m_textIndentByTabs -= 0.5f;
                    else
                        m_ps.m_textIndentByTabs = tabPosition - m_ps.m_paragraphMarginLeft - m_ps.m_pageMarginLeft
                                                   - m_ps.m_sectionMarginLeft - m_ps.m_textIndentByParagraphIndentChange;
                    if (m_parseState.m_isListReference && m_parseState.m_numListExtraTabs > 0)
                        m_parseState.m_numListExtraTabs--;
                    break;

                case WP6_TAB_GROUP_LEFT_INDENT:
                    if (!tmpHasTabPositionInformation)

                        m_ps.m_leftMarginByTabs += 0.5f;
                    else
                        m_ps.m_leftMarginByTabs = tabPosition - m_ps.m_pageMarginLeft - m_ps.m_sectionMarginRight
                                                   - m_ps.m_leftMarginByPageMarginChange - m_ps.m_leftMarginByParagraphMarginChange;
                    if (m_parseState.m_isListReference)
                        m_parseState.m_numListExtraTabs++;
                    if (m_ps.m_paragraphTextIndent != 0.0)
                        m_ps.m_textIndentByTabs -= m_ps.m_paragraphTextIndent;
                    break;

                case WP6_TAB_GROUP_LEFT_RIGHT_INDENT:
                    if (!tmpHasTabPositionInformation)

                        m_ps.m_leftMarginByTabs += 0.5f;
                    else
                        m_ps.m_leftMarginByTabs = tabPosition - m_ps.m_pageMarginLeft - m_ps.m_sectionMarginLeft
                                                   - m_ps.m_leftMarginByPageMarginChange - m_ps.m_leftMarginByParagraphMarginChange;
                    if (m_parseState.m_isListReference)
                        m_parseState.m_numListExtraTabs++;


                    m_ps.m_rightMarginByTabs = m_ps.m_leftMarginByTabs;
                    if (m_ps.m_paragraphTextIndent != 0.0)
                        m_ps.m_textIndentByTabs -= m_ps.m_paragraphTextIndent;
                    break;

                default:
                    break;
                }
                m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                              + m_ps.m_textIndentByTabs;
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange + m_ps.m_leftMarginByTabs;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange + m_ps.m_rightMarginByTabs;

                if (!m_parseState.m_isListReference)
                    m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;

            }
            else if ((m_parseState.m_styleStateSequence.getCurrentState() == STYLE_BODY) ||
                     (m_parseState.m_styleStateSequence.getCurrentState() == NORMAL))
            {
                m_parseState.m_isListReference = false;

                if (!m_ps.m_isSpanOpened)
                    _openSpan();
                else
                    _flushText();

                switch ((tabType & 0xF8) >> 3)
                {
                case WP6_TAB_GROUP_TABLE_TAB:
                case WP6_TAB_GROUP_LEFT_TAB:
                case WP6_TAB_GROUP_LEFT_INDENT:
                case WP6_TAB_GROUP_LEFT_RIGHT_INDENT:
                case WP6_TAB_GROUP_CENTER_ON_MARGINS:
                case WP6_TAB_GROUP_CENTER_ON_CURRENT_POSITION:
                case WP6_TAB_GROUP_CENTER_TAB:
                case WP6_TAB_GROUP_FLUSH_RIGHT:
                case WP6_TAB_GROUP_RIGHT_TAB:
                case WP6_TAB_GROUP_DECIMAL_TAB:
                    m_documentInterface.InsertTab();
                    break;
                case WP6_TAB_GROUP_BAR_TAB:
                    m_documentInterface.InsertTab();
                    insertCharacter('|');
                    break;

                default:
                    break;
                }
            }
        }
    }
    public void handleLineBreak()
    {
        if (!isUndoOn())
        {
            if (m_parseState.m_styleStateSequence.getCurrentState() == STYLE_BODY ||
                    m_parseState.m_styleStateSequence.getCurrentState() == NORMAL)
            {
                m_parseState.m_isListReference = false;

                if (!m_ps.m_isSpanOpened)
                    _openSpan();
                else
                    _flushText();

                m_documentInterface.InsertLineBreak();
            }
        }
    }
    public void insertEOL()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
                _openSpan();
            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();
        }
    }
    public void characterColorChange(byte red, byte green, byte blue)
    {
        if (!isUndoOn())
        {
            _closeSpan();
            m_ps.m_fontColor.m_r = red;
            m_ps.m_fontColor.m_g = green;
            m_ps.m_fontColor.m_b = blue;
        }
    }
    public void characterShadingChange(byte shading)
    {
        if (!isUndoOn())
        {
            _closeSpan();
            m_ps.m_fontColor.m_s = shading;
        }
    }
    public void highlightChange(bool isOn, RgbsColor color)
    {
        if (!isUndoOn())
        {
            _closeSpan();
            m_ps.m_highlightColor = null;
            if (isOn)
                m_ps.m_highlightColor = new RgbsColor(color.m_r, color.m_g, color.m_b, color.m_s);
        }
    }
    public void fontChange(ushort matchedFontPointSize, ushort fontPID, string fontName)
    {
        if (!isUndoOn())
        {
            _closeSpan();
            if (matchedFontPointSize != 0)
            {
                m_ps.m_fontSize = Wpx.WpuToFontPointSize(matchedFontPointSize);


                m_ps.m_paragraphMarginBottom =
                    (double)(((m_parseState.m_paragraphMarginBottomRelative - 1.0)*m_ps.m_fontSize)/72.0) +
                    m_parseState.m_paragraphMarginBottomAbsolute;
            }
            if (fontPID != 0)
            {
                string pidFontName = getFontNameForPID(fontPID);
                if (pidFontName.Length != 0)
                    m_ps.m_fontName = pidFontName;
            }
            else if (fontName.Length != 0)
                m_ps.m_fontName = fontName;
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
            case WP6_ATTRIBUTE_EXTRA_LARGE:
                textAttributeBit = WPX_EXTRA_LARGE_BIT;
                break;
            case WP6_ATTRIBUTE_VERY_LARGE:
                textAttributeBit = WPX_VERY_LARGE_BIT;
                break;
            case WP6_ATTRIBUTE_LARGE:
                textAttributeBit = WPX_LARGE_BIT;
                break;
            case WP6_ATTRIBUTE_SMALL_PRINT:
                textAttributeBit = WPX_SMALL_PRINT_BIT;
                break;
            case WP6_ATTRIBUTE_FINE_PRINT:
                textAttributeBit = WPX_FINE_PRINT_BIT;
                break;
            case WP6_ATTRIBUTE_SUBSCRIPT:
                textAttributeBit = WPX_SUBSCRIPT_BIT;
                break;
            case WP6_ATTRIBUTE_SUPERSCRIPT:
                textAttributeBit = WPX_SUPERSCRIPT_BIT;
                break;
            case WP6_ATTRIBUTE_OUTLINE:
                textAttributeBit = WPX_OUTLINE_BIT;
                break;
            case WP6_ATTRIBUTE_ITALICS:
                textAttributeBit = WPX_ITALICS_BIT;
                break;
            case WP6_ATTRIBUTE_SHADOW:
                textAttributeBit = WPX_SHADOW_BIT;
                break;
            case WP6_ATTRIBUTE_REDLINE:
                textAttributeBit = WPX_REDLINE_BIT;
                break;
            case WP6_ATTRIBUTE_DOUBLE_UNDERLINE:
                textAttributeBit = WPX_DOUBLE_UNDERLINE_BIT;
                break;
            case WP6_ATTRIBUTE_BOLD:
                textAttributeBit = WPX_BOLD_BIT;
                break;
            case WP6_ATTRIBUTE_STRIKE_OUT:
                textAttributeBit = WPX_STRIKEOUT_BIT;
                break;
            case WP6_ATTRIBUTE_UNDERLINE:
                textAttributeBit = WPX_UNDERLINE_BIT;
                break;
            case WP6_ATTRIBUTE_SMALL_CAPS:
                textAttributeBit = WPX_SMALL_CAPS_BIT;
                break;
            case WP6_ATTRIBUTE_BLINK:
                textAttributeBit = WPX_BLINK_BIT;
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
    public void spacingAfterParagraphChange(double spacingRelative, double spacingAbsolute)
    {
        if (!isUndoOn())
        {
            m_parseState.m_paragraphMarginBottomRelative = spacingRelative;
            m_parseState.m_paragraphMarginBottomAbsolute = spacingAbsolute;



            m_ps.m_paragraphMarginBottom =
                (double)(((m_parseState.m_paragraphMarginBottomRelative - 1.0)*m_ps.m_fontSize)/72.0) +
                m_parseState.m_paragraphMarginBottomAbsolute;

        }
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

            if (!m_parseState.m_isListReference)
                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void paragraphMarginChange(byte side, short margin)
    {
        if (!isUndoOn())
        {



            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();

            m_ps.m_currentListLevel = 0;

            var marginInch = (double)((double)margin / (double)WPX_NUM_WPUS_PER_INCH);
            switch (side)
            {
            case WPX_LEFT:



                m_ps.m_leftMarginByParagraphMarginChange = marginInch;

                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange
                                              + m_ps.m_leftMarginByTabs;
                break;
            case WPX_RIGHT:
                m_ps.m_rightMarginByParagraphMarginChange = marginInch;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange
                                               + m_ps.m_rightMarginByTabs;
                break;
            default:
                break;
            }

            if (!m_parseState.m_isListReference)
                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void indentFirstLineChange(short offset)
    {
        if (!isUndoOn())
        {
            var offsetInch = (double)((double)offset / (double)WPX_NUM_WPUS_PER_INCH);
            m_ps.m_textIndentByParagraphIndentChange = offsetInch;



            m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                          + m_ps.m_textIndentByTabs;

            if (!m_parseState.m_isListReference)
                m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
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
    public void updateOutlineDefinition(ushort outlineHash, byte[] numberingMethods, byte tabBehaviourFlag)
    {
        if (!m_outlineDefineHash.TryGetValue(outlineHash, out var tempOutlineDefinition))
            m_outlineDefineHash[outlineHash] = tempOutlineDefinition = new WP6OutlineDefinition();
        tempOutlineDefinition.update(numberingMethods, tabBehaviourFlag);
    }
    public void paragraphNumberOn(ushort outlineHash, byte level, byte _unnamed2)
    {
        if (!isUndoOn())
        {
            _paragraphNumberOn(outlineHash, (byte)(level + 1));
        }
    }
    public void paragraphNumberOff()
    {
        if (!isUndoOn())
        {






            m_parseState.m_styleStateSequence.setCurrentState(NORMAL);
        }
    }
    public void displayNumberReferenceGroupOn(byte subGroup, byte _unnamed1)
    {
        if (!isUndoOn())
        {
            switch (subGroup)
            {
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_PARAGRAPH_NUMBER_DISPLAY_ON:
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_USER_DEFINED_NUMBER_DISPLAY_ON:


                if (m_parseState.m_styleStateSequence.getCurrentState() == BEGIN_BEFORE_NUMBERING)
                {

                    if (m_ps.m_currentListLevel == 0)
                        _paragraphNumberOn(0, 1);
                    else
                        _paragraphNumberOn(0, m_ps.m_currentListLevel);
                }
                m_parseState.m_styleStateSequence.setCurrentState(DISPLAY_REFERENCING);


                if (m_parseState.m_putativeListElementHasDisplayReferenceNumber)
                {
                    m_parseState.m_numberText = "";
                    m_parseState.m_textAfterDisplayReference = "";
                }
                m_parseState.m_putativeListElementHasDisplayReferenceNumber = true;
                break;
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_FOOTNOTE_NUMBER_DISPLAY_ON:
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_ENDNOTE_NUMBER_DISPLAY_ON:
                m_parseState.m_styleStateSequence.setCurrentState(DISPLAY_REFERENCING);
                break;
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_PAGE_NUMBER_DISPLAY_ON:
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_TOTAL_NUMBER_OF_PAGES_DISPLAY_ON:
                m_parseState.m_styleStateSequence.setCurrentState(DISPLAY_REFERENCING);
                break;
            default:
                break;
            }
        }
    }
    public void displayNumberReferenceGroupOff(byte subGroup)
    {
        if (!isUndoOn())
        {
            switch (subGroup)
            {
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_PARAGRAPH_NUMBER_DISPLAY_OFF:
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_USER_DEFINED_NUMBER_DISPLAY_OFF:
                if (m_parseState.m_styleStateSequence.getPreviousState() == BEGIN_NUMBERING_BEFORE_DISPLAY_REFERENCING)
                    m_parseState.m_styleStateSequence.setCurrentState(BEGIN_NUMBERING_AFTER_DISPLAY_REFERENCING);
                else
                {
                    m_parseState.m_styleStateSequence.setCurrentState(m_parseState.m_styleStateSequence.getPreviousState());


                    if (m_parseState.m_styleStateSequence.getCurrentState() == BEGIN_BEFORE_NUMBERING)
                    {
                        m_parseState.m_textBeforeNumber += m_parseState.m_numberText;
                        m_parseState.m_textBeforeNumber = "";
                    }

                }
                break;
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_FOOTNOTE_NUMBER_DISPLAY_OFF:
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_ENDNOTE_NUMBER_DISPLAY_OFF:
                m_parseState.m_styleStateSequence.setCurrentState(m_parseState.m_styleStateSequence.getPreviousState());
                break;
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_PAGE_NUMBER_DISPLAY_OFF:
            case WP6_DISPLAY_NUMBER_REFERENCE_GROUP_TOTAL_NUMBER_OF_PAGES_DISPLAY_OFF:
                m_parseState.m_numberText = "";
                _flushText();
                _openSpan();


                {
                    RvngPropertyList propList = new();
                    propList.Insert("style:num-format", Wpx.NumberingTypeToString(m_parseState.m_currentPageNumberingType));

                    if (subGroup == WP6_DISPLAY_NUMBER_REFERENCE_GROUP_PAGE_NUMBER_DISPLAY_OFF)
                    {
                        propList.Insert("librevenge:field-type", "text:page-number");
                        m_documentInterface.InsertField(propList);
                    }
                    else
                    {
                        propList.Insert("librevenge:field-type", "text:page-count");
                        m_documentInterface.InsertField(propList);
                    }
                }
                m_parseState.m_styleStateSequence.setCurrentState(m_parseState.m_styleStateSequence.getPreviousState());
                break;
            default:
                break;
            }
        }
    }
    public void styleGroupOn(byte subGroup)
    {
        if (!isUndoOn())
        {
            switch (subGroup)
            {
            case WP6_STYLE_GROUP_PARASTYLE_BEGIN_ON_PART1:



                if (m_ps.m_isParagraphOpened)
                    _closeParagraph();
                if (m_ps.m_isListElementOpened)
                    _closeListElement();
                if (m_ps.m_sectionAttributesChanged && !m_ps.m_inSubDocument && !m_ps.m_isTableOpened)
                    _closeSection();

                m_parseState.m_styleStateSequence.setCurrentState(BEGIN_BEFORE_NUMBERING);
                m_parseState.m_putativeListElementHasParagraphNumber = false;
                m_parseState.m_putativeListElementHasDisplayReferenceNumber = false;
                break;
            case WP6_STYLE_GROUP_PARASTYLE_BEGIN_ON_PART2:

                m_ps.m_listBeginPosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
                break;
            case WP6_STYLE_GROUP_PARASTYLE_END_ON:

                m_parseState.m_styleStateSequence.setCurrentState(STYLE_END);
                break;
            default:
                break;
            }
        }
    }
    public void styleGroupOff(byte subGroup)
    {
        if (!isUndoOn())
        {

            switch (subGroup)
            {
            case WP6_STYLE_GROUP_PARASTYLE_BEGIN_OFF_PART1:

                break;
            case WP6_STYLE_GROUP_PARASTYLE_BEGIN_OFF_PART2:

                m_parseState.m_styleStateSequence.setCurrentState(STYLE_BODY);
                break;
            case WP6_STYLE_GROUP_PARASTYLE_END_OFF:

                m_parseState.m_styleStateSequence.setCurrentState(NORMAL);
                break;
            default:
                break;
            }
        }
    }
    public void globalOn(byte systemStyle)
    {
        if (!isUndoOn())
        {
            if (systemStyle == WP6_SYSTEM_STYLE_FOOTNOTE || systemStyle == WP6_SYSTEM_STYLE_ENDNOTE)
                m_parseState.m_styleStateSequence.setCurrentState(DOCUMENT_NOTE_GLOBAL);
        }
    }
    public void globalOff()
    {
        if (!isUndoOn())
        {

            m_parseState.m_styleStateSequence.setCurrentState(NORMAL);
        }
    }
    public void noteOn(ushort textPID)
    {
        if (!isUndoOn())
        {
            if (m_ps.m_isNote)
            {
                m_parseState.m_numNestedNotes++;
                return;
            }

            if (!m_ps.m_isParagraphOpened)
                _openParagraph();
            else
            {
                _flushText();
                _closeSpan();
            }
            m_parseState.m_styleStateSequence.setCurrentState(DOCUMENT_NOTE);


            m_parseState.m_noteTextPID = textPID;
            m_ps.m_isNote = true;
        }
    }
    public void noteOff(WpxNoteType noteType)
    {
        if (!isUndoOn())
        {
            if (m_parseState.m_numNestedNotes > 0)
            {
                m_parseState.m_numNestedNotes--;
                return;
            }

            m_parseState.m_styleStateSequence.setCurrentState(NORMAL);
            WpxNumberingType numberingType = Wpx.ExtractNumberingTypeFromBuf(m_parseState.m_numberText, WpxNumberingType.Arabic);
            int number = Wpx.ExtractDisplayReferenceNumberFromBuf(m_parseState.m_numberText, numberingType);
            m_parseState.m_numberText = "";

            RvngPropertyList propList = new();
            if (number != 0)
                propList.Insert("librevenge:number", number);

            if (noteType == WpxNoteType.Footnote)
                m_documentInterface.OpenFootnote(propList);
            else
                m_documentInterface.OpenEndnote(propList);

            var textPID = (ushort)m_parseState.m_noteTextPID;
            handleSubDocument(((textPID != 0 && getPrefixDataPacket(textPID) != null) ? getPrefixDataPacket(textPID).getSubDocument() : null),
                              WpxSubDocumentType.Note, m_parseState.m_tableList, m_parseState.m_nextTableIndice);

            if (noteType == WpxNoteType.Footnote)
                m_documentInterface.CloseFootnote();
            else
                m_documentInterface.CloseEndnote();
            m_ps.m_isNote = false;
            m_parseState.m_numNestedNotes = 0;
        }
    }
    public void setPageNumberingType(WpxNumberingType pageNumberingType)
    {
        if (!isUndoOn())
        {
            m_parseState.m_currentPageNumberingType = pageNumberingType;
        }
    }
    public void defineTable(byte position, ushort leftOffset)
    {
        if (!isUndoOn())
        {

            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();

            m_ps.m_currentListLevel = 0;
            _changeList();

            switch (position & 0x07)
            {
            case 0:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_ALIGN_WITH_LEFT_MARGIN;
                break;
            case 1:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_ALIGN_WITH_RIGHT_MARGIN;
                break;
            case 2:
                m_ps.m_tableDefinition.m_positionBits = WPX_TABLE_POSITION_CENTER_BETWEEN_MARGINS;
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

            m_ps.m_tableDefinition.m_leftOffset = (double)((double)leftOffset / (double)WPX_NUM_WPUS_PER_INCH) - m_ps.m_paragraphMarginLeft;


            m_ps.m_tableDefinition.m_columns.Clear();
            m_ps.m_tableDefinition.m_columnsProperties.Clear();


            var index = m_parseState.m_nextTableIndice++;
            if (index >= m_parseState.m_tableList.size())
                throw new WpdParseException();
            m_parseState.m_currentTable = m_parseState.m_tableList[(int)(index)];
            if (m_parseState.m_currentTable == null)
                throw new WpdParseException();
            m_parseState.m_currentTable.makeBordersConsistent();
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

            WpxColumnProperties colProp = new();
            colProp.m_attributes = attributes;
            colProp.m_alignment = alignment;


            m_ps.m_tableDefinition.m_columns.Add(colDef);

            m_ps.m_tableDefinition.m_columnsProperties.Add(colProp);


            m_ps.m_numRowsToSkip.Add(0);
        }
    }
    public void startTable()
    {
        if (!isUndoOn())
        {

            m_ps.m_paragraphJustificationBeforeTable = m_ps.m_paragraphJustification;



            if (m_ps.m_sectionAttributesChanged && !m_ps.m_isTableOpened)



            {
                _closeSection();
                _openSection();
                m_ps.m_sectionAttributesChanged = false;
            }
            if (m_parseState.m_currentTable == null)
                throw new WpdParseException();

            if (!m_parseState.m_currentTable.isEmpty())
                _openTable();

        }
    }
    public void insertRow(ushort rowHeight, bool isMinimumHeight, bool isHeaderRow)
    {
        if (!isUndoOn() && m_ps.m_isTableOpened)
        {
            _flushText();
            var rowHeightInch = (double)((double) rowHeight / (double)WPX_NUM_WPUS_PER_INCH);
            _openTableRow(rowHeightInch, isMinimumHeight, isHeaderRow);
        }
    }
    public void insertCell(byte colSpan, byte rowSpan, byte _unnamed2, RgbsColor cellFgColor, RgbsColor cellBgColor, RgbsColor cellBorderColor, WpxVerticalAlignment cellVerticalAlignment, bool useCellAttributes, uint cellAttributes)
    {
        if (!isUndoOn() && m_ps.m_isTableOpened)
        {
            if (m_ps.m_currentTableRow < 0)
            {

                throw new WpdParseException();
            }

            if (m_parseState.m_currentTable == null)
            {

                throw new WpdParseException();
            }

            if ((int)m_parseState.m_currentTable.getRowCount() <= (int)m_ps.m_currentTableRow)
            {

                throw new WpdParseException();
            }

            if ((int)m_parseState.m_currentTable.getColumnCount((uint)m_ps.m_currentTableRow) <= (int)m_ps.m_currentTableCellNumberInRow)
            {

                throw new WpdParseException();
            }

            _flushText();

            _openTableCell(colSpan, rowSpan, m_parseState.m_currentTable.getCell((int)((uint)m_ps.m_currentTableRow),
                                                                                   (int)((uint)m_ps.m_currentTableCellNumberInRow)).m_borderBits, cellFgColor, cellBgColor,
                           cellBorderColor, cellVerticalAlignment);

            m_ps.m_cellAttributeBits = 0;
            if (useCellAttributes)
                m_ps.m_cellAttributeBits = cellAttributes;
            else if (m_ps.m_currentTableCol > 0 && m_ps.m_tableDefinition.m_columnsProperties.Count >= (uint)m_ps.m_currentTableCol)
                m_ps.m_cellAttributeBits = m_ps.m_tableDefinition.m_columnsProperties[(int)((uint)(m_ps.m_currentTableCol-1))].m_attributes;

            if (m_ps.m_currentTableCol > 0 && m_ps.m_tableDefinition.m_columnsProperties.Count >= (uint)m_ps.m_currentTableCol)
                justificationChange(m_ps.m_tableDefinition.m_columnsProperties[(int)((uint)(m_ps.m_currentTableCol-1))].m_alignment);
        }
    }
    public void endTable()
    {
        if (!isUndoOn())
        {
            _flushText();
            _closeTable();
            m_ps.m_numRowsToSkip.Clear();

            m_ps.m_paragraphJustification = m_ps.m_paragraphJustificationBeforeTable;
        }
    }
    public void boxOn(byte _unnamed0, byte generalPositioningFlags, byte horizontalPositioningFlags, short horizontalOffset, byte _unnamed4, byte _unnamed5, byte verticalPositioningFlags, short verticalOffset, byte widthFlags, ushort width, byte heightFlags, ushort height, byte boxContentType, ushort nativeWidth, ushort nativeHeight, string linkTarget)
    {
        if (isUndoOn() || (m_ps.m_isTableOpened && !m_ps.m_isTableCellOpened))
            return;

        if (!m_ps.m_isSpanOpened)
            _openSpan();
        else
            _flushText();

        if (linkTarget.Length != 0)
        {
            RvngPropertyList linkPropList = new();

            linkPropList.Insert("librevenge:type", "link");
            linkPropList.Insert("librevenge:link-source", "frame");
            linkPropList.Insert("xlink:href", linkTarget);

            m_documentInterface.OpenLink(linkPropList);
            m_parseState.m_isLinkOpened = true;
        }

        RvngPropertyList propList = new();

        if ((heightFlags & 0x01) != 0)
            propList.Insert("style:rel-height", "scale");
        else
            propList.Insert("svg:height", (double)((double)height/(double)WPX_NUM_WPUS_PER_INCH));

        if ((widthFlags & 0x01) != 0)
            propList.Insert("style:rel-width", "scale");
        else
            propList.Insert("svg:width", (double)((double)width/(double)WPX_NUM_WPUS_PER_INCH));

        if (boxContentType != 0x01)
        {
            propList.Insert("svg:height", (double)((double)height/(double)WPX_NUM_WPUS_PER_INCH));
            propList.Insert("svg:width", (double)((double)width/(double)WPX_NUM_WPUS_PER_INCH));
        }

        if ((boxContentType == 0x03) && nativeWidth != 0 && nativeHeight != 0)
        {

            if (((heightFlags & 0x01)) != 0 && ((widthFlags & 0x01)) != 0)
            {
                propList.Insert("svg:height", (double)((double)nativeHeight/(double)WPX_NUM_WPUS_PER_INCH));
                propList.Insert("svg:width", (double)((double)nativeWidth/(double)WPX_NUM_WPUS_PER_INCH));
            }
            else
            {
                if ((heightFlags & 0x01) != 0)
                    propList.Insert("svg:height", (double)((double)width * (double)nativeHeight /
                                                           ((double)nativeWidth * (double)WPX_NUM_WPUS_PER_INCH)));
                if ((widthFlags & 0x01) != 0)
                    propList.Insert("svg:width", (double)((double)height * (double)nativeWidth /
                                                          ((double)nativeHeight * (double)WPX_NUM_WPUS_PER_INCH)));
            }
        }

        if (horizontalOffset != 0)
            propList.Insert("svg:x", (double)((double)horizontalOffset/(double)WPX_NUM_WPUS_PER_INCH));

        switch (generalPositioningFlags & 0x03)
        {
        case 0x00:
            propList.Insert("text:anchor-type", "char");
            switch (horizontalPositioningFlags & 0x03)
            {
            case 0x00:
                propList.Insert("style:horizontal-rel", "page");
                if (horizontalOffset != 0)
                    propList.Insert("style:horizontal-pos", "from-left");
                else
                    propList.Insert("style:horizontal-pos", "left");
                break;
            case 0x01:
            case 0x02:
                switch ((horizontalPositioningFlags & 0x1C) >> 2)
                {
                case 0x00:
                    propList.Insert("style:horizontal-rel", "page-content");
                    propList.Insert("style:horizontal-pos", "from-left");
                    propList.Insert("svg:x", (double)((double)horizontalOffset/(double)WPX_NUM_WPUS_PER_INCH)
                                    + m_ps.m_leftMarginByPageMarginChange + m_ps.m_sectionMarginLeft);
                    break;
                case 0x01:
                    propList.Insert("style:horizontal-rel", "page-end-margin");
                    propList.Insert("style:horizontal-pos", "from-left");
                    propList.Insert("svg:x", (double)((double)horizontalOffset/(double)WPX_NUM_WPUS_PER_INCH)
                                    - (double)((double)width/(double)WPX_NUM_WPUS_PER_INCH)
                                    - m_ps.m_rightMarginByPageMarginChange - m_ps.m_sectionMarginRight);
                    break;
                case 0x02:
                    propList.Insert("style:horizontal-rel", "page-content");
                    propList.Insert("style:horizontal-pos", "center");
                    break;
                case 0x03:
                    break;
                default:
                    break;
                }
                break;
            default:
                break;
            }
            break;
        case 0x01:
            propList.Insert("text:anchor-type", "paragraph");
            switch (horizontalPositioningFlags & 0x03)
            {
            case 0x00:
                propList.Insert("style:horizontal-rel", "page");
                if (horizontalOffset != 0)
                    propList.Insert("style:horizontal-pos", "from-left");
                else
                    propList.Insert("style:horizontal-pos", "left");
                break;
            case 0x01:
            case 0x02:
                switch ((horizontalPositioningFlags & 0x1C) >> 2)
                {
                case 0x00:
                    propList.Insert("style:horizontal-rel", "page-content");
                    propList.Insert("style:horizontal-pos", "from-left");
                    propList.Insert("svg:x", (double)((double)horizontalOffset/(double)WPX_NUM_WPUS_PER_INCH)
                                    + m_ps.m_leftMarginByPageMarginChange + m_ps.m_sectionMarginLeft);
                    break;
                case 0x01:
                    propList.Insert("style:horizontal-rel", "page-end-margin");
                    propList.Insert("style:horizontal-pos", "from-left");
                    propList.Insert("svg:x", (double)((double)horizontalOffset/(double)WPX_NUM_WPUS_PER_INCH)
                                    - (double)((double)width/(double)WPX_NUM_WPUS_PER_INCH)
                                    - m_ps.m_rightMarginByPageMarginChange - m_ps.m_sectionMarginRight);
                    break;
                case 0x02:
                    propList.Insert("style:horizontal-rel", "page-content");
                    propList.Insert("style:horizontal-pos", "center");
                    break;
                case 0x03:
                    break;
                default:
                    break;
                }
                break;
            default:
                break;
            }
            break;
        case 0x02:
            propList.Insert("text:anchor-type", "as-char");
            break;
        default:
            break;
        }

        switch (horizontalPositioningFlags & 0x03)
        {
        case 0x00:
            propList.Insert("style:horizontal-rel", "page");
            if (horizontalOffset != 0)
                propList.Insert("style:horizontal-pos", "from-left");
            else
                propList.Insert("style:horizontal-pos", "left");
            break;
        case 0x01:
        case 0x02:
            switch ((horizontalPositioningFlags & 0x1C) >> 2)
            {
            case 0x00:
                propList.Insert("style:horizontal-rel", "page-content");
                propList.Insert("style:horizontal-pos", "from-left");
                propList.Insert("svg:x", (double)((double)horizontalOffset/(double)WPX_NUM_WPUS_PER_INCH)
                                + m_ps.m_leftMarginByPageMarginChange + m_ps.m_sectionMarginLeft);
                break;
            case 0x01:
                propList.Insert("style:horizontal-rel", "page-end-margin");
                propList.Insert("style:horizontal-pos", "from-left");
                propList.Insert("svg:x", (double)((double)horizontalOffset/(double)WPX_NUM_WPUS_PER_INCH)
                                - (double)((double)width/(double)WPX_NUM_WPUS_PER_INCH)
                                - m_ps.m_rightMarginByPageMarginChange - m_ps.m_sectionMarginRight);
                break;
            case 0x02:
                propList.Insert("style:horizontal-rel", "page-content");
                propList.Insert("style:horizontal-pos", "center");
                break;
            case 0x03:
                break;
            default:
                break;
            }
            break;
        default:
            break;
        }

        if (verticalOffset != 0)
            propList.Insert("svg:y", (double)((double)verticalOffset/(double)WPX_NUM_WPUS_PER_INCH));

        switch (verticalPositioningFlags & 0x03)
        {
        case 0x00:
            propList.Insert("style:vertical-rel", "page");
            propList.Insert("style:vertical-pos", "from-top");


            propList.Insert("svg:y", (double)(((double)verticalOffset/(double)WPX_NUM_WPUS_PER_INCH) - m_ps.m_pageMarginTop));
            break;
        case 0x01:
            if ((generalPositioningFlags & 0x03) == 0x00)
                propList.Insert("style:vertical-rel", "page-content");
            else if ((generalPositioningFlags & 0x03) == 0x01)
                propList.Insert("style:vertical-rel", "paragraph");
            else if ((generalPositioningFlags & 0x03) == 0x02)
                propList.Insert("style:vertical-rel", "baseline");
            switch ((verticalPositioningFlags & 0x1C) >> 2)
            {
            case 0x00:
            case 0x03:
                propList.Insert("style:vertical-pos", "from-top");
                break;
            case 0x01:
                propList.Insert("style:vertical-pos", "bottom");
                break;
            case 0x02:
                propList.Insert("style:vertical-pos", "middle");
                break;
            default:
                break;
            }
            break;
        default:
            break;
        }



        m_documentInterface.OpenFrame(propList);
        m_parseState.m_isFrameOpened = true;
    }
    public void boxOff()
    {
        if (!isUndoOn())
        {
            if (m_parseState.m_isFrameOpened)
            {
                m_documentInterface.CloseFrame();
                m_parseState.m_isFrameOpened = false;
            }
            if (m_parseState.m_isLinkOpened)
            {
                m_documentInterface.CloseLink();
                m_parseState.m_isLinkOpened = false;
            }
        }
    }
    public void insertGraphicsData(ushort packetId)
    {
        if (isUndoOn() || !m_parseState.m_isFrameOpened)
            return;

        if (this.getPrefixDataPacket(packetId) is WP6GraphicsCachedFileDataPacket gcfdPacket)
        {
            RvngPropertyList propList = new();
            propList.Insert("librevenge:mime-type", "image/x-wpg");
            if (gcfdPacket.getBinaryObject() != null)
            {
                propList.Insert("office:binary-data", gcfdPacket.getBinaryObject());
                m_documentInterface.InsertBinaryObject(propList);
            }
        }
    }
    public void insertTextBox(WP6SubDocument subDocument)
    {
        if (!isUndoOn() && subDocument != null && m_parseState.m_isFrameOpened)
        {
            RvngPropertyList propList = new();
            m_documentInterface.OpenTextBox(propList);



            handleSubDocument(subDocument, WpxSubDocumentType.TextBox, m_parseState.m_tableList, m_parseState.m_nextTableIndice);

            m_documentInterface.CloseTextBox();
        }
    }
    public void commentAnnotation(ushort textPID)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened)
                _openParagraph();
            else
            {
                _flushText();
                _closeSpan();
            }

            RvngPropertyList propList = new();
            m_documentInterface.OpenComment(propList);

            m_ps.m_isNote = true;

            handleSubDocument(((textPID != 0 && getPrefixDataPacket(textPID) != null) ? getPrefixDataPacket(textPID).getSubDocument() : null),
                              WpxSubDocumentType.CommentAnnotation, m_parseState.m_tableList, m_parseState.m_nextTableIndice);

            m_ps.m_isNote = false;

            m_documentInterface.CloseComment();
        }
    }
    internal override void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType subDocumentType, WpxTableList tableList, uint nextTableIndice = 0)
    {
        var oldParseState = m_parseState;

        m_parseState = new WP6ContentParsingState(tableList, nextTableIndice);
        m_parseState.m_numNestedNotes = oldParseState.m_numNestedNotes;

        if (subDocumentType == WpxSubDocumentType.HeaderFooter)
        {


            marginChange(WP6_COLUMN_GROUP_LEFT_MARGIN_SET, WPX_NUM_WPUS_PER_INCH);
            marginChange(WP6_COLUMN_GROUP_RIGHT_MARGIN_SET, WPX_NUM_WPUS_PER_INCH);
        }

        if (subDocument != null)
            ((WP6SubDocument)subDocument).parse(this);
        else
            _openSpan();


        if (m_ps.m_isTableOpened)
            _closeTable();
        if (m_ps.m_isParagraphOpened)
            _closeParagraph();
        if (m_ps.m_isListElementOpened)
            _closeListElement();

        m_ps.m_currentListLevel = 0;
        _changeList();



        if (subDocumentType != WpxSubDocumentType.HeaderFooter)
            oldParseState.m_nextTableIndice = m_parseState.m_nextTableIndice;
        oldParseState.m_numNestedNotes = m_parseState.m_numNestedNotes;


        m_parseState = oldParseState;
        m_parseState.m_noteTextPID = 0;
    }
    internal void _paragraphNumberOn(ushort outlineHash, byte level)
    {
        m_parseState.m_styleStateSequence.setCurrentState(BEGIN_NUMBERING_BEFORE_DISPLAY_REFERENCING);
        m_parseState.m_putativeListElementHasParagraphNumber = true;
        m_parseState.m_currentOutlineHash = outlineHash;
        m_ps.m_currentListLevel = level;
    }
    internal override void _flushText()
    {
        if (m_ps.m_isListElementOpened || m_ps.m_isNote)
        {
            m_parseState.m_textBeforeNumber = "";
            m_parseState.m_textBeforeDisplayReference = "";
            m_parseState.m_numberText = "";
            m_parseState.m_textAfterDisplayReference = "";
            m_parseState.m_textAfterNumber = "";
            m_parseState.m_numListExtraTabs = 0;
        }

        if (m_parseState.m_textBeforeNumber.Length != 0)
        {
            _insertText(m_parseState.m_textBeforeNumber);
            m_parseState.m_textBeforeNumber = "";
        }

        if (m_parseState.m_textBeforeDisplayReference.Length != 0)
        {
            _insertText(m_parseState.m_textBeforeDisplayReference);
            m_parseState.m_textBeforeDisplayReference = "";
        }

        if (m_parseState.m_numberText.Length != 0)
        {
            _insertText(m_parseState.m_numberText);
            m_parseState.m_numberText = "";
        }

        if (m_parseState.m_textAfterDisplayReference.Length != 0)
        {
            _insertText(m_parseState.m_textAfterDisplayReference);
            m_parseState.m_textAfterDisplayReference = "";
        }

        if (m_parseState.m_textAfterNumber.Length != 0)
        {
            _insertText(m_parseState.m_textAfterNumber);
            m_parseState.m_textAfterNumber = "";
        }

        if (m_parseState.m_numListExtraTabs > 0)
        {
            for (; m_parseState.m_numListExtraTabs > 0; m_parseState.m_numListExtraTabs--)
                m_documentInterface.InsertTab();
            m_parseState.m_numListExtraTabs = 0;
        }

        if (m_parseState.m_bodyText.Length != 0)
        {
            _insertText(m_parseState.m_bodyText);
            m_parseState.m_bodyText = "";
        }


        m_parseState.m_isListReference = false;
    }
    internal void _handleListChange(ushort outlineHash)
    {
        if (!m_ps.m_isSectionOpened && !m_ps.m_inSubDocument && !m_ps.m_isTableOpened)
            _openSection();
        if (!m_outlineDefineHash.TryGetValue(outlineHash, out var outlineDefinition))
            m_outlineDefineHash[outlineHash] = outlineDefinition = new WP6OutlineDefinition();

        uint oldListLevel;
        if (m_parseState.m_listLevelStack.Count == 0)
            oldListLevel = 0;
        else
            oldListLevel = m_parseState.m_listLevelStack.Peek();

        if (m_ps.m_currentListLevel > oldListLevel)
        {
            RvngPropertyList propList = new();
            propList.Insert("librevenge:list-id", m_parseState.m_currentOutlineHash);
            propList.Insert("librevenge:level", m_ps.m_currentListLevel);
            propList.Insert("text:min-label-width", m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent - m_ps.m_listReferencePosition);
            propList.Insert("text:space-before", m_ps.m_listReferencePosition - m_ps.m_listBeginPosition);

            if (m_parseState.m_putativeListElementHasDisplayReferenceNumber)
            {
                WpxNumberingType listType = Wpx.ExtractNumberingTypeFromBuf(m_parseState.m_numberText,
                                                                            outlineDefinition.getListType((m_ps.m_currentListLevel-1)));
                int number = Wpx.ExtractDisplayReferenceNumberFromBuf(m_parseState.m_numberText, listType);

                propList.Insert("style:num-prefix", m_parseState.m_textBeforeDisplayReference);
                propList.Insert("style:num-format", Wpx.NumberingTypeToString(listType));
                propList.Insert("style:num-suffix", m_parseState.m_textAfterDisplayReference);
                propList.Insert("text:start-value", number);
            }
            else
                propList.Insert("text:bullet-char", m_parseState.m_textBeforeDisplayReference);
            m_listDefinitions[m_ps.m_currentListLevel] = propList;

            for (uint i=(oldListLevel+1); i<=m_ps.m_currentListLevel; i++)
            {
                m_parseState.m_listLevelStack.Push(i);



                RvngPropertyList propList2 = m_listDefinitions[m_ps.m_currentListLevel].Clone();
                propList2.Insert("librevenge:list-id", m_parseState.m_currentOutlineHash);

                if (m_parseState.m_putativeListElementHasDisplayReferenceNumber)
                {
                    m_documentInterface.OpenOrderedListLevel(propList2);
                    m_parseState.m_listTypeStack.Push(ORDERED);
                }
                else
                {
                    m_documentInterface.OpenUnorderedListLevel(propList2);
                    m_parseState.m_listTypeStack.Push(UNORDERED);
                }
            }
        }
        else if (m_ps.m_currentListLevel < oldListLevel)
        {
            while (m_parseState.m_listLevelStack.Count != 0 && m_parseState.m_listTypeStack.Count != 0
                    && m_parseState.m_listLevelStack.Peek() > m_ps.m_currentListLevel)
            {

                m_parseState.m_listLevelStack.Pop();

                WP6ListType tmpListType = m_parseState.m_listTypeStack.Peek();
                m_parseState.m_listTypeStack.Pop();






                if (tmpListType == UNORDERED)
                    m_documentInterface.CloseUnorderedListLevel();
                else
                    m_documentInterface.CloseOrderedListLevel();
            }
        }
    }
    internal override void _changeList()
    {
        if (m_ps.m_isParagraphOpened)
            _closeParagraph();
        if (m_ps.m_isListElementOpened)
            _closeListElement();
        _handleListChange(m_parseState.m_currentOutlineHash);
    }
    public void undoChange(byte undoType, ushort _unnamed1)
    {
        if (undoType == WP6_UNDO_GROUP_INVALID_TEXT_START)
            setUndoOn(true);
        else if (undoType == WP6_UNDO_GROUP_INVALID_TEXT_END)
            setUndoOn(false);
    }
}

