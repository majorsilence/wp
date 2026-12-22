// Ported from libwpd (src/lib/WPXPageSpan.h, WPXPageSpan.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2006-2007 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WpxPageSpan
{
    private static bool Same(WpxHeaderFooter a, WpxHeaderFooter b)
        => a.getType() == b.getType() && ReferenceEquals(a.getSubDocument(), b.getSubDocument())
           && a.getOccurrence() == b.getOccurrence() && a.getInternalType() == b.getInternalType();

    /// Upstream's operator==.
    internal bool SameAs(WpxPageSpan other)
    {
        if (getMarginLeft() != other.getMarginLeft() || getMarginRight() != other.getMarginRight()
            || getMarginTop() != other.getMarginTop() || getMarginBottom() != other.getMarginBottom())
            return false;
        if (getPageNumberPosition() != other.getPageNumberPosition() || getPageNumberSuppression() != other.getPageNumberSuppression())
            return false;
        if (getPageNumberOverriden() != other.getPageNumberOverriden() || getPageNumberOverride() != other.getPageNumberOverride())
            return false;
        if (getPageNumberingType() != other.getPageNumberingType())
            return false;
        if (getPageNumberingFontName() != other.getPageNumberingFontName() || getPageNumberingFontSize() != other.getPageNumberingFontSize())
            return false;
        for (byte i = 0; i < WPX_NUM_HEADER_FOOTER_TYPES; i++)
        {
            if (getHeaderFooterSuppression(i) != other.getHeaderFooterSuppression(i))
                return false;
        }
        return getHeaderFooterList().All(a => other.getHeaderFooterList().Any(b => Same(a, b)))
               && other.getHeaderFooterList().All(b => getHeaderFooterList().Any(a => Same(a, b)));
    }

    /// Upstream's implicit copy constructor.
    internal WpxPageSpan Clone()
    {
        var copy = (WpxPageSpan)MemberwiseClone();
        copy.m_isHeaderFooterSuppressed = (bool[])m_isHeaderFooterSuppressed.Clone();
        copy.m_headerFooterList = new List<WpxHeaderFooter>(m_headerFooterList);
        return copy;
    }

    internal bool[] m_isHeaderFooterSuppressed = new bool[WPX_NUM_HEADER_FOOTER_TYPES];
    internal bool m_isPageNumberSuppressed;
    internal double m_formLength;
    internal double m_formWidth;
    internal WpxFormOrientation m_formOrientation;
    internal double m_marginLeft;
    internal double m_marginRight;
    internal double m_marginTop;
    internal double m_marginBottom;
    internal WpxPageNumberPosition m_pageNumberPosition;
    internal bool m_isPageNumberOverridden;
    internal int m_pageNumberOverride;
    internal WpxNumberingType m_pageNumberingType;
    internal string m_pageNumberingFontName = "";
    internal double m_pageNumberingFontSize;
    internal List<WpxHeaderFooter> m_headerFooterList = new();
    internal int m_pageSpan;
    internal bool getPageNumberSuppression()
    {
        return m_isPageNumberSuppressed;
    }
    internal bool getHeaderFooterSuppression(byte headerFooterType)
    {
        if (headerFooterType <= WPX_FOOTER_B) return m_isHeaderFooterSuppressed[headerFooterType];
        return false;
    }
    internal double getFormLength()
    {
        return m_formLength;
    }
    internal double getFormWidth()
    {
        return m_formWidth;
    }
    internal WpxFormOrientation getFormOrientation()
    {
        return m_formOrientation;
    }
    internal double getMarginLeft()
    {
        return m_marginLeft;
    }
    internal double getMarginRight()
    {
        return m_marginRight;
    }
    internal double getMarginTop()
    {
        return m_marginTop;
    }
    internal double getMarginBottom()
    {
        return m_marginBottom;
    }
    internal WpxPageNumberPosition getPageNumberPosition()
    {
        return m_pageNumberPosition;
    }
    internal bool getPageNumberOverriden()
    {
        return m_isPageNumberOverridden;
    }
    internal int getPageNumberOverride()
    {
        return m_pageNumberOverride;
    }
    internal WpxNumberingType getPageNumberingType()
    {
        return m_pageNumberingType;
    }
    internal double getPageNumberingFontSize()
    {
        return m_pageNumberingFontSize;
    }
    internal string getPageNumberingFontName()
    {
        return m_pageNumberingFontName;
    }
    internal int getPageSpan()
    {
        return m_pageSpan;
    }
    internal List<WpxHeaderFooter> getHeaderFooterList()
    {
        return m_headerFooterList;
    }
    internal void setPageNumberSuppression(bool suppress)
    {
        m_isPageNumberSuppressed = suppress;
    }
    internal void setHeadFooterSuppression(byte headerFooterType, bool suppress)
    {
        m_isHeaderFooterSuppressed[headerFooterType] = suppress;
    }
    internal void setFormLength(double formLength)
    {
        m_formLength = formLength;
    }
    internal void setFormWidth(double formWidth)
    {
        m_formWidth = formWidth;
    }
    internal void setFormOrientation(WpxFormOrientation formOrientation)
    {
        m_formOrientation = formOrientation;
    }
    internal void setMarginLeft(double marginLeft)
    {
        m_marginLeft = marginLeft;
    }
    internal void setMarginRight(double marginRight)
    {
        m_marginRight = marginRight;
    }
    internal void setMarginTop(double marginTop)
    {
        m_marginTop = marginTop;
    }
    internal void setMarginBottom(double marginBottom)
    {
        m_marginBottom = marginBottom;
    }
    internal void setPageNumberPosition(WpxPageNumberPosition pageNumberPosition)
    {
        m_pageNumberPosition = pageNumberPosition;
    }
    internal void setPageNumber(int pageNumberOverride)
    {
        m_pageNumberOverride = pageNumberOverride;
        m_isPageNumberOverridden = true;
    }
    internal void setPageNumberingType(WpxNumberingType pageNumberingType)
    {
        m_pageNumberingType = pageNumberingType;
    }
    internal void setPageNumberingFontSize(double pageNumberingFontSize)
    {
        m_pageNumberingFontSize = pageNumberingFontSize;
    }
    internal void setPageNumberingFontName(string pageNumberingFontName)
    {
        m_pageNumberingFontName = pageNumberingFontName;
    }
    internal void setPageSpan(int pageSpan)
    {
        m_pageSpan = pageSpan;
    }
    internal WpxPageSpan()
    {
        m_isPageNumberSuppressed = false;
        m_formLength = 11.0;
        m_formWidth = 8.5f;
        m_formOrientation = WpxFormOrientation.Portrait;
        m_marginLeft = 1.0;
        m_marginRight = 1.0;
        m_marginTop = WPX_DEFAULT_PAGE_MARGIN_TOP;
        m_marginBottom = WPX_DEFAULT_PAGE_MARGIN_BOTTOM;
        m_pageNumberPosition = WpxPageNumberPosition.None;
        m_isPageNumberOverridden = false;
        m_pageNumberOverride = 0;
        m_pageNumberingType = WpxNumberingType.Arabic;
        m_pageNumberingFontName = "Times New Roman";
        m_pageNumberingFontSize = 12.0;
        m_pageSpan = 1;
        Array.Clear(m_isHeaderFooterSuppressed);
    }
    internal WpxPageSpan(WpxPageSpan page, double paragraphMarginLeft, double paragraphMarginRight)
    {
        m_isPageNumberSuppressed = false;
        m_formLength = page.getFormLength();
        m_formWidth = page.getFormWidth();
        m_formOrientation = page.getFormOrientation();
        m_marginLeft = page.getMarginLeft()+paragraphMarginLeft;
        m_marginRight = page.getMarginRight()+paragraphMarginRight;
        m_marginTop = page.getMarginTop();
        m_marginBottom = page.getMarginBottom();
        m_pageNumberPosition = page.getPageNumberPosition();
        m_isPageNumberOverridden = false;
        m_pageNumberOverride = 0;
        m_pageNumberingType = page.getPageNumberingType();
        m_pageNumberingFontName = page.getPageNumberingFontName();
        m_pageNumberingFontSize = page.getPageNumberingFontSize();
        m_headerFooterList = new List<WpxHeaderFooter>(page.getHeaderFooterList());
        m_pageSpan = page.getPageSpan();
        Array.Clear(m_isHeaderFooterSuppressed);
    }
    internal void setHeaderFooter(WpxHeaderFooterType type, byte headerFooterType, WpxHeaderFooterOccurrence occurrence, WpxSubDocument subDocument, WpxTableList tableList)
    {
        WpxHeaderFooter headerFooter = new WpxHeaderFooter(type, occurrence, headerFooterType, subDocument, tableList);
        switch (occurrence)
        {
        case WpxHeaderFooterOccurrence.All:
        case WpxHeaderFooterOccurrence.Never:
            _removeHeaderFooter(type, WpxHeaderFooterOccurrence.Odd);
            _removeHeaderFooter(type, WpxHeaderFooterOccurrence.Even);
            _removeHeaderFooter(type, WpxHeaderFooterOccurrence.All);
            break;
        case WpxHeaderFooterOccurrence.Odd:
            _removeHeaderFooter(type, WpxHeaderFooterOccurrence.Odd);
            _removeHeaderFooter(type, WpxHeaderFooterOccurrence.All);
            break;
        case WpxHeaderFooterOccurrence.Even:
            _removeHeaderFooter(type, WpxHeaderFooterOccurrence.Even);
            _removeHeaderFooter(type, WpxHeaderFooterOccurrence.All);
            break;
        default:
            break;
        }

        if ((occurrence != WpxHeaderFooterOccurrence.Never) && (subDocument != null))
            m_headerFooterList.Add(headerFooter);

        bool containsHFLeft = _containsHeaderFooter(type, WpxHeaderFooterOccurrence.Odd);
        bool containsHFRight = _containsHeaderFooter(type, WpxHeaderFooterOccurrence.Even);


        if (containsHFLeft && !containsHFRight)
        {

            WpxHeaderFooter dummyHeader = new WpxHeaderFooter(type, WpxHeaderFooterOccurrence.Even, DUMMY_INTERNAL_HEADER_FOOTER, null);
            m_headerFooterList.Add(dummyHeader);
        }
        else if (!containsHFLeft && containsHFRight)
        {

            WpxHeaderFooter dummyHeader = new WpxHeaderFooter(type, WpxHeaderFooterOccurrence.Odd, DUMMY_INTERNAL_HEADER_FOOTER, null);
            m_headerFooterList.Add(dummyHeader);
        }
    }
    internal void _removeHeaderFooter(WpxHeaderFooterType type, WpxHeaderFooterOccurrence occurrence)
    {
        for (var iter = 0; iter < m_headerFooterList.Count; ++iter)
        {
            if (m_headerFooterList[iter].getType() == type && m_headerFooterList[iter].getOccurrence() == occurrence)
            {

                m_headerFooterList.RemoveAt(iter);
                return;
            }
        }
    }
    internal bool _containsHeaderFooter(WpxHeaderFooterType type, WpxHeaderFooterOccurrence occurrence)
    {
        foreach (var iter in m_headerFooterList)
        {
            if (iter.getType()==type && iter.getOccurrence()==occurrence)
                return true;
        }

        return false;
    }
}

internal static partial class WPXPageSpanStatics
{
    // TODO(port): const double WPX_DEFAULT_PAGE_MARGIN_TOP = 1.0
    // TODO(port): const double WPX_DEFAULT_PAGE_MARGIN_BOTTOM = 1.0
    // TODO(port): const unsigned char DUMMY_INTERNAL_HEADER_FOOTER = 16
}
