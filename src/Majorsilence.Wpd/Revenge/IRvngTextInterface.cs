// Ported from librevenge (inc/librevenge/RVNGTextInterface.h), https://sourceforge.net/p/libwpd/librevenge
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 William Lachance, 2005 Net Integration Technologies, and other librevenge contributors.

namespace Majorsilence.Wpd.Revenge;

/// <summary>
/// The stream of document events a parser produces. Mirrors <c>RVNGTextInterface</c>; the libwpd parsers call these in
/// document order and a consumer (the raw generator, or the editor's importer) builds whatever it wants from them.
/// </summary>
public interface IRvngTextInterface
{
    /// <summary>Document metadata (author, title...).</summary>
    void SetDocumentMetaData(RvngPropertyList props);
    /// <summary>Start of the document.</summary>
    void StartDocument(RvngPropertyList props);
    /// <summary>End of the document.</summary>
    void EndDocument();
    /// <summary>Defines a page style.</summary>
    void DefinePageStyle(RvngPropertyList props);
    /// <summary>Defines an embedded font.</summary>
    void DefineEmbeddedFont(RvngPropertyList props);
    /// <summary>Opens a run of pages sharing margins, headers and footers.</summary>
    void OpenPageSpan(RvngPropertyList props);
    /// <summary>Closes a page span.</summary>
    void ClosePageSpan();
    /// <summary>Opens a header.</summary>
    void OpenHeader(RvngPropertyList props);
    /// <summary>Closes a header.</summary>
    void CloseHeader();
    /// <summary>Opens a footer.</summary>
    void OpenFooter(RvngPropertyList props);
    /// <summary>Closes a footer.</summary>
    void CloseFooter();
    /// <summary>Defines a paragraph style.</summary>
    void DefineParagraphStyle(RvngPropertyList props);
    /// <summary>Opens a paragraph.</summary>
    void OpenParagraph(RvngPropertyList props);
    /// <summary>Closes a paragraph.</summary>
    void CloseParagraph();
    /// <summary>Defines a character style.</summary>
    void DefineCharacterStyle(RvngPropertyList props);
    /// <summary>Opens a run of text with one set of character properties.</summary>
    void OpenSpan(RvngPropertyList props);
    /// <summary>Closes a span.</summary>
    void CloseSpan();
    /// <summary>Opens a hyperlink.</summary>
    void OpenLink(RvngPropertyList props);
    /// <summary>Closes a hyperlink.</summary>
    void CloseLink();
    /// <summary>Defines a section style.</summary>
    void DefineSectionStyle(RvngPropertyList props);
    /// <summary>Opens a section (columns, margins).</summary>
    void OpenSection(RvngPropertyList props);
    /// <summary>Closes a section.</summary>
    void CloseSection();
    /// <summary>Inserts a tab.</summary>
    void InsertTab();
    /// <summary>Inserts a space that must not collapse.</summary>
    void InsertSpace();
    /// <summary>Inserts text.</summary>
    void InsertText(string text);
    /// <summary>Inserts a line break.</summary>
    void InsertLineBreak();
    /// <summary>Inserts a field (page number, date...).</summary>
    void InsertField(RvngPropertyList props);
    /// <summary>Opens a numbered list level.</summary>
    void OpenOrderedListLevel(RvngPropertyList props);
    /// <summary>Opens a bulleted list level.</summary>
    void OpenUnorderedListLevel(RvngPropertyList props);
    /// <summary>Closes a numbered list level.</summary>
    void CloseOrderedListLevel();
    /// <summary>Closes a bulleted list level.</summary>
    void CloseUnorderedListLevel();
    /// <summary>Opens a list element.</summary>
    void OpenListElement(RvngPropertyList props);
    /// <summary>Closes a list element.</summary>
    void CloseListElement();
    /// <summary>Opens a footnote.</summary>
    void OpenFootnote(RvngPropertyList props);
    /// <summary>Closes a footnote.</summary>
    void CloseFootnote();
    /// <summary>Opens an endnote.</summary>
    void OpenEndnote(RvngPropertyList props);
    /// <summary>Closes an endnote.</summary>
    void CloseEndnote();
    /// <summary>Opens a comment.</summary>
    void OpenComment(RvngPropertyList props);
    /// <summary>Closes a comment.</summary>
    void CloseComment();
    /// <summary>Opens a text box.</summary>
    void OpenTextBox(RvngPropertyList props);
    /// <summary>Closes a text box.</summary>
    void CloseTextBox();
    /// <summary>Opens a table.</summary>
    void OpenTable(RvngPropertyList props);
    /// <summary>Opens a table row.</summary>
    void OpenTableRow(RvngPropertyList props);
    /// <summary>Closes a table row.</summary>
    void CloseTableRow();
    /// <summary>Opens a table cell.</summary>
    void OpenTableCell(RvngPropertyList props);
    /// <summary>Closes a table cell.</summary>
    void CloseTableCell();
    /// <summary>Inserts a cell covered by a joined cell.</summary>
    void InsertCoveredTableCell(RvngPropertyList props);
    /// <summary>Closes a table.</summary>
    void CloseTable();
    /// <summary>Opens a frame (a positioned box).</summary>
    void OpenFrame(RvngPropertyList props);
    /// <summary>Closes a frame.</summary>
    void CloseFrame();
    /// <summary>Inserts an embedded binary object (a picture).</summary>
    void InsertBinaryObject(RvngPropertyList props);
    /// <summary>Inserts an equation.</summary>
    void InsertEquation(RvngPropertyList props);
    /// <summary>Opens a drawing group.</summary>
    void OpenGroup(RvngPropertyList props);
    /// <summary>Closes a drawing group.</summary>
    void CloseGroup();
    /// <summary>Defines a graphic style.</summary>
    void DefineGraphicStyle(RvngPropertyList props);
    /// <summary>Draws a rectangle.</summary>
    void DrawRectangle(RvngPropertyList props);
    /// <summary>Draws an ellipse.</summary>
    void DrawEllipse(RvngPropertyList props);
    /// <summary>Draws a polygon.</summary>
    void DrawPolygon(RvngPropertyList props);
    /// <summary>Draws a polyline.</summary>
    void DrawPolyline(RvngPropertyList props);
    /// <summary>Draws a path.</summary>
    void DrawPath(RvngPropertyList props);
    /// <summary>Draws a connector.</summary>
    void DrawConnector(RvngPropertyList props);
}
