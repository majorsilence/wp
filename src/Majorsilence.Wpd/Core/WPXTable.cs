// Ported from libwpd (src/lib/WPXTable.h, WPXTable.cpp), https://sourceforge.net/p/libwpd/code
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

internal sealed class WpxTableCell(byte colSpan, byte rowSpan, byte borderBits)
{
    internal byte m_colSpan = colSpan, m_rowSpan = rowSpan, m_borderBits = borderBits;
}

internal class WpxTable
{
    internal List<List<WpxTableCell>> m_tableRows = new();

    internal void insertRow() => m_tableRows.Add(new List<WpxTableCell>());

    internal void insertCell(byte colSpan, byte rowSpan, byte borderBits)
    {
        if (m_tableRows.Count == 0)
            throw new WpdParseException();
        m_tableRows[^1].Add(new WpxTableCell(colSpan, rowSpan, borderBits));
    }

    internal WpxTableCell getCell(size_t i, size_t j) => m_tableRows[i][j];

    internal uint getRowCount() => (uint)m_tableRows.Count;

    internal uint getColumnCount(uint row) => (uint)m_tableRows[(int)row].Count;

    internal bool isEmpty() => m_tableRows.Count == 0;

    internal void makeBordersConsistent()
    {
        for (var i = 0; i < m_tableRows.Count; i++)
        {
            for (var j = 0; j < m_tableRows[i].Count; j++)
            {
                if (i < m_tableRows.Count - 1)
                    _makeCellBordersConsistent(m_tableRows[i][j], _getCellsBottomAdjacent(i, j), WPX_TABLE_CELL_BOTTOM_BORDER_OFF, WPX_TABLE_CELL_TOP_BORDER_OFF);
                if (j < m_tableRows[i].Count - 1)
                    _makeCellBordersConsistent(m_tableRows[i][j], _getCellsRightAdjacent(i, j), WPX_TABLE_CELL_RIGHT_BORDER_OFF, WPX_TABLE_CELL_LEFT_BORDER_OFF);
            }
        }
    }

    internal static void _makeCellBordersConsistent(WpxTableCell cell, List<WpxTableCell> adjacentCells, int adjacencyBitCell, int adjacencyBitBoundCells)
    {
        if (adjacentCells.Count == 0)
            return;
        if ((cell.m_borderBits & adjacencyBitCell) != 0)
        {
            foreach (var adjacentCell in adjacentCells)
                adjacentCell.m_borderBits |= (byte)(adjacencyBitBoundCells & 0xff);
        }
        else
            cell.m_borderBits |= (byte)(adjacencyBitCell & 0xff);
    }

    internal List<WpxTableCell> _getCellsBottomAdjacent(int i, int j)
    {
        var bottomAdjacentRow = i + m_tableRows[i][j].m_rowSpan;
        var cellsBottomAdjacent = new List<WpxTableCell>();
        if (bottomAdjacentRow >= m_tableRows.Count)
            return cellsBottomAdjacent;
        for (var j1 = 0; j1 < m_tableRows[bottomAdjacentRow].Count; j1++)
        {
            if (j1 + m_tableRows[bottomAdjacentRow][j1].m_colSpan > j && j1 < j + m_tableRows[i][j].m_colSpan)
                cellsBottomAdjacent.Add(m_tableRows[bottomAdjacentRow][j1]);
        }
        return cellsBottomAdjacent;
    }

    internal List<WpxTableCell> _getCellsRightAdjacent(int i, int j)
    {
        var rightAdjacentCol = j + 1;
        var cellsRightAdjacent = new List<WpxTableCell>();
        if (rightAdjacentCol >= m_tableRows[i].Count) // num cols is uniform across table: this comparison is valid
            return cellsRightAdjacent;
        for (var i1 = 0; i1 < m_tableRows.Count; i1++)
        {
            if (m_tableRows[i1].Count > rightAdjacentCol // ignore cases where the right adjacent column does not exist
                && i1 + m_tableRows[i1][rightAdjacentCol].m_rowSpan > i && i1 < i + m_tableRows[i][j].m_rowSpan)
                cellsRightAdjacent.Add(m_tableRows[i1][rightAdjacentCol]);
        }
        return cellsRightAdjacent;
    }
}
