// Ported from libwpd (src/lib/WP5Listener.h, WP5Listener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2007 Fridrich Strba (fridrich.strba@bluewin.ch)

#nullable disable
#pragma warning disable
using Majorsilence.Wpd.Revenge;

namespace Majorsilence.Wpd;

internal interface WP5Listener
{
    void startDocument();
    void startSubDocument();
    void setFont(string fontName, double fontSize);
    void setTabs(List<WpxTabStop> tabStops, ushort tabOffset);
    void insertCharacter(uint character);
    void insertTab(byte tabType, double tabPosition);
    void insertIndent(byte indentType, double indentPosition);
    void insertEOL();
    void insertPageNumber();

    // Additions to libwpd, for what only an IWpdExtrasSink hears of.
    void equation(string source) { }
    void contentsMark(bool start, int level) { }
    void insertBreak(byte breakType);
    void lineSpacingChange(double lineSpacing);
    void justificationChange(byte justification);
    void characterColorChange(byte red, byte green, byte blue);
    void attributeChange(bool isOn, byte attribute);
    void pageMarginChange(byte side, ushort margin);
    void pageFormChange(ushort length, ushort width, WpxFormOrientation orientation);
    void marginChange(byte side, ushort margin);
    void endDocument();
    void endSubDocument();
    void defineTable(byte position, ushort leftOffset);
    void addTableColumnDefinition(uint width, uint leftGutter, uint rightGutter, uint attributes, byte alignment);
    void startTable();
    void insertRow(ushort rowHeight, bool isMinimumHeight, bool isHeaderRow);
    void insertCell(byte colSpan, byte rowSpan, byte borderBits, RgbsColor cellFgColor, RgbsColor cellBgColor, RgbsColor cellBorderColor, WpxVerticalAlignment cellVerticalAlignment, bool useCellAttributes, uint cellAttributes);
    void endTable();
    void insertNoteReference(string noteReference);
    void insertNote(WpxNoteType noteType, WP5SubDocument subDocument);
    void headerFooterGroup(byte headerFooterType, byte occurrenceBits, WP5SubDocument subDocument);
    void suppressPageCharacteristics(byte suppressCode);
    void boxOn(byte positionAndType, byte alignment, ushort width, ushort height, ushort x, ushort y);
    void boxOff();
    void insertGraphicsData(RvngBinaryData data);

    void setPrefixData(WP5PrefixData prefixData);
    WP5GeneralPacketData getGeneralPacketData(int type);
}
