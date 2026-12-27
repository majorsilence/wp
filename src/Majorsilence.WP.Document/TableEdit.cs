namespace Majorsilence.WP.Document;

/// <summary>
/// Changes to the rows and columns of a table. A table is given as its elements, from [Tbl Def] through the [Cell] that
/// ends its last cell, and comes back the same way, with the file's own bytes dropped so that it is written afresh.
/// </summary>
public sealed class TableEdit
{
    /// <summary>The most columns a table can have.</summary>
    public const int MaxColumns = 32;

    // One cell, plain or joined, and what is in each place it covers.
    private sealed class Block
    {
        public int Row;
        public int Column;
        public int Height = 1;
        public int Width = 1;
        public List<Element> Content = [];
        public int Fill = -1;
    }

    private readonly Element start;
    private readonly List<Block> blocks = [];
    private readonly Dictionary<Block, List<Element>[,]> covered = [];
    private int rows;
    private int columns;
    private int headerRows;
    private List<double>? widths;

    private TableEdit(IReadOnlyList<Element> table)
    {
        start = table[0];
        var def = start.TableDef;
        columns = start.Value;
        rows = def.Rows;
        headerRows = def.HeaderRows;
        widths = def.Widths?.ToList();

        var cells = new List<List<Element>> { new() };
        for (var i = 1; i < table.Count; i++)
        {
            if (table[i].Kind == CodeKind.Cell) cells.Add([]);
            else cells[^1].Add(table[i]);
        }

        var owner = new Block[rows * columns];
        for (var cell = 0; cell < rows * columns; cell++)
        {
            var content = cell < cells.Count ? cells[cell] : [];
            var lead = def.LeadOf(cell, columns);
            if (lead != cell && owner[lead] is { } over)
            {
                over.Width = Math.Max(over.Width, (cell % columns) - over.Column + 1);
                over.Height = Math.Max(over.Height, (cell / columns) - over.Row + 1);
                owner[cell] = over;
                // What a covered place holds is not shown; its formatting codes still count.
                Carried(over, cell / columns - over.Row, cell % columns - over.Column).AddRange(content);
                continue;
            }

            var block = new Block { Row = cell / columns, Column = cell % columns, Content = content, Fill = def.Fill is { } f && cell < f.Length ? f[cell] : -1 };
            blocks.Add(block);
            owner[cell] = block;
        }
    }

    private List<Element> Carried(Block block, int down, int across)
    {
        if (!covered.TryGetValue(block, out var places)) covered[block] = places = new List<Element>[rows, columns];
        return places[down, across] ??= [];
    }

    private Block At(int row, int column)
        => blocks.First(b => row >= b.Row && row < b.Row + b.Height && column >= b.Column && column < b.Column + b.Width);

    /// <summary>Removes a row. A cell joined down across it gets a row shorter. Null when it is the only row.</summary>
    public static List<Element>? DeleteRow(IReadOnlyList<Element> table, int row)
    {
        var edit = new TableEdit(table);
        if (edit.rows < 2 || row < 0 || row >= edit.rows) return null;
        var dropped = new List<Element>();
        foreach (var b in edit.blocks.ToList())
        {
            if (row < b.Row) b.Row--;
            else if (row < b.Row + b.Height)
            {
                if (--b.Height > 0) continue;
                dropped.AddRange(b.Content);
                edit.blocks.Remove(b);
            }
        }

        edit.rows--;
        if (row < edit.headerRows) edit.headerRows--;
        edit.headerRows = Math.Clamp(edit.headerRows, 0, edit.rows - 1);
        return edit.Build(dropped, row, 0);
    }

    /// <summary>Removes a column. A cell joined across it gets a column narrower. Null when it is the only column.</summary>
    public static List<Element>? DeleteColumn(IReadOnlyList<Element> table, int column)
    {
        var edit = new TableEdit(table);
        if (edit.columns < 2 || column < 0 || column >= edit.columns) return null;
        var dropped = new List<Element>();
        foreach (var b in edit.blocks.ToList())
        {
            if (column < b.Column) b.Column--;
            else if (column < b.Column + b.Width)
            {
                if (--b.Width > 0) continue;
                dropped.AddRange(b.Content);
                edit.blocks.Remove(b);
            }
        }

        edit.columns--;
        edit.widths?.RemoveAt(column);
        return edit.Build(dropped, 0, column);
    }

