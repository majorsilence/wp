// Ported from librevenge (src/lib/RVNGRawDrawingGenerator.cpp), https://sourceforge.net/p/libwpd/librevenge
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 William Lachance, 2005 Net Integration Technologies, and other librevenge contributors.

using Majorsilence.Wpd.Revenge;

namespace Majorsilence.Wpg;

/// <summary>Writes the calls it receives as text, as librevenge's raw drawing generator does (used to check the port).</summary>
public sealed class RvngRawDrawingGenerator(TextWriter output) : IRvngDrawingInterface
{
    private int indent;

    private void Line(string text) => output.Write(new string(' ', 2 * Math.Max(0, indent)) + text + "\n");

    private void Enter(string text)
    {
        Line(text);
        indent++;
    }

    private void Leave(string text)
    {
        indent--;
        Line(text);
    }

    /// <inheritdoc/>
    public void StartDocument(RvngPropertyList props) => Enter($"startDocument({props.GetPropString()})");
    /// <inheritdoc/>
    public void EndDocument() => Leave("endDocument");
    /// <inheritdoc/>
    public void StartPage(RvngPropertyList props) => Enter($"startPage({props.GetPropString()})");
    /// <inheritdoc/>
    public void EndPage() => Leave("endPage");
    /// <inheritdoc/>
    public void StartLayer(RvngPropertyList props) => Enter($"startLayer ({props.GetPropString()})");
    /// <inheritdoc/>
    public void EndLayer() => Leave("endLayer");
    /// <inheritdoc/>
    public void OpenGroup(RvngPropertyList props) => Enter($"openGroup({props.GetPropString()})");
    /// <inheritdoc/>
    public void CloseGroup() => Leave("closeGroup");
    /// <inheritdoc/>
    public void SetStyle(RvngPropertyList props) => Line($"setStyle({props.GetPropString()})");
    /// <inheritdoc/>
    public void DrawRectangle(RvngPropertyList props) => Line($"drawRectangle ({props.GetPropString()})");
    /// <inheritdoc/>
    public void DrawEllipse(RvngPropertyList props) => Line($"drawEllipse ({props.GetPropString()})");
    /// <inheritdoc/>
    public void DrawPolyline(RvngPropertyList props) => Line($"drawPolyline ({props.GetPropString()})");
    /// <inheritdoc/>
    public void DrawPolygon(RvngPropertyList props) => Line($"drawPolygon ({props.GetPropString()})");
    /// <inheritdoc/>
    public void DrawPath(RvngPropertyList props) => Line($"drawPath ({props.GetPropString()})");
    /// <inheritdoc/>
    public void DrawGraphicObject(RvngPropertyList props) => Line($"drawGraphicObject ({props.GetPropString()})");
    /// <inheritdoc/>
    public void StartTextObject(RvngPropertyList props) => Enter($"startTextObject ({props.GetPropString()})");
    /// <inheritdoc/>
    public void EndTextObject() => Leave("endTextObject");
    /// <inheritdoc/>
    public void OpenParagraph(RvngPropertyList props) => Enter($"openParagraph ({props.GetPropString()})");
    /// <inheritdoc/>
    public void CloseParagraph() => Leave("closeParagraph");
    /// <inheritdoc/>
    public void OpenSpan(RvngPropertyList props) => Enter($"openSpan({props.GetPropString()})");
    /// <inheritdoc/>
    public void CloseSpan() => Leave("closeSpan");
    /// <inheritdoc/>
    public void InsertTab() => Line("insertTab");
    /// <inheritdoc/>
    public void InsertSpace() => Line("insertSpace");
    /// <inheritdoc/>
    public void InsertLineBreak() => Line("insertLineBreak");
    /// <inheritdoc/>
    public void OpenListElement(RvngPropertyList props) => Enter($"openListElement({props.GetPropString()})");
    /// <inheritdoc/>
    public void CloseListElement() => Leave("closeListElement");
    /// <inheritdoc/>
    public void InsertText(string text) => Line($"insertText ({text})");
}
