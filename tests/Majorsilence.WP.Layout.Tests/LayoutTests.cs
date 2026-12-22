using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class LayoutTests
{
    // 12 pt text, 6 pt per character, 468 pt line: 78 characters fit.
    private static (WpDocument, DocumentLayout) Make(string text)
    {
        var d = WpDocument.FromText(text);
        return (d, new DocumentLayout(d, new FixedWidthMeasurer()));
    }

    private static string[] Lines(DocumentLayout l)
        => l.Pages.SelectMany(p => p.Lines).Select(x => string.Concat(x.Atoms.Select(a => a.Text)).TrimEnd()).ToArray();

    [Fact]
    public void Words_wrap_at_the_margin()
    {
        var words = string.Join(' ', Enumerable.Repeat("abcdefgh", 20));   // 9 chars per word with its space
        var (_, l) = Make(words);
        var lines = Lines(l);
        Assert.Equal(3, lines.Length);
        Assert.All(lines, x => Assert.True(x.Length <= 78));
        Assert.Equal(words, string.Join(' ', lines));
    }

    [Fact]
    public void An_outline_only_table_has_no_lines_between_its_rows()
    {
        var items = new List<Element> { new(CodeKind.TableStart, 1, new TableData(3, null, Borders: TableBorders.Outside)) };
        for (var i = 0; i < 3; i++) items.Add(new Element(CodeKind.Cell));
        var doc = WpDocument.FromText("");
        doc.Insert(0, items);

        var rows = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].TableRows;

        Assert.Equal([(true, false), (false, false), (false, true)], rows.Select(r => (r.HasLineAbove, r.HasLineBelow)));
    }

    [Fact]
    public void The_last_word_of_a_paragraph_wraps_too()
    {
        // 13 words of 6 characters and their spaces fill 77 of the 78 characters; the last word has no room.
        var words = string.Join(' ', Enumerable.Repeat("abcdef", 11)) + " last";
        var (_, l) = Make(words + "\nnext");
        var lines = Lines(l);
        Assert.Equal([words[..^5], "last", "next"], lines);
    }

    [Fact]
    public void A_hard_return_starts_a_new_paragraph_and_a_trailing_one_leaves_an_empty_line()
    {
        var (_, l) = Make("one\ntwo\n");
        Assert.Equal(["one", "two", ""], Lines(l));
        Assert.Equal(3, l.Paragraphs.Count);
    }

    [Fact]
    public void Centre_and_right_justification_move_the_line()
    {
        var (d, l) = Make("abcd");   // 24 pt wide
        Formatting.SetJustification(d, 0, 0, Justification.Center);
        Assert.Equal((468 - 24) / 2.0, l.Pages[0].Lines[0].Offset, 3);
        Formatting.SetJustification(d, 0, 0, Justification.Right);
        Assert.Equal(468 - 24, l.Pages[0].Lines[0].Offset, 3);
    }

    [Fact]
    public void Full_justification_fills_every_line_but_the_last()
    {
        var words = string.Join(' ', Enumerable.Repeat("abcdefgh", 20));
        var (d, l) = Make(words);
        Formatting.SetJustification(d, 0, 0, Justification.Full);
        var lines = l.Pages[0].Lines;
        var first = lines[0];
        var visible = first.Atoms.Where(a => a.Kind != AtomKind.Space || a != first.Atoms[^1]).ToList();
        var last = first.Atoms.Last(a => a.Kind != AtomKind.Space);
        Assert.Equal(468, last.X + last.Width, 3);
        var finalLine = lines[^1];
        var tail = finalLine.Atoms.Last(a => a.Kind != AtomKind.Space);
        Assert.True(tail.X + tail.Width < 468);
        _ = visible;
    }

    [Fact]
    public void Tabs_go_to_the_next_half_inch()
    {
        var (_, l) = Make("ab\tcd");
        var line = l.Pages[0].Lines[0];
        var cd = line.Atoms.Last();
        Assert.Equal(36, cd.X, 3);
    }

    [Fact]
    public void Lines_flow_onto_new_pages()
    {
        var text = string.Join('\n', Enumerable.Range(0, 120).Select(i => "line " + i));
        var (_, l) = Make(text);
        Assert.True(l.Pages.Count >= 2);
        var perPage = l.Pages[0].Lines.Count;
        Assert.InRange(perPage, 40, 60);
        Assert.Equal(0, l.Pages[1].Lines[0].Top);
        Assert.Equal(1, l.Pages[1].Lines[0].Page);
    }

    [Fact]
    public void A_hard_page_forces_a_new_page()
    {
        var d = WpDocument.FromText("a");
        d.Insert(1, Element.HPg);
        d.InsertText(2, "b");
        var l = new DocumentLayout(d, new FixedWidthMeasurer());
        Assert.Equal(2, l.Pages.Count);
        Assert.Equal("b", string.Concat(l.Pages[1].Lines[0].Atoms.Select(x => x.Text)));
    }

    [Fact]
    public void Caret_positions_follow_characters_and_round_trip_through_hit_testing()
    {
        var (d, l) = Make("hello world\nsecond");
        for (var i = 0; i <= d.Count; i++)
        {
            var c = l.Locate(i);
            var back = l.HitTest(c.Page, c.X, c.Top + c.Height / 2);
            Assert.Equal(i, back);
        }

        Assert.Equal(6 * 5, l.Locate(5).X, 3);
        Assert.Equal(0, l.Locate(12).X, 3);   // start of the second paragraph
    }

    [Fact]
    public void Bold_changes_split_atoms_but_not_words_for_wrapping()
    {
        var (d, l) = Make("abcdef");
        Formatting.ToggleAttribute(d, 2, 4, Attr.Bold);
        var atoms = l.Pages[0].Lines[0].Atoms;
        Assert.Equal(["ab", "cd", "ef"], atoms.Select(a => a.Text));
        Assert.True(atoms[1].Font.Bold);
        Assert.False(atoms[0].Font.Bold);
    }

    [Fact]
    public void Incremental_layout_equals_layout_from_scratch_after_random_edits()
    {
        var rnd = new Random(7);
        var d = WpDocument.FromText(string.Join('\n', Enumerable.Range(0, 30).Select(i => string.Join(' ', Enumerable.Repeat("word" + i, 40)))));
        var l = new DocumentLayout(d, new FixedWidthMeasurer());
        for (var step = 0; step < 300; step++)
        {
            var at = rnd.Next(0, d.Count + 1);
            switch (rnd.Next(5))
            {
                case 0: d.InsertText(at, "xyz abc "); break;
                case 1: d.Insert(at, Element.HRt); break;
                case 2 when d.Count > 4: d.Delete(Math.Min(at, d.Count - 3), 3); break;
                case 3: Formatting.ToggleAttribute(d, at, Math.Min(d.Count, at + 20), Attr.Bold); break;
                case 4 when d.CanUndo: d.Undo(); break;
            }

            if (step % 25 != 0) continue;
            var fresh = new DocumentLayout(d, new FixedWidthMeasurer());
            Assert.Equal(Lines(fresh), Lines(l));
            Assert.Equal(fresh.Paragraphs.Count, l.Paragraphs.Count);
            Assert.Equal(fresh.Pages.Count, l.Pages.Count);
        }
    }

    [Fact]
    public void Footnotes_are_numbered_collected_on_their_page_and_take_room_from_the_text()
    {
        var d = WpDocument.FromText("one\ntwo\nthree");
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        d.Insert(d.Count, new Element(CodeKind.Footnote, 0, "Second note"));
        d.Insert(3, new Element(CodeKind.Footnote, 0, "First note"));
        var page = layout.Pages[0];
        Assert.Equal(["1 First note", "2 Second note"], page.FootnoteLines);
        Assert.Equal(DocumentLayout.NoteSeparator + 2 * DocumentLayout.NoteLineHeight, page.FootnoteHeight, 3);
        var refs = page.Lines.SelectMany(l => l.Atoms).Where(a => a.State.Has(Attr.Superscript)).Select(a => a.Text).ToArray();
        Assert.Equal(["1", "2"], refs);

        // Enough lines to fill the page: the notes' room pushes the last lines onto page 2.
        var full = WpDocument.FromText(string.Join("\n", Enumerable.Range(0, 53).Select(i => "l" + i)));
        var fl = new DocumentLayout(full, new FixedWidthMeasurer());
        var perPage = fl.Pages[0].Lines.Count;
        full.Insert(1, new Element(CodeKind.Footnote, 0, "A note"));
        Assert.True(fl.Pages[0].Lines.Count < perPage);
    }

    [Fact]
    public void A_long_footnote_wraps_to_the_text_width()
    {
        var d = WpDocument.FromText("x");
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        d.Insert(1, new Element(CodeKind.Footnote, 0, string.Join(' ', Enumerable.Repeat("word", 60))));
        Assert.True(layout.Pages[0].FootnoteLines.Count >= 3);
        Assert.All(layout.Pages[0].FootnoteLines, t => Assert.True(t.Length * 4.5 <= 468 + 0.001));
    }

    [Fact]
    public void Tab_stops_follow_the_page_setups_interval()
    {
        var d = WpDocument.FromText("a\tb");
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        double B() => layout.Pages[0].Lines[0].Atoms.Last(a => a.Kind == AtomKind.Word).X;
        Assert.Equal(36, B(), 3);
        d.Page.TabInterval = 1.0;
        layout.Rebuild();
        Assert.Equal(72, B(), 3);
    }

    [Fact]
    public void Newspaper_columns_fill_down_then_across_then_onto_the_next_page()
    {
        var (d, l) = Make(string.Join("\n", Enumerable.Range(0, 120).Select(i => "line " + i)));
        d.Page.Columns = 2;
        d.Page.ColumnGap = 0.5;
        l.Rebuild();
        Assert.Equal((468 - 36) / 2.0, l.ColumnWidth, 3);
        var page0 = l.Pages[0].Lines;
        var perColumn = page0.Count(x => x.BlockX == 0);
        Assert.InRange(perColumn, 40, 54);                              // 648 pt of text height
        Assert.Equal(perColumn, page0.Count(x => x.BlockX > 0));
        Assert.Equal(l.ColumnWidth + 36, page0.First(x => x.BlockX > 0).BlockX, 3);
        Assert.Equal(0, page0.First(x => x.BlockX > 0).Top, 3);        // the second column starts at the top
        Assert.Equal(2, l.Pages.Count);                                 // 120 lines need more than one page of two columns
        // Clicking in the right-hand column lands on its text, not on the left column's line at the same height.
        var firstRight = page0.First(x => x.BlockX > 0);
        Assert.Equal(firstRight.Start, l.HitTest(0, firstRight.BlockX + 2, 3));
        Assert.Equal(0, l.HitTest(0, 2, 3));
    }

    [Fact]
    public void A_table_lays_cells_side_by_side_in_rows_as_tall_as_the_tallest_cell()
    {
        var d = new WpDocument();
        var items = new List<Element> { new(CodeKind.TableStart, 2, 2) };
        void Cell(string text) { items.AddRange(WpDocument.ToElements(text)); items.Add(new Element(CodeKind.Cell)); }
        Cell("a");
        Cell(string.Join(' ', Enumerable.Repeat("wrapping", 12)));   // wraps to several lines in a 234 pt cell
        Cell("c");
        Cell("d");
        d.Insert(0, items);
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        var page = layout.Pages[0];
        Assert.Equal(2, page.TableRows.Count);
        Assert.Equal(468 / 2.0, page.TableRows[0].CellWidth, 3);
        var a = page.Lines.First(l => l.Start == 1 || (l.Atoms.Count > 0 && l.Atoms[0].Text == "a"));
        var b = page.Lines.First(l => l.Atoms.Count > 0 && l.Atoms[0].Text == "wrapping");
        Assert.True(b.BlockX > a.BlockX + 200);
        Assert.Equal(a.Top, b.Top, 3);
        Assert.True(page.TableRows[0].Height > page.TableRows[1].Height);   // the first row holds the wrapped cell
        var c = page.Lines.First(l => l.Atoms.Count > 0 && l.Atoms[0].Text == "c");
        Assert.True(c.Top >= page.TableRows[0].Top + page.TableRows[0].Height - 0.001);
        Assert.Equal(new TableCell(0, 2, 2, 3), layout.CellAt(d.Count - 2));
        Assert.Null(layout.CellAt(d.Count));            // the paragraph after the table is outside it
        Assert.Equal(-1, layout.CellStart(0, 9));
        // Clicking in the second cell lands in its text.
        Assert.InRange(layout.HitTest(0, b.BlockX + 2, b.Top + 1), b.Start, b.End);
    }

    [Fact]
    public void Editing_text_in_a_table_cell_relays_out_following_cells_correctly()
    {
        var d = new WpDocument();
        d.Insert(0, new[] { new Element(CodeKind.TableStart, 2, 1), new Element(CodeKind.Cell), new Element(CodeKind.Cell) });
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        d.InsertText(1, "first");
        d.InsertText(d.Count - 1, "second");
        Assert.Equal(2, layout.Pages[0].Lines.Count(l => l.Atoms.Count > 0));
        Assert.Equal(1, layout.CellAt(d.Count - 2)!.Value.Cell);
        Assert.Equal(0, layout.CellAt(3)!.Value.Cell);
    }

    [Fact]
    public void A_picture_sits_on_the_baseline_and_makes_its_line_taller_and_a_rule_spans_the_line()
    {
        var d = WpDocument.FromText("ab");
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        var plain = layout.Pages[0].Lines[0].Height;
        d.Insert(1, new Element(CodeKind.Picture, 0, new PictureData([1], 100, 80)));
        var line = layout.Pages[0].Lines[0];
        var pic = line.Atoms.Single(a => a.Kind == AtomKind.Picture);
        Assert.Equal(100, pic.Width);
        Assert.True(line.Height > plain);
        Assert.True(line.Baseline >= 80);
        // Wider than the column: scaled down, keeping the shape.
        d.Insert(1, new Element(CodeKind.Picture, 0, new PictureData([2], 936, 468)));
        var big = layout.Pages[0].Lines.SelectMany(l => l.Atoms).Single(a => a.Picture?.Bytes[0] == 2);
        Assert.Equal(468, big.Width, 3);
        Assert.Equal(234, big.PictureHeight, 3);
        d.Insert(d.Count, new Element(CodeKind.HorizontalLine));
        var ruleLine = layout.Pages[0].Lines.Single(l => l.Atoms.Any(a => a.Kind == AtomKind.Rule));
        Assert.Single(ruleLine.Atoms);                                   // the rule has a line to itself
        Assert.Equal(468, ruleLine.Atoms[0].Width, 3);
    }

    [Fact]
    public void Endnotes_are_numbered_in_roman_and_listed_after_the_last_text()
    {
        var d = WpDocument.FromText("one two three");
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        d.Insert(3, new Element(CodeKind.Footnote, 1, "First endnote"));
        d.Insert(d.Count, new Element(CodeKind.Footnote, 1, "Second endnote"));
        d.Insert(1, new Element(CodeKind.Footnote, 0, "A footnote"));
        var page = layout.Pages[^1];
        Assert.Equal(["1 A footnote"], page.FootnoteLines);                        // endnotes do not count as footnotes
        Assert.Equal(["Endnotes", "i. First endnote", "ii. Second endnote"], page.EndnoteLines.Select(l => l.Text));
        var refs = page.Lines.SelectMany(l => l.Atoms).Where(a => a.State.Has(Attr.Superscript)).Select(a => a.Text).ToArray();
        Assert.Equal(["1", "i", "ii"], refs);
        var lastTextBottom = page.Lines.Max(l => l.Top + l.Height);
        Assert.True(page.EndnoteLines[0].Top > lastTextBottom);
    }

    [Fact]
    public void A_text_box_has_a_line_of_its_own_with_wrapped_text_and_a_position()
    {
        var d = WpDocument.FromText("before after");
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        d.Insert(7, new Element(CodeKind.TextBox, 2, new TextBoxData("one two three four five six seven eight nine ten", 1.5)));
        var lines = layout.Pages[0].Lines;
        var line = lines.Single(l => l.Atoms.Any(a => a.Kind == AtomKind.Box));
        var box = line.Atoms.Single(a => a.Kind == AtomKind.Box);
        Assert.Single(line.Atoms);                                   // nothing else on its line
        Assert.Equal(1.5 * 72, box.BoxWidth, 3);
        Assert.True(box.BoxLines!.Count > 1);                       // wrapped at the box's width
        Assert.Equal(box.Width - box.BoxWidth, box.BoxOffset, 3);   // right-aligned
        Assert.True(box.PictureHeight > box.BoxLines.Count * 10);
        Assert.True(lines.Count >= 3);                              // text before and after are on other lines
    }

    [Fact]
    public void A_table_with_its_own_column_widths_uses_them_and_shrinks_to_fit()
    {
        var d = new WpDocument();
        var items = new List<Element> { new(CodeKind.TableStart, 2, new TableData(1, null, [1.0, 3.0], TableBorders.Outside)) };
        foreach (var t in new[] { "a", "b" }) { items.AddRange(WpDocument.ToElements(t)); items.Add(new Element(CodeKind.Cell)); }
        d.Insert(0, items);
        var box = new DocumentLayout(d, new FixedWidthMeasurer()).Pages[0].TableRows[0];
        Assert.Equal([72.0, 216.0], box.ColumnWidths!);
        Assert.Equal(72.0, box.ColumnX(1));
        Assert.Equal(288.0, box.ColumnX(2));
        Assert.Equal(TableBorders.Outside, box.Borders);
        var wide = new WpDocument();
        wide.Insert(0, new[] { new Element(CodeKind.TableStart, 2, new TableData(1, null, [6.0, 6.0])), new Element(CodeKind.Cell), new Element(CodeKind.Cell) });
        Assert.Equal(468.0, new DocumentLayout(wide, new FixedWidthMeasurer()).Pages[0].TableRows[0].ColumnX(2), 3);   // squeezed to the text width
    }

    [Fact]
    public void Joined_cells_span_columns_fills_are_kept_and_header_rows_repeat_on_the_next_page()
    {
        var rows = 70;
        var spans = Enumerable.Repeat(1, rows * 3).ToArray();
        spans[0] = 2; spans[1] = 0;
        var fill = Enumerable.Repeat(-1, rows * 3).ToArray();
        fill[2] = 0xFFEE99;
        var items = new List<Element> { new(CodeKind.TableStart, 3, new TableData(rows, null, null, TableBorders.Grid, spans, fill, 1)) };
        for (var k = 0; k < rows * 3; k++) { items.AddRange(WpDocument.ToElements(k == 0 ? "joined" : "r" + k)); items.Add(new Element(CodeKind.Cell)); }
        var d = new WpDocument();
        d.Insert(0, items);
        var layout = new DocumentLayout(d, new FixedWidthMeasurer());
        var first = layout.Pages[0].TableRows[0];
        Assert.Equal([2, 0, 1], first.Spans!);
        Assert.Equal(0xFFEE99, first.Fill![2]);
        Assert.False(first.HasLineBefore(1));                       // no line inside the joined cell
        Assert.True(first.HasLineBefore(2));
        var joined = layout.Pages[0].Lines.First(l => l.Atoms.Any(a => a.Text == "joined"));
        Assert.Equal(468 / 3.0 * 2 - 2 * 4, joined.BlockWidth, 1);   // two columns wide, less the padding
        Assert.True(layout.Pages.Count > 1);
        Assert.Contains(layout.Pages[1].RepeatedLines, l => l.Atoms.Any(a => a.Text == "joined"));   // the header row again
        Assert.Equal(0, layout.Pages[1].TableRows[0].Top, 3);
        Assert.Equal([2, 0, 1], layout.Pages[1].TableRows[0].Spans!);
        Assert.DoesNotContain(layout.Pages[1].Lines, l => l.Atoms.Any(a => a.Text == "joined"));      // and never as a line to edit
    }
}
