using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>Adding, removing and joining the rows and columns of a table.</summary>
public class TableEditTests
{
    // A table of the letters given, row by row.
    private static List<Element> Table(int columns, string letters, int[]? spans = null, int[]? rowSpans = null, double[]? widths = null, int headerRows = 0)
    {
        var table = new List<Element>
        {
            new(CodeKind.TableStart, columns, new TableData(letters.Length / columns, null, widths, Spans: spans, HeaderRows: headerRows, RowSpans: rowSpans)),
        };
        foreach (var letter in letters)
        {
            if (letter != '.') table.AddRange(WpDocument.ToElements(letter.ToString()));
            table.Add(new Element(CodeKind.Cell));
        }

        return table;
    }

    // The same way of writing a table down: its letters, a full stop for an empty cell.
    private static string Letters(List<Element> table)
    {
        var text = "";
        var cell = "";
        foreach (var e in table.Skip(1))
        {
            if (e.Kind == CodeKind.Cell) { text += cell.Length == 0 ? "." : cell; cell = ""; }
            else if (e.IsChar) cell += (char)e.Value;
            else if (e.Kind == CodeKind.HardReturn) cell += "/";
        }

        return text;
    }

    // What is written must be what the libwpd port reads too.
    private static void Saves(List<Element> table)
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, table);
        var read = Wp6Format.Read(CrossCheck.Write(doc));
        var def = Enumerable.Range(0, read.Count).Select(i => read[i]).First(e => e.Kind == CodeKind.TableStart);
        Assert.Equal((table[0].Value, table[0].TableRows), (def.Value, def.TableRows));
        Assert.Equal(table[0].TableDef.Spans, def.TableDef.Spans);
        Assert.Equal(table[0].TableDef.RowSpans, def.TableDef.RowSpans);
        Assert.Equal(doc.GetText(), read.GetText());
    }

    [Fact]
    public void A_row_is_deleted_with_its_text_and_a_header_row_is_no_longer_counted()
    {
        var table = TableEdit.DeleteRow(Table(2, "abcdef", headerRows: 1), 0)!;

        Assert.Equal("cdef", Letters(table));
        Assert.Equal(2, table[0].TableRows);
        Assert.Equal(0, table[0].TableDef.HeaderRows);
        Saves(table);
    }

    [Fact]
    public void Deleting_the_first_row_of_a_joined_cell_leaves_its_text_in_the_rest_of_it()
    {
        // "a" is joined down three rows.
        var table = TableEdit.DeleteRow(Table(2, "ab.c.d", rowSpans: [3, 1, 0, 1, 0, 1], spans: [1, 1, 1, 1, 1, 1]), 0)!;

        Assert.Equal("ac.d", Letters(table));
        Assert.Equal([2, 1, 0, 1], table[0].TableDef.RowSpans!);
        Saves(table);
    }

    [Fact]
    public void A_column_is_deleted_and_a_cell_joined_across_it_gets_narrower()
    {
        // "a" covers the first two columns of the first row.
        var table = TableEdit.DeleteColumn(Table(3, "a.bcde", spans: [2, 0, 1, 1, 1, 1], widths: [1, 2, 3]), 0)!;

        Assert.Equal("abde", Letters(table));
        Assert.Equal(2, table[0].Value);
        Assert.Null(table[0].TableDef.Spans);
        Assert.Equal([2.0, 3.0], table[0].TableDef.Widths!);
        Saves(table);
    }

    [Fact]
    public void An_inserted_column_widens_a_cell_joined_across_its_place_and_keeps_to_the_text_width()
    {
        var table = TableEdit.InsertColumn(Table(2, "a.bc", spans: [2, 0, 1, 1], widths: [3, 3]), 1, 6)!;

        Assert.Equal("a..b.c", Letters(table));
        Assert.Equal([3, 0, 0, 1, 1, 1], table[0].TableDef.Spans!);
        Assert.Equal([2.0, 2.0, 2.0], table[0].TableDef.Widths!.Select(w => Math.Round(w, 6)));
        Saves(table);
    }

    [Fact]
    public void Cells_join_down_with_the_lower_text_after_the_upper()
    {
        var table = TableEdit.JoinDown(Table(2, "abcd"), 0, 1)!;

        Assert.Equal("ab/dc.", Letters(table));
        Assert.Equal([1, 2, 1, 0], table[0].TableDef.RowSpans!);
        Saves(table);
    }

    [Fact]
    public void Only_cells_of_the_same_width_join_down()
    {
        Assert.Null(TableEdit.JoinDown(Table(2, "a.bc", spans: [2, 0, 1, 1]), 0, 0));
        Assert.Null(TableEdit.JoinDown(Table(2, "abcd"), 1, 0));
    }

    [Fact]
    public void The_only_row_or_column_is_not_deleted_here()
    {
        Assert.Null(TableEdit.DeleteRow(Table(2, "ab"), 0));
        Assert.Null(TableEdit.DeleteColumn(Table(1, "ab"), 0));
    }

    [Fact]
    public void Formatting_that_began_in_a_deleted_column_stays_on_the_text_after_it()
    {
        var table = Table(2, "abcd");
        table.Insert(1, Element.On(Attr.Bold));   // on before "a", off at the end of the table
        table.Insert(table.Count - 1, Element.Off(Attr.Bold));

        var left = TableEdit.DeleteColumn(table, 0)!;

        Assert.Equal("bd", Letters(left));
        var state = new TextState();
        foreach (var e in left)
        {
            state.Apply(e);
            if (e.IsChar) Assert.True(state.Has(Attr.Bold), $"{(char)e.Value} lost its bold");
        }
    }
}
