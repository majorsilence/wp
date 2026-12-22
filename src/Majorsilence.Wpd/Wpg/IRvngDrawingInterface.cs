// Ported from librevenge (inc/librevenge/RVNGDrawingInterface.h), https://sourceforge.net/p/libwpd/librevenge
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 William Lachance, 2005 Net Integration Technologies, and other librevenge contributors.

using Majorsilence.Wpd.Revenge;

namespace Majorsilence.Wpg;

/// <summary>The part of <c>RVNGDrawingInterface</c> that libwpg calls. Lengths are in inches, y grows downwards.</summary>
public interface IRvngDrawingInterface
{
    /// <summary>librevenge <c>startDocument</c>.</summary>
    void StartDocument(RvngPropertyList props);
    /// <summary>librevenge <c>endDocument</c>.</summary>
    void EndDocument();
    /// <summary>librevenge <c>startPage</c>.</summary>
    void StartPage(RvngPropertyList props);
    /// <summary>librevenge <c>endPage</c>.</summary>
    void EndPage();
    /// <summary>librevenge <c>startLayer</c>.</summary>
    void StartLayer(RvngPropertyList props);
    /// <summary>librevenge <c>endLayer</c>.</summary>
    void EndLayer();
    /// <summary>librevenge <c>openGroup</c>.</summary>
    void OpenGroup(RvngPropertyList props);
    /// <summary>librevenge <c>closeGroup</c>.</summary>
    void CloseGroup();
    /// <summary>librevenge <c>setStyle</c>.</summary>
    void SetStyle(RvngPropertyList props);
    /// <summary>librevenge <c>drawRectangle</c>.</summary>
    void DrawRectangle(RvngPropertyList props);
    /// <summary>librevenge <c>drawEllipse</c>.</summary>
    void DrawEllipse(RvngPropertyList props);
    /// <summary>librevenge <c>drawPolyline</c>.</summary>
    void DrawPolyline(RvngPropertyList props);
    /// <summary>librevenge <c>drawPolygon</c>.</summary>
    void DrawPolygon(RvngPropertyList props);
    /// <summary>librevenge <c>drawPath</c>.</summary>
    void DrawPath(RvngPropertyList props);
    /// <summary>librevenge <c>drawGraphicObject</c>.</summary>
    void DrawGraphicObject(RvngPropertyList props);
    /// <summary>librevenge <c>startTextObject</c>.</summary>
    void StartTextObject(RvngPropertyList props);
    /// <summary>librevenge <c>endTextObject</c>.</summary>
    void EndTextObject();
    /// <summary>librevenge <c>openParagraph</c>.</summary>
    void OpenParagraph(RvngPropertyList props);
    /// <summary>librevenge <c>closeParagraph</c>.</summary>
    void CloseParagraph();
    /// <summary>librevenge <c>openSpan</c>.</summary>
    void OpenSpan(RvngPropertyList props);
    /// <summary>librevenge <c>closeSpan</c>.</summary>
    void CloseSpan();
    /// <summary>librevenge <c>insertText</c>.</summary>
    void InsertText(string text);
    /// <summary>librevenge <c>insertTab</c>.</summary>
    void InsertTab();
    /// <summary>librevenge <c>insertSpace</c>.</summary>
    void InsertSpace();
    /// <summary>librevenge <c>insertLineBreak</c>.</summary>
    void InsertLineBreak();
    /// <summary>librevenge <c>openListElement</c>.</summary>
    void OpenListElement(RvngPropertyList props);
    /// <summary>librevenge <c>closeListElement</c>.</summary>
    void CloseListElement();
}
