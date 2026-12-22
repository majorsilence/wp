// Ported from libwpd (src/lib/WPXTableList.h, WPXTableList.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WpxTableList
{
    internal List<WpxTable> m_tableList = new();
    internal void add(WpxTable table)
    {
        m_tableList.Add(table);
    }
    internal WpxTable this[int index] => m_tableList[index];
    internal size_t size()
    {
        return m_tableList.Count;
    }
    internal WpxTableList()
    {
        m_tableList = new List<WpxTable>();

    }
}

