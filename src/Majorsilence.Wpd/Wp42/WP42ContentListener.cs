// Ported from libwpd (src/lib/WP42ContentListener.h, WP42ContentListener.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP42ContentParsingState
{
    internal string m_textBuffer = "";
    internal WP42ContentParsingState()
    {

    }
}

internal class WP42ContentListener : WpxContentListener, WP42Listener
{
    internal WP42ContentParsingState m_parseState;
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
    public void suppressPageCharacteristics(byte _unnamed0)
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
    internal WP42ContentListener(List<WpxPageSpan> pageList, IRvngTextInterface documentInterface) : base(pageList, documentInterface)
    {
        m_parseState = new WP42ContentParsingState();
        m_ps.m_fontName = "Courier";
        m_ps.m_fontSize = 12.0;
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
    public void insertTab(byte _unnamed0, double _unnamed1)
    {
        if (!isUndoOn())
        {
            if (!m_ps.m_isSpanOpened)
                _openSpan();
            else
                _flushText();

            m_documentInterface.InsertTab();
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
    public void attributeChange(bool isOn, byte attribute)
    {
        _closeSpan();

        uint textAttributeBit = 0;


        switch (attribute)
        {

        case WP42_ATTRIBUTE_ITALICS:
            textAttributeBit = WPX_ITALICS_BIT;
            break;
        case WP42_ATTRIBUTE_SHADOW:
            textAttributeBit = WPX_SHADOW_BIT;
            break;
        case WP42_ATTRIBUTE_REDLINE:
            textAttributeBit = WPX_REDLINE_BIT;
            break;

        case WP42_ATTRIBUTE_BOLD:
            textAttributeBit = WPX_BOLD_BIT;
            break;
        case WP42_ATTRIBUTE_STRIKE_OUT:
            textAttributeBit = WPX_STRIKEOUT_BIT;
            break;
        case WP42_ATTRIBUTE_UNDERLINE:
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
    public void marginReset(byte _unnamed0, byte _unnamed1)
    {

    }
    public void headerFooterGroup(byte _unnamed0, WP42SubDocument _unnamed1)
    {

    }
    internal override void _handleSubDocument(WpxSubDocument subDocument, WpxSubDocumentType _unnamed1, WpxTableList _unnamed2, uint _unnamed3 = 0)
    {
        var oldParseState = m_parseState;
        m_parseState = new WP42ContentParsingState();

        if (subDocument != null)
        {
            ((WP42SubDocument)subDocument).parse(this);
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

