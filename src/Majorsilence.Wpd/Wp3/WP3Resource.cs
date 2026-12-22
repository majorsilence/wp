// Ported from libwpd (src/lib/WP3Resource.h, WP3Resource.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2007 Fridrich Strba (fridrich_strba@bluewin.ch)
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


internal class WP3Resource
{
    internal uint m_resourceType;
    internal uint m_resourceReferenceID;
    internal string m_resourceName = "";
    internal byte m_resourceAttributes;
    internal RvngBinaryData m_resourceData = new();
    internal uint getResourceType()
    {
        return m_resourceType;
    }
    internal uint getResourceReferenceID()
    {
        return m_resourceReferenceID;
    }
    internal string getResourceName()
    {
        return m_resourceName;
    }
    internal byte getResourceAttributes()
    {
        return m_resourceAttributes;
    }
    internal RvngBinaryData getResourceData()
    {
        return m_resourceData;
    }
    internal WP3Resource(uint resourceType, uint resourceReferenceID, string resourceName, byte resourceAttributes, RvngBinaryData resourceData)
    {
        m_resourceType = resourceType;
        m_resourceReferenceID = resourceReferenceID;
        m_resourceName = resourceName;
        m_resourceAttributes = resourceAttributes;
        m_resourceData = new RvngBinaryData(resourceData.Bytes);

    }
}

