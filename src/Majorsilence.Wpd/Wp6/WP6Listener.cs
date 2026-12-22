// Ported from libwpd (src/lib/WP6Listener.h, WP6Listener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal interface WP6Listener
{
    void startDocument();
    void startSubDocument();
    void setDate(ushort type, ushort year, byte month, byte day, byte hour, byte minute, byte second, byte dayOfWeek, byte timeZone, byte unused);
    void setExtendedInformation(ushort type, string data);
    void setAlignmentCharacter(uint character);
    void setLeaderCharacter(uint character, byte numSpaces);
    void defineTabStops(bool isRelative, List<WpxTabStop> tabStops, List<bool> usePreWP9LeaderMethods);
    void insertCharacter(uint character);
    void insertTab(byte tabType, double tabPosition);
    void handleLineBreak();
    void insertEOL();
    void insertBreak(byte breakType);
    void lineSpacingChange(double lineSpacing);
    void justificationChange(byte justification);
    void characterColorChange(byte red, byte green, byte blue);
    void characterShadingChange(byte shading);
    void highlightChange(bool isOn, RgbsColor color);
    void fontChange(ushort matchedFontPointSize, ushort fontPID, string fontName);
    void attributeChange(bool isOn, byte attribute);
    void spacingAfterParagraphChange(double spacingRelative, double spacingAbsolute);
    void pageMarginChange(byte side, ushort margin);
    void pageFormChange(ushort length, ushort width, WpxFormOrientation orientation);
    void pageNumberingChange(WpxPageNumberPosition pageNumberPosition, ushort pageNumberFontPointSize, ushort pageNumberFontPID);
    void marginChange(byte side, ushort margin);
    void paragraphMarginChange(byte side, short margin);
    void indentFirstLineChange(short offset);
    void columnChange(WpxTextColumnType columnType, byte numColumns, List<double> columnWidth, List<bool> isFixedWidth);
    void updateOutlineDefinition(ushort outlineHash, byte[] numberingMethods, byte tabBehaviourFlag);
    void paragraphNumberOn(ushort outlineHash, byte level, byte flag);
    void paragraphNumberOff();
    void displayNumberReferenceGroupOn(byte subGroup, byte level);
    void displayNumberReferenceGroupOff(byte subGroup);
    void styleGroupOn(byte subGroup);
    void styleGroupOff(byte subGroup);
    void globalOn(byte systemStyle);
    void globalOff();
    void noteOn(ushort textPID);
    void noteOff(WpxNoteType noteType);
    void headerFooterGroup(byte headerFooterType, byte occurrenceBits, ushort textPID);
    void suppressPageCharacteristics(byte suppressCode);
    void setPageNumber(ushort pageNumber);
    void setPageNumberingType(WpxNumberingType pageNumberingType);
    void endDocument();
    void endSubDocument();
    void defineTable(byte position, ushort leftOffset);
    void addTableColumnDefinition(uint width, uint leftGutter, uint rightGutter, uint attributes, byte alignment);
    void startTable();
    void insertRow(ushort rowHeight, bool isMinimumHeight, bool isHeaderRow);
    void insertCell(byte colSpan, byte rowSpan, byte borderBits, RgbsColor cellFgColor, RgbsColor cellBgColor, RgbsColor cellBorderColor, WpxVerticalAlignment cellVerticalAlignment, bool useCellAttributes, uint cellAttributes);
    void endTable();
    void undoChange(byte undoType, ushort undoLevel);
    void boxOn(byte anchoringType, byte generalPositioningFlags, byte horizontalPositioningFlags, short horizontalOffset, byte leftColumn, byte rightColumn, byte verticalPositioningFlags, short verticalOffset, byte widthFlags, ushort width, byte heightFlags, ushort height, byte boxContentType, ushort nativeWidth, ushort nativeHeight, string linkTarget);
    void boxOff();
    void insertGraphicsData(ushort packetId);
    void insertTextBox(WP6SubDocument subDocument);
    void commentAnnotation(ushort textPID);

    void setPrefixData(WP6PrefixData prefixData);
    WP6PrefixDataPacket getPrefixDataPacket(int prefixID);
    string getFontNameForPID(int prefixID);
}
