// Ported from libwpd (src/lib/WPXHeaderFooter.h, WPXHeaderFooter.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WpxHeaderFooter
{
    internal WpxHeaderFooterType m_type;
    internal WpxHeaderFooterOccurrence m_occurrence;
    internal byte m_internalType;
    internal WpxSubDocument m_subDocument;
    internal WpxTableList m_tableList = new();
    internal WpxHeaderFooterType getType()
    {
        return m_type;
    }
    internal WpxHeaderFooterOccurrence getOccurrence()
    {
        return m_occurrence;
    }
    internal byte getInternalType()
    {
        return m_internalType;
    }
    internal WpxSubDocument getSubDocument()
    {
        return m_subDocument;
    }
    internal WpxTableList getTableList()
    {
        return m_tableList;
    }
    internal WpxHeaderFooter(WpxHeaderFooterType headerFooterType, WpxHeaderFooterOccurrence occurrence, byte internalType, WpxSubDocument subDocument, WpxTableList tableList)
    {
        m_type = headerFooterType;
        m_occurrence = occurrence;
        m_internalType = internalType;
        m_subDocument = subDocument;
        m_tableList = tableList;

    }
    internal WpxHeaderFooter(WpxHeaderFooterType headerFooterType, WpxHeaderFooterOccurrence occurrence, byte internalType, WpxSubDocument subDocument)
    {
        m_type = headerFooterType;
        m_occurrence = occurrence;
        m_internalType = internalType;
        m_subDocument = subDocument;

    }
}

