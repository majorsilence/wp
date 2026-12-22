// Ported from libwpg (src/lib/WPGTextDataHandler.cpp), https://sourceforge.net/p/libwpg/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2005-2007 Fridrich Strba (fridrich.strba@bluewin.ch)

using System.Text;
using Majorsilence.Wpd.Revenge;

namespace Majorsilence.Wpg;

/// <summary>Passes the text inside a WPG image, a WordPerfect sub-document, on to the drawing.</summary>
internal sealed class TextHandler(IRvngDrawingInterface painter) : IRvngTextInterface
{
    public void OpenParagraph(RvngPropertyList props) => painter.OpenParagraph(props);
    public void CloseParagraph() => painter.CloseParagraph();
    public void OpenSpan(RvngPropertyList props) => painter.OpenSpan(props);
    public void CloseSpan() => painter.CloseSpan();
    public void InsertTab() => painter.InsertTab();
    public void InsertSpace() => painter.InsertSpace();
    public void InsertLineBreak() => painter.InsertLineBreak();
    public void OpenListElement(RvngPropertyList props) => painter.OpenListElement(props);
    public void CloseListElement() => painter.CloseListElement();

    public void InsertText(string text)
    {
        if (text.Length == 0)
        {
            painter.InsertText(text);
            return;
        }

        // Runs of spaces become InsertSpace calls after the first space.
        var run = new StringBuilder();
        var spaces = 0;
        foreach (var c in text)
        {
            spaces = c == ' ' ? spaces + 1 : 0;
            if (spaces > 1)
            {
                Emit(run);
                painter.InsertSpace();
            }
            else run.Append(c);
        }

        Emit(run);
    }

    // Tabs and line breaks become their own calls.
    private void Emit(StringBuilder run)
    {
        var parts = run.ToString();
        run.Clear();
        var start = 0;
        for (var i = 0; i <= parts.Length; i++)
        {
            if (i < parts.Length && parts[i] is not ('\t' or '\n')) continue;
            if (i > start) painter.InsertText(parts[start..i]);
            if (i < parts.Length)
            {
                if (parts[i] == '\t') painter.InsertTab();
                else painter.InsertLineBreak();
            }

            start = i + 1;
        }
    }

    public void SetDocumentMetaData(RvngPropertyList props) { }
    public void StartDocument(RvngPropertyList props) { }
    public void EndDocument() { }
    public void DefinePageStyle(RvngPropertyList props) { }
    public void DefineEmbeddedFont(RvngPropertyList props) { }
    public void OpenPageSpan(RvngPropertyList props) { }
    public void ClosePageSpan() { }
    public void OpenHeader(RvngPropertyList props) { }
    public void CloseHeader() { }
    public void OpenFooter(RvngPropertyList props) { }
    public void CloseFooter() { }
    public void DefineParagraphStyle(RvngPropertyList props) { }
    public void DefineCharacterStyle(RvngPropertyList props) { }
    public void OpenLink(RvngPropertyList props) { }
    public void CloseLink() { }
    public void DefineSectionStyle(RvngPropertyList props) { }
    public void OpenSection(RvngPropertyList props) { }
    public void CloseSection() { }
    public void InsertField(RvngPropertyList props) { }
    public void OpenOrderedListLevel(RvngPropertyList props) { }
    public void OpenUnorderedListLevel(RvngPropertyList props) { }
    public void CloseOrderedListLevel() { }
    public void CloseUnorderedListLevel() { }
    public void OpenFootnote(RvngPropertyList props) { }
    public void CloseFootnote() { }
    public void OpenEndnote(RvngPropertyList props) { }
    public void CloseEndnote() { }
    public void OpenComment(RvngPropertyList props) { }
    public void CloseComment() { }
    public void OpenTextBox(RvngPropertyList props) { }
    public void CloseTextBox() { }
    public void OpenTable(RvngPropertyList props) { }
    public void OpenTableRow(RvngPropertyList props) { }
    public void CloseTableRow() { }
    public void OpenTableCell(RvngPropertyList props) { }
    public void CloseTableCell() { }
    public void InsertCoveredTableCell(RvngPropertyList props) { }
    public void CloseTable() { }
    public void OpenFrame(RvngPropertyList props) { }
    public void CloseFrame() { }
    public void InsertBinaryObject(RvngPropertyList props) { }
    public void InsertEquation(RvngPropertyList props) { }
    public void OpenGroup(RvngPropertyList props) { }
    public void CloseGroup() { }
    public void DefineGraphicStyle(RvngPropertyList props) { }
    public void DrawRectangle(RvngPropertyList props) { }
    public void DrawEllipse(RvngPropertyList props) { }
    public void DrawPolygon(RvngPropertyList props) { }
    public void DrawPolyline(RvngPropertyList props) { }
    public void DrawPath(RvngPropertyList props) { }
    public void DrawConnector(RvngPropertyList props) { }
}
