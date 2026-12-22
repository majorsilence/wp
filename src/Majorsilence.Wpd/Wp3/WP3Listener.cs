// Ported from libwpd (src/lib/WP3Listener.h, WP3Listener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2006 Fridrich Strba (fridrich.strba@bluewin.ch)

#nullable disable
#pragma warning disable
using Majorsilence.Wpd.Revenge;

namespace Majorsilence.Wpd;

internal interface WP3Listener
{
    void startDocument();
    void startSubDocument();
    void insertCharacter(uint character);
    void insertTab();
    void insertTab(byte tabType, double tabPosition);
    void insertBreak(byte breakType);
    void insertEOL();
    void lineSpacingChange(double lineSpacing);
    void attributeChange(bool isOn, byte attribute);
    void pageMarginChange(byte side, ushort margin);
    void pageFormChange(ushort length, ushort width, WpxFormOrientation orientation);
    void marginChange(byte side, ushort margin);
    void indentFirstLineChange(double offset);
    void setTabs(bool isRelative, List<WpxTabStop> tabStops);
    void columnChange(WpxTextColumnType columnType, byte numColumns, List<double> columnWidth, List<bool> isFixedWidth);
    void endDocument();
    void endSubDocument();
    void defineTable(byte position, ushort leftOffset);
    void addTableColumnDefinition(uint width, uint leftGutter, uint rightGutter, uint attributes, byte alignment);
    void startTable();
    void closeCell();
    void closeRow();
    void setTableCellSpan(ushort colSpan, ushort rowSpan);
    void setTableCellFillColor(RgbsColor cellFillColor);
    void endTable();
    void undoChange(byte undoType, ushort undoLevel);
    void justificationChange(byte justification);
    void setTextColor(RgbsColor fontColor);
    void setTextFont(string fontName);
    void setFontSize(ushort fontSize);
    void insertPageNumber(string pageNumber);
    void insertNoteReference(string noteReference);
    void insertNote(WpxNoteType noteType, WP3SubDocument subDocument);
    void headerFooterGroup(byte headerFooterType, byte occurrenceBits, WP3SubDocument subDocument);
    void suppressPage(ushort suppressCode);
    void backTab();
    void leftIndent();
    void leftIndent(double offset);
    void leftRightIndent();
    void leftRightIndent(double offset);
    void insertPicture(double height, double width, double verticalOffset, double horizontalOffset, byte leftColumn, byte rightColumn, ushort figureFlags, RvngBinaryData binaryData);
    void insertTextBox(double height, double width, double verticalOffset, double horizontalOffset, byte leftColumn, byte rightColumn, ushort figureFlags, WP3SubDocument subDocument, WP3SubDocument caption);
    void insertWP51Table(double height, double width, double verticalOffset, double horizontalOffset, byte leftColumn, byte rightColumn, ushort figureFlags, WP3SubDocument subDocument, WP3SubDocument caption);

    void setResourceFork(WP3ResourceFork resourceFork);
    WP3ResourceFork getResourceFork();
}
