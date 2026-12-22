// Ported from libwpd (src/lib/WP6ColumnGroup.h, WP6ColumnGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6ColumnGroup : WP6VariableLengthGroup
{
    internal ushort m_margin;
    internal byte m_colType;
    internal byte m_numColumns;
    internal double m_rowSpacing;
    internal List<bool> m_isFixedWidth = new();
    internal List<double> m_columnWidth = new();
    internal WP6ColumnGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        m_margin = 0;
        m_colType = 0;
        m_numColumns = 0;
        m_rowSpacing = 0.0;
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case 0:
        case 1:
        {
            m_margin = Wpx.U16(input, encryption);

        }
        break;
        case 2:
        {
            m_colType = Wpx.U8(input, encryption);
            uint tmpRowSpacing = Wpx.U32(input, encryption);
            var tmpRowSpacingIntegerPart = (short)((tmpRowSpacing & 0xffff0000) >> 16);
            var tmpRowSpacingFractionalPart = (double)((double)(tmpRowSpacing & 0xffff)/(double)0x10000);
            m_rowSpacing = (double)tmpRowSpacingIntegerPart + tmpRowSpacingFractionalPart;
            m_numColumns = Wpx.U8(input, encryption);
            if (m_numColumns > 1)
            {
                ushort tmpWidth;
                byte tmpDefinition;
                for (int i=0; i<((2*m_numColumns)-1); i++)
                {
                    tmpDefinition = Wpx.U8(input, encryption);
                    tmpWidth = Wpx.U16(input, encryption);
                    if ((tmpDefinition & 0x01) == 0x01)
                    {
                        m_isFixedWidth.Add(true);
                        m_columnWidth.Add((double)((double)tmpWidth/(double)WPX_NUM_WPUS_PER_INCH));
                    }
                    else
                    {
                        m_isFixedWidth.Add(false);
                        m_columnWidth.Add((double)((double)tmpWidth/(double)0x10000));
                    }

                }
            }


        }
        break;
        case 3:
        {
        }
        break;
        default:
            break;
        }
    }
    internal override void parse(WP6Listener listener)
    {
        if ((getFlags() & 0x40) != 0)
            return;

        switch (getSubGroup())
        {
        case 0:
        {
            listener.marginChange(WPX_LEFT, m_margin);
        }
        break;
        case 1:
        {
            listener.marginChange(WPX_RIGHT, m_margin);
        }
        break;
        case 2:
        {

            if ((m_numColumns == 0) || (m_numColumns == 1))
            {
                listener.columnChange(WpxTextColumnType.Newspaper, 1, m_columnWidth, m_isFixedWidth);
            }
            else
            {
                switch (m_colType & 0x03)
                {
                case WP6_COLUMN_TYPE_NEWSPAPER:
                    listener.columnChange(WpxTextColumnType.Newspaper, m_numColumns, m_columnWidth, m_isFixedWidth);
                    break;
                case WP6_COLUMN_TYPE_NEWSPAPER_VERTICAL_BALANCE:
                    listener.columnChange(WpxTextColumnType.NewspaperVerticalBalance, m_numColumns, m_columnWidth, m_isFixedWidth);
                    break;
                case WP6_COLUMN_TYPE_PARALLEL:
                    listener.columnChange(WpxTextColumnType.Parallel, m_numColumns, m_columnWidth, m_isFixedWidth);
                    break;
                case WP6_COLUMN_TYPE_PARALLEL_PROTECT:
                    listener.columnChange(WpxTextColumnType.ParallelProtect, m_numColumns, m_columnWidth, m_isFixedWidth);
                    break;
                default:
                    break;
                }
            }
        }
        break;
        case 3:
        {
        }
        break;
        default:
            break;
        }
    }
}

