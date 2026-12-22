// Ported from libwpd (src/lib/WP1ContentListener.h, WP1ContentListener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2003-2004 Marc Maurer (uwog@uwog.net)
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


internal class WP1ContentParsingState
{
    internal string m_textBuffer = "";
    internal int m_numDeferredTabs;
    internal int m_footNoteNumber;
    internal int m_endNoteNumber;
    internal WP1ContentParsingState()
    {
        m_numDeferredTabs = 0;
        m_footNoteNumber = 0;
        m_endNoteNumber = 0;

    }
}

internal class WP1ContentListener : WpxContentListener, WP1Listener
{
    internal WP1ContentParsingState m_parseState;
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
    public void topMarginSet(ushort _unnamed0)
    {

    }
    public void bottomMarginSet(ushort _unnamed0)
    {

    }
    public void suppressPageCharacteristics(byte _unnamed0)
    {

    }
    public void lineSpacingChange(byte spacing)
    {
        base.lineSpacingChange((double)((double)spacing/2.0));
    }
    public void flushRightOff()
    {

    }
    public void centerOff()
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
    internal override void _changeList()
    {

    }
    internal WP1ContentListener(List<WpxPageSpan> pageList, IRvngTextInterface documentInterface) : base(pageList, documentInterface)
    {
        m_parseState = new WP1ContentParsingState();
        m_ps.m_fontName = "Geneva";
        m_ps.m_fontSize = 12.0;
    }
    public void insertCharacter(uint character)
    {
        if (!isUndoOn())
        {
            uint tmpCharacter = _mapNonUnicodeCharacter(character);

            if (!m_ps.m_isSpanOpened)
                _openSpan();
            for (; m_parseState.m_numDeferredTabs > 0; m_parseState.m_numDeferredTabs--)
            {
                m_documentInterface.InsertTab();
            }
            Wpx.AppendUcs4(ref m_parseState.m_textBuffer, tmpCharacter);
        }
    }
    public void insertExtendedCharacter(byte extendedCharacter)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isSpanOpened)
                _openSpan();
            for (; m_parseState.m_numDeferredTabs > 0; m_parseState.m_numDeferredTabs--)
            {
                m_documentInterface.InsertTab();
            }
            if (extendedCharacter <= 0x20)
                Wpx.AppendUcs4(ref m_parseState.m_textBuffer, (uint)0x20);
            else
                Wpx.AppendUcs4(ref m_parseState.m_textBuffer, (uint)(_mapNonUnicodeCharacter(WpdCharMaps.MacRoman(extendedCharacter - 0x20))));
        }
    }
    public void insertTab()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened)
                m_parseState.m_numDeferredTabs++;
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
    public void insertEOL()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
                _openSpan();
            for (; m_parseState.m_numDeferredTabs > 0; m_parseState.m_numDeferredTabs--)
            {
                m_documentInterface.InsertTab();
            }

            if (m_ps.m_isParagraphOpened)
                _closeParagraph();
            if (m_ps.m_isListElementOpened)
                _closeListElement();
        }
    }
    public void insertNote(WpxNoteType noteType, WP1SubDocument subDocument)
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

            RvngPropertyList propList = new();

            if (noteType == WpxNoteType.Footnote)
            {
                propList.Insert("librevenge:number", ++(m_parseState.m_footNoteNumber));
                m_documentInterface.OpenFootnote(propList);
            }
            else
            {
                propList.Insert("librevenge:number", ++(m_parseState.m_endNoteNumber));
                m_documentInterface.OpenEndnote(propList);
            }

            WpxTableList tableList = new();
            handleSubDocument(subDocument, WpxSubDocumentType.Note, tableList, 0);

            if (noteType == WpxNoteType.Footnote)
                m_documentInterface.CloseFootnote();
            else
                m_documentInterface.CloseEndnote();
            m_ps.m_isNote = false;
        }
    }
    public void attributeChange(bool isOn, byte attribute)
    {
        _closeSpan();

        uint textAttributeBit = 0;

        switch (attribute)
        {
        case WP1_ATTRIBUTE_SUBSCRIPT:
            textAttributeBit = WPX_SUBSCRIPT_BIT;
            break;
        case WP1_ATTRIBUTE_SUPERSCRIPT:
            textAttributeBit = WPX_SUPERSCRIPT_BIT;
            break;
        case WP1_ATTRIBUTE_OUTLINE:
            textAttributeBit = WPX_OUTLINE_BIT;
            break;
        case WP1_ATTRIBUTE_ITALICS:
            textAttributeBit = WPX_ITALICS_BIT;
            break;
        case WP1_ATTRIBUTE_SHADOW:
            textAttributeBit = WPX_SHADOW_BIT;
            break;
        case WP1_ATTRIBUTE_REDLINE:
            textAttributeBit = WPX_REDLINE_BIT;
            break;
        case WP1_ATTRIBUTE_BOLD:
            textAttributeBit = WPX_BOLD_BIT;
            break;
        case WP1_ATTRIBUTE_STRIKE_OUT:
            textAttributeBit = WPX_STRIKEOUT_BIT;
            break;
        case WP1_ATTRIBUTE_UNDERLINE:
            textAttributeBit = WPX_UNDERLINE_BIT;
            break;
        default:
            break;
        }

        if (isOn)
            m_ps.m_textAttributeBits |= textAttributeBit;
        else
            m_ps.m_textAttributeBits &= ~textAttributeBit;
    }
    public void fontPointSize(byte pointSize)
    {
        if (!isUndoOn())
        {
            _closeSpan();

            m_ps.m_fontSize=(double)(pointSize);
        }
    }
    public void fontId(ushort id)
    {
        if (!isUndoOn())
        {
            _closeSpan();

            switch (id)
            {
            case 0x0002:
            case 0xFF02:
                m_ps.m_fontName = "New York";
                break;
            case 0x0003:
            case 0xFF03:
                m_ps.m_fontName = "Geneva";
                break;
            case 0x0004:
            case 0xFF04:
                m_ps.m_fontName = "Monaco";
                break;
            case 0x0005:
            case 0xFF05:
                m_ps.m_fontName = "Venice";
                break;
            case 0x0006:
            case 0xFF06:
                m_ps.m_fontName = "London";
                break;
            case 0x0007:
            case 0xFF07:
                m_ps.m_fontName = "Athens";
                break;
            case 0x0008:
            case 0xFF08:
                m_ps.m_fontName = "San Francisco";
                break;
            case 0x0009:
            case 0xFF09:
                m_ps.m_fontName = "Toronto";
                break;
            case 0x000B:
            case 0xFF0B:
                m_ps.m_fontName = "Cairo";
                break;
            case 0x000C:
            case 0xFF0C:
                m_ps.m_fontName = "Los Angeles";
                break;
            case 0x000D:
            case 0xFF0D:
                m_ps.m_fontName = "Zapf Dingbats";
                break;
            case 0x0010:
            case 0xFF10:
                m_ps.m_fontName = "Palatino";
                break;
            case 0x0014:
            case 0xFF14:
                m_ps.m_fontName = "Times";
                break;
            case 0x0015:
            case 0xFF15:
                m_ps.m_fontName = "Helvetica";
                break;
            case 0x0016:
            case 0xFF16:
                m_ps.m_fontName = "Courier";
                break;
            case 0x0017:
            case 0xFF17:
                m_ps.m_fontName = "Symbol";
                break;
            case 0x0018:
            case 0xFF18:
                m_ps.m_fontName = "Mobile";
                break;
            case 0x07D2:
                m_ps.m_fontName = "Charcoal";
                break;
            case 0x0B07:
                m_ps.m_fontName = "EngraversGothic BT Regular";
                break;
            case 0x0B48:
                m_ps.m_fontName = "Swiss721 BlkEx BT Black";
                break;
            case 0x0DB0:
                m_ps.m_fontName = "GeoSla703 Lt BT Light Italic";
                break;
            case 0x0DBF:
                m_ps.m_fontName = "Humanst521 Lt BT Light Italic";
                break;
            case 0x0DC0:
                m_ps.m_fontName = "Humanst521 Cn BT Bold";
                break;
            case 0x0EC8:
                m_ps.m_fontName = "Arrus BT Bold";
                break;
            case 0x0EC9:
                m_ps.m_fontName = "Arrus BT Bold Italic";
                break;
            case 0x0ECA:
                m_ps.m_fontName = "Arrus Blk BT Black";
                break;
            case 0x0ECB:
                m_ps.m_fontName = "Arrus Blk BT Black Italic";
                break;
            case 0x0ECC:
                m_ps.m_fontName = "Arrus BT Italic";
                break;
            case 0x0ECD:
                m_ps.m_fontName = "Arrus BT Roman";
                break;
            case 0x0F7C:
                m_ps.m_fontName = "OzHandicraft BT Roman";
                break;
            case 0x12ED:
                m_ps.m_fontName = "BernhardMod BT Italic";
                break;
            case 0x12EE:
                m_ps.m_fontName = "BernhardMod BT Bold";
                break;
            case 0x12EF:
                m_ps.m_fontName = "BernhardMod BT Bold Italic";
                break;
            case 0x3275:
                m_ps.m_fontName = "Ribbon131 Bd BT Bold";
                break;
            case 0x3B98:
                m_ps.m_fontName = "Blackletter686 BT Regular";
                break;
            case 0x3BA2:
                m_ps.m_fontName = "Brush738 BT Regular";
                break;
            case 0x3BCF:
                m_ps.m_fontName = "BernhardMod BT Roman";
                break;
            case 0x3BF4:
                m_ps.m_fontName = "CaslonOpnface BT Regular";
                break;
            case 0x3C86:
                m_ps.m_fontName = "Onyx BT Regular";
                break;
            case 0x3C3F:
                m_ps.m_fontName = "GeoSla703 Lt BT Light";
                break;
            case 0x3C4A:
                m_ps.m_fontName = "Humanst521 Lt BT Light";
                break;
            case 0x3C4C:
                m_ps.m_fontName = "Humanst521 Cn BT Regular";
                break;
            case 0x3FFF:
                m_ps.m_fontName = "Chicago";
                break;
            default:
                m_ps.m_fontName = "Geneva";
                break;
            }
        }
    }
    public void marginReset(ushort leftMargin, ushort rightMargin)
    {
        if (!isUndoOn())
        {
            if (leftMargin != 0)
            {
                var leftMarginInch = (double)((double)leftMargin/72.0);
                m_ps.m_leftMarginByPageMarginChange = leftMarginInch - m_ps.m_pageMarginLeft;
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange
                                              + m_ps.m_leftMarginByTabs;

            }
            if (rightMargin != 0)
            {
                var rightMarginInch = (double)((double)rightMargin/72.0);
                m_ps.m_rightMarginByPageMarginChange = rightMarginInch - m_ps.m_pageMarginRight;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange
                                               + m_ps.m_rightMarginByTabs;
            }
            m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void leftIndent(ushort leftMarginOffset)
    {
        if (!isUndoOn())
        {
            if (m_ps.m_isParagraphOpened)
                insertTab();
            else
            {
                m_parseState.m_numDeferredTabs = 0;
                m_ps.m_leftMarginByTabs += (double)((double)leftMarginOffset / 72.0);
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange
                                              + m_ps.m_leftMarginByTabs;
            }
            m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void leftRightIndent(ushort leftRightMarginOffset)
    {
        if (!isUndoOn())
        {
            if (m_ps.m_isParagraphOpened)
                insertTab();
            else
            {
                m_parseState.m_numDeferredTabs = 0;
                m_ps.m_leftMarginByTabs += (double)((double)leftRightMarginOffset / 72.0);
                m_ps.m_rightMarginByTabs += (double)((double)leftRightMarginOffset / 72.0);
                m_ps.m_paragraphMarginLeft = m_ps.m_leftMarginByPageMarginChange
                                              + m_ps.m_leftMarginByParagraphMarginChange
                                              + m_ps.m_leftMarginByTabs;
                m_ps.m_paragraphMarginRight = m_ps.m_rightMarginByPageMarginChange
                                               + m_ps.m_rightMarginByParagraphMarginChange
                                               + m_ps.m_rightMarginByTabs;
            }
            m_ps.m_listReferencePosition = m_ps.m_paragraphMarginLeft + m_ps.m_paragraphTextIndent;
        }
    }
    public void leftMarginRelease(ushort release)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened)
            {
                if (m_parseState.m_numDeferredTabs == 0)
                {
                    m_ps.m_textIndentByTabs -= (double)((double)release / 72.0);
                    m_ps.m_paragraphTextIndent = m_ps.m_textIndentByParagraphIndentChange
                                                  + m_ps.m_textIndentByTabs;
                }
                else
                    m_parseState.m_numDeferredTabs--;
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
            default:
                m_ps.m_paragraphJustification = WPX_PARAGRAPH_JUSTIFICATION_LEFT;
                break;
            }
        }
    }
    public void headerFooterGroup(byte _unnamed0, WP1SubDocument _unnamed1)
    {

    }
    public void setTabs(List<WpxTabStop> tabStops)
    {
        if (!isUndoOn())
        {
            m_ps.m_isTabPositionRelative = false;
            m_ps.m_tabStops = new(tabStops);   // a copy, as the C++ vector assignment makes
        }
    }
    public void flushRightOn()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                m_parseState.m_numDeferredTabs = 0;
                m_ps.m_tempParagraphJustification = WPX_PARAGRAPH_JUSTIFICATION_RIGHT;
            }
            else
                insertTab();
        }
    }
    public void centerOn()
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isParagraphOpened && !m_ps.m_isListElementOpened)
            {
                m_parseState.m_numDeferredTabs = 0;
                m_ps.m_tempParagraphJustification = WPX_PARAGRAPH_JUSTIFICATION_CENTER;
            }
            else
                insertTab();
        }
    }
    public void insertPicture(ushort width, ushort height, RvngBinaryData binaryData)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isSpanOpened)
                _openSpan();

            RvngPropertyList propList = new();
            propList.Insert("svg:width", (double)((double)width/72.0));
            propList.Insert("svg:height", (double)((double)height/72.0));
            propList.Insert("text:anchor-type", "as-char");
            m_documentInterface.OpenFrame(propList);

            propList.Clear();
            propList.Insert("librevenge:mime-type", "image/pict");
            propList.Insert("office:binary-data", binaryData);
            m_documentInterface.InsertBinaryObject(propList);

            m_documentInterface.CloseFrame();
        }
    }
    internal override void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType _unnamed1, WpxTableList _unnamed2, uint _unnamed3 = 0)
    {
        var oldParseState = m_parseState;
        m_parseState = new WP1ContentParsingState();

        if (subDocument != null)
        {
            ((WP1SubDocument)subDocument).parse(this);
        }
        else
            _openSpan();


        if (m_ps.m_isParagraphOpened)
            _closeParagraph();
        if (m_ps.m_isListElementOpened)
            _closeListElement();

        m_ps.m_currentListLevel = 0;
        _changeList();


        m_parseState = oldParseState;
    }
    internal override void _flushText()
    {
        _insertText(m_parseState.m_textBuffer);
        m_parseState.m_textBuffer = "";
    }
}

