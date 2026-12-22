// Ported from libwpd (src/lib/WP42Listener.h, WP42Listener.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005 Fridrich Strba (fridrich.strba@bluewin.ch)

#nullable disable
#pragma warning disable
using Majorsilence.Wpd.Revenge;

namespace Majorsilence.Wpd;

internal interface WP42Listener
{
    void startDocument();
    void startSubDocument();
    void insertCharacter(uint character);
    void insertTab(byte tabType, double tabPosition);
    void insertBreak(byte breakType);
    void insertEOL();
    void attributeChange(bool isOn, byte attribute);
    void marginReset(byte leftMargin, byte rightMargin);
    void headerFooterGroup(byte headerFooterDefinition, WP42SubDocument subDocument);
    void suppressPageCharacteristics(byte suppressCode);
    void endDocument();
    void endSubDocument();
}
