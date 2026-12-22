// Ported from libwpd (src/lib/WP42DefineColumnsGroup.h, WP42DefineColumnsGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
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


internal class WP42DefineColumnsGroup : WP42MultiByteFunctionGroup
{
    internal byte m_groupId;
    internal byte m_numColumns;
    internal bool m_isParallel;
    internal List<byte> m_columnsDefinition = new();
    internal WP42DefineColumnsGroup(IRvngInputStream input, WpdEncryption encryption, byte group) : base(group)
    {
        m_groupId = group;
        m_numColumns = 0;
        m_isParallel = false;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        byte maxNumColumns = 0;
        switch (m_groupId)
        {
        case WP42_DEFINE_COLUMNS_OLD_GROUP:
            input.Seek(11, RvngSeek.Current);
            maxNumColumns = 5;
            break;
        case WP42_DEFINE_COLUMNS_NEW_GROUP:
            input.Seek(49, RvngSeek.Current);
            maxNumColumns = 24;
            break;
        default:
            return;
        }
        byte tmpNumColumns = Wpx.U8(input, encryption);
        m_numColumns = (byte)(tmpNumColumns & 0x7F);
        if (m_numColumns > maxNumColumns)
            m_numColumns = maxNumColumns;
        m_isParallel = ((tmpNumColumns & 0x80) != 0);
        for (byte i = 0; i<2*m_numColumns; i++)
            m_columnsDefinition.Add(Wpx.U8(input, encryption));
    }
    internal override void parse(WP42Listener _unnamed0)
    {

    }
}

