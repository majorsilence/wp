using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class RowSpanLayoutTests
{
    // Two columns: the left cell goes down every row and holds the given number of lines; each right cell holds one.
    private static DocumentLayout Lay(int rows, int leftLines, string before = "")
    {
        var spans = Enumerable.Repeat(1, rows * 2).ToArray();
        var down = Enumerable.Repeat(1, rows * 2).ToArray();
        TableData.JoinDown(spans, down, 2, 0, rows);
        var items = new List<Element>(WpDocument.ToElements(before)) { new(CodeKind.TableStart, 2, new TableData(rows, null, Spans: spans, RowSpans: down)) };
        for (var row = 0; row < rows; row++)
        {
            if (row == 0) items.AddRange(WpDocument.ToElements(string.Join('\n', Enumerable.Range(0, leftLines).Select(n => "L" + n))));
            items.Add(new Element(CodeKind.Cell));
            items.AddRange(WpDocument.ToElements("R" + row));
            items.Add(new Element(CodeKind.Cell));
        }

        var doc = new WpDocument();
        doc.Load(items);
        return new DocumentLayout(doc, new FixedWidthMeasurer());
    }

    private static List<Line> Left(PageLayout page) => [.. page.Lines.Where(l => !l.Covered && l.BlockX < 100 && l.End > l.Start).OrderBy(l => l.Start)];

    [Fact]
    public void A_joined_cells_text_runs_down_its_rows_and_no_line_crosses_it()
    {
        var layout = Lay(rows: 3, leftLines: 3);
        var page = Assert.Single(layout.Pages);
        var rows = page.TableRows;

        Assert.Equal(3, rows.Count);
        // One line of the joined cell beside each row: the rows are no taller for it.
        Assert.All(rows, r => Assert.Equal(rows[0].Height, r.Height, 3));
        var left = Left(page);
        Assert.Equal(3, left.Count);
        Assert.True(left[0].Top < left[1].Top && left[1].Top < left[2].Top && left[2].Top > rows[2].Top - rows[2].Height);
        // Between the rows only the right column has a line.
        Assert.Equal([(rows[0].ColumnX(1), rows[0].ColumnX(2))], rows[0].LineSegments(above: false));
        Assert.Equal([(rows[1].ColumnX(1), rows[1].ColumnX(2))], rows[1].LineSegments(above: true));
        Assert.Equal([(rows[0].X, rows[0].ColumnX(2))], rows[0].LineSegments(above: true));
        Assert.Equal([(rows[2].X, rows[2].ColumnX(2))], rows[2].LineSegments(above: false));
    }

    [Fact]
    public void The_last_row_grows_to_hold_what_is_left()
    {
        var layout = Lay(rows: 2, leftLines: 8);
        var page = Assert.Single(layout.Pages);
        var last = page.TableRows[^1];

        Assert.True(last.Height > 5 * page.TableRows[0].Height - 20);
        Assert.All(Left(page), l => Assert.True(l.Top + l.Height <= last.Top + last.Height));
    }

    [Fact]
    public void A_joined_cell_carries_on_to_the_next_page()
    {
        var layout = Lay(rows: 50, leftLines: 50);

        Assert.Equal(2, layout.Pages.Count);
        var (first, second) = (layout.Pages[0], layout.Pages[1]);
        Assert.Equal(50, first.TableRows.Count + second.TableRows.Count);
        Assert.Equal(50, Left(first).Count + Left(second).Count);
        Assert.NotEmpty(Left(second));
        var height = new PageSetup().TextHeight * 72;
        Assert.All(first.Lines.Concat(second.Lines), l => Assert.True(l.Top >= 0 && l.Top + l.Height <= height + 0.001));
        // Each part is closed off at the page's edge.
        Assert.Null(first.TableRows[^1].JoinedBelow);
        Assert.Null(second.TableRows[0].JoinedAbove);
    }

    [Fact]
    public void Moving_down_goes_through_the_joined_cells_text_and_clicks_miss_covered_cells()
    {
        var layout = Lay(rows: 3, leftLines: 3);
        var first = Left(layout.Pages[0])[0];

        var down = layout.MoveVertical(first.Start + 1, 1);

        Assert.Equal(Left(layout.Pages[0])[1].Start, down);
        foreach (var row in layout.Pages[0].TableRows)
            Assert.Equal(0, layout.CellAt(layout.HitTest(0, row.X + 10, row.Top + row.Height / 2))!.Value.Cell);
    }
}
