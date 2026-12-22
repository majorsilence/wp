// Ported from libwpd (src/lib/WP1Listener.h, WP1Listener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2006 Fridrich Strba (fridrich.strba@bluewin.ch)

#nullable disable
#pragma warning disable
using Majorsilence.Wpd.Revenge;

namespace Majorsilence.Wpd;

internal interface WP1Listener
{
    void startDocument();
    void startSubDocument();
    void insertCharacter(uint character);
    void insertExtendedCharacter(byte extendedCharacter);
    void insertTab();
    void insertBreak(byte breakType);
    void insertEOL();
    void insertNote(WpxNoteType noteType, WP1SubDocument subDocument);
    void attributeChange(bool isOn, byte attribute);
    void fontPointSize(byte pointSize);
    void fontId(ushort id);
    void marginReset(ushort leftMargin, ushort rightMargin);
    void topMarginSet(ushort topMargin);
    void bottomMarginSet(ushort bottomMargin);
    void leftIndent(ushort leftMarginOffset);
    void leftRightIndent(ushort leftRightMarginOffset);
    void leftMarginRelease(ushort release);
    void setTabs(List<WpxTabStop> tabStops);
    void headerFooterGroup(byte headerFooterDefinition, WP1SubDocument subDocument);
    void suppressPageCharacteristics(byte suppressCode);
    void justificationChange(byte justification);
    void lineSpacingChange(byte spacing);
    void flushRightOn();
    void flushRightOff();
    void centerOn();
    void centerOff();
    void endDocument();
    void endSubDocument();
    void insertPicture(ushort width, ushort height, RvngBinaryData binaryData);
}