    /// <summary>
    /// Puts an empty column before the column at an index (the number of columns for one at the right edge). A cell joined
    /// across that place gets a column wider. Columns with widths of their own are narrowed to stay within
    /// <paramref name="textWidth"/> inches. Null when the table has as many columns as it can.
    /// </summary>
    public static List<Element>? InsertColumn(IReadOnlyList<Element> table, int column, double textWidth)
    {
        var edit = new TableEdit(table);
        if (edit.columns >= MaxColumns || column < 0 || column > edit.columns) return null;
        var across = new HashSet<int>();
        foreach (var b in edit.blocks)
        {
            if (b.Column >= column) b.Column++;
            else if (b.Column + b.Width > column)
            {
                b.Width++;
                for (var r = b.Row; r < b.Row + b.Height; r++) across.Add(r);
            }
        }

        for (var r = 0; r < edit.rows; r++)
            if (!across.Contains(r)) edit.blocks.Add(new Block { Row = r, Column = column });

        edit.columns++;
        if (edit.widths is { } w)
        {
            var before = w.Sum();
            w.Insert(column, w[Math.Min(column, w.Count - 1)]);
            var limit = Math.Max(before, textWidth);
            var total = w.Sum();
            if (total > limit)
                for (var i = 0; i < w.Count; i++) w[i] *= limit / total;
        }

        return edit.Build([], 0, column);
    }

    /// <summary>
    /// Joins the cell at a row and column with the one under it, which must be as wide and start in the same column. The
    /// lower cell's text goes to the end of the upper one. Null when there is no such cell.
    /// </summary>
    public static List<Element>? JoinDown(IReadOnlyList<Element> table, int row, int column)
    {
        var edit = new TableEdit(table);
        if (row < 0 || row >= edit.rows || column < 0 || column >= edit.columns) return null;
        var top = edit.At(row, column);
        if (top.Row + top.Height >= edit.rows) return null;
        var under = edit.At(top.Row + top.Height, top.Column);
        if (under.Column != top.Column || under.Width != top.Width) return null;
        if (under.Content.Any(e => e.Kind == CodeKind.Char) && top.Content.Any(e => e.Kind == CodeKind.Char)) top.Content.Add(Element.HRt);
        top.Content.AddRange(under.Content);
        top.Height += under.Height;
        edit.blocks.Remove(under);
        return edit.Build([], top.Row, top.Column);
    }

    // The elements of the table. The formatting codes of cells that went are put where the text after them finds them.
    private List<Element> Build(List<Element> dropped, int row, int column)
    {
        var cells = rows * columns;
        var spans = new int[cells];
        var rowSpans = new int[cells];
        var fill = new int[cells];
        var content = new List<Element>[cells];
        foreach (var b in blocks)
            for (var down = 0; down < b.Height; down++)
                for (var across = 0; across < b.Width; across++)
                {
                    var cell = ((b.Row + down) * columns) + b.Column + across;
                    var lead = down == 0 && across == 0;
                    spans[cell] = across == 0 ? b.Width : 0;
                    rowSpans[cell] = down > 0 ? 0 : across == 0 ? b.Height : 1;
                    fill[cell] = b.Fill;
                    content[cell] = lead ? b.Content
                        : covered.TryGetValue(b, out var places) && down < places.GetLength(0) && across < places.GetLength(1) ? places[down, across] ?? [] : [];
                }

        var carried = Carry(dropped);
        if (carried.Count > 0)
        {
            var at = Math.Min((Math.Min(row, rows - 1) * columns) + Math.Min(column, columns - 1), cells - 1);
            content[at] = [.. carried, .. content[at]];
        }

        var def = new TableData(rows, null, widths?.ToArray(), start.TableBorderStyle, spans.Any(x => x != 1) ? spans : null,
            fill.Any(x => x >= 0) ? fill : null, headerRows, rowSpans.Any(x => x != 1) ? rowSpans : null);
        var table = new List<Element> { new(CodeKind.TableStart, columns, def) };
        foreach (var c in content)
        {
            table.AddRange(c);
            table.Add(new Element(CodeKind.Cell));
        }

        return table;
    }

    // What codes leave behind for the text after them: each attribute they turned on or off, and the last of each setting.
    private static List<Element> Carry(List<Element> dropped)
    {
        var kept = new List<Element>();
        var attributes = new Dictionary<int, Element>();
        foreach (var e in dropped)
        {
            if (e.Kind is CodeKind.AttrOn or CodeKind.AttrOff)
            {
                // A pair within the dropped text leaves nothing.
                if (attributes.TryGetValue(e.Value, out var before) && before.Kind != e.Kind) attributes.Remove(e.Value);
                else attributes[e.Value] = e;
            }
            else if (e.Kind is CodeKind.Justification or CodeKind.LineSpacing or CodeKind.Font or CodeKind.FontSize or CodeKind.Color)
            {
                kept.RemoveAll(k => k.Kind == e.Kind);
                kept.Add(e);
            }
        }

        kept.AddRange(attributes.Values);
        return kept;
    }
}
