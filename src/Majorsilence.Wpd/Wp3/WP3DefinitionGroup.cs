// Ported from libwpd (src/lib/WP3DefinitionGroup.h, WP3DefinitionGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP3DefinitionGroup : WP3VariableLengthGroup
{
    internal byte m_colType;
    internal byte m_numColumns;
    internal List<bool> m_isFixedWidth = new();
    internal List<double> m_columnWidth = new();
    internal WP3DefinitionGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_colType = 0;
        m_numColumns = 0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP3_DEFINITION_GROUP_SET_COLUMNS:
        {
            byte tmpColType = Wpx.U8(input, encryption);
            if (tmpColType != 0)
            {
                byte tmpNumColumns = Wpx.U8(input, encryption);
                if (tmpNumColumns != 0)
                    input.Seek(((2*tmpNumColumns) - 1), RvngSeek.Current);
            }

            m_colType = Wpx.U8(input, encryption);
            if (m_colType == 0)
            {
                m_numColumns = 1;
                m_isFixedWidth.Clear();
                m_columnWidth.Clear();
            }
            else
            {
                m_numColumns = Wpx.U8(input, encryption);
                if (m_numColumns > 1)
                {
                    for (int i=0; i<((2*m_numColumns)-1); i++)
                    {
                        if ((i%2) != 0)
                        {
                            uint tmpSpaceBetweenColumns = Wpx.U32(input, encryption, true);
                            m_isFixedWidth.Add(true);
                            m_columnWidth.Add((double)((double)Wpx.FixedPointToWpUs(tmpSpaceBetweenColumns)/(double)WPX_NUM_WPUS_PER_INCH));
                        }
                        else
                        {
                            ushort tmpSizeOfColumn = Wpx.U16(input, encryption, true);
                            m_isFixedWidth.Add(false);
                            m_columnWidth.Add((double)((double)tmpSizeOfColumn/(double)0x10000));
                        }
                    }
                }
            }
        }
        break;
        default:
            break;
        }
    }
    internal override void parse(WP3Listener listener)
    {
        switch (getSubGroup())
        {
        case WP3_DEFINITION_GROUP_SET_COLUMNS:

            if ((m_numColumns <= 1))
            {
                listener.columnChange(WpxTextColumnType.Newspaper, 1, m_columnWidth, m_isFixedWidth);
            }
            else
            {
                switch (m_colType)
                {
                case WP3_COLUMN_TYPE_NEWSPAPER:
                    listener.columnChange(WpxTextColumnType.Newspaper, m_numColumns, m_columnWidth, m_isFixedWidth);
                    break;
                case WP3_COLUMN_TYPE_PARALLEL:
                    listener.columnChange(WpxTextColumnType.Parallel, m_numColumns, m_columnWidth, m_isFixedWidth);
                    break;
                case WP3_COLUMN_TYPE_EXTENDED:
                    listener.columnChange(WpxTextColumnType.ParallelProtect, m_numColumns, m_columnWidth, m_isFixedWidth);
                    break;
                default:
                    break;
                }
            }
            break;
        default:
            break;
        }
    }
}

