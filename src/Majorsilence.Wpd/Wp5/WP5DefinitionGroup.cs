// Ported from libwpd (src/lib/WP5DefinitionGroup.h, WP5DefinitionGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2005 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP5DefinitionGroup_DefineTablesSubGroup : WP5VariableLengthGroup_SubGroup
{
    internal byte m_position;
    internal ushort m_numColumns;
    internal ushort m_leftOffset;
    internal ushort m_leftGutter;
    internal ushort m_rightGutter;
    internal ushort[] m_columnWidth = new ushort[32];
    internal ushort[] m_attributeBits = new ushort[32];
    internal byte[] m_columnAlignment = new byte[32];
    internal WP5DefinitionGroup_DefineTablesSubGroup(IRvngInputStream input, WpdEncryption encryption, ushort subGroupSize) : base()
    {
        m_position = 0;
        m_numColumns = 0;
        m_leftOffset = 0;
        m_leftGutter = 0;
        m_rightGutter = 0;
        int startPosition = (int)(input.Tell());

        input.Seek(2, RvngSeek.Current);
        m_numColumns = Wpx.U16(input, encryption);

        input.Seek(20+(5*m_numColumns), RvngSeek.Current);

        byte tmpFlags = Wpx.U8(input, encryption);
        m_position = (byte)(tmpFlags & 0x07);
        input.Seek(1, RvngSeek.Current);
        m_numColumns = Wpx.U16(input, encryption);
        input.Seek(4, RvngSeek.Current);
        m_leftGutter = Wpx.U16(input, encryption);
        m_rightGutter = Wpx.U16(input, encryption);
        input.Seek(10, RvngSeek.Current);
        m_leftOffset = Wpx.U16(input, encryption);
        int i;
        if ((m_numColumns > 32) || ((input.Tell() - startPosition + m_numColumns*5) > (subGroupSize - 4)))
            throw new WpdFileException();
        for (i=0; i < m_numColumns; i++)
        {
            if (input.IsEnd)
                throw new WpdFileException();
            m_columnWidth[i] = Wpx.U16(input, encryption);
        }
        for (i=0; i < m_numColumns; i++)
        {
            if (input.IsEnd)
                throw new WpdFileException();
            m_attributeBits[i] = Wpx.U16(input, encryption);
        }
        for (i=0; i < m_numColumns; i++)
        {
            if (input.IsEnd)
                throw new WpdFileException();
            m_columnAlignment[i] = Wpx.U8(input, encryption);
        }
    }
    internal override void parse(WP5Listener listener)
    {
        listener.endTable();

        listener.defineTable(m_position, m_leftOffset);
        for (int i=0; i < m_numColumns && i < 32; i++)
            listener.addTableColumnDefinition(m_columnWidth[i], m_leftGutter, m_rightGutter, m_attributeBits[i], m_columnAlignment[i]);
        listener.startTable();
    }
}

internal class WP5DefinitionGroup : WP5VariableLengthGroup
{
    internal WP5VariableLengthGroup_SubGroup m_subGroupData;
    internal WP5DefinitionGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP5_TOP_DEFINITION_GROUP_DEFINE_TABLES:
            m_subGroupData = new WP5DefinitionGroup_DefineTablesSubGroup(input, encryption, getSize());
            break;
        default:
            break;
        }
    }
    internal override void parse(WP5Listener listener)
    {
        switch (getSubGroup())
        {
        case WP5_TOP_DEFINITION_GROUP_DEFINE_TABLES:
            m_subGroupData.parse(listener);
            break;
        default:
            break;
        }
    }
}

