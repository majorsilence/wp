// Ported from libwpd (src/lib/WPXParser.h, WPXParser.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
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


internal abstract class WpxParser
{
    internal IRvngInputStream m_input;
    internal WpdHeader m_header;
    internal WpdEncryption m_encryption;
    internal WpdHeader getHeader()
    {
        return m_header;
    }
    internal IRvngInputStream getInput()
    {
        return m_input;
    }
    internal WpdEncryption getEncryption()
    {
        return m_encryption;
    }
    internal WpxParser(IRvngInputStream input, WpdHeader header, WpdEncryption encryption)
    {
        m_input = input;
        m_header = header;
        m_encryption = encryption;

    }
    internal abstract void parse(IRvngTextInterface documentInterface);
    internal abstract void parseSubDocument(IRvngTextInterface documentInterface);
}

