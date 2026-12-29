using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;
using Xunit;

namespace Majorsilence.WP.Controls.Tests;

[Collection("process-wide UI state")]
public class DocumentViewTests
{
    private static (Form, DocumentView) Open(string text = "")
    {
        HeadlessRenderer.Use();
        var form = new Form { Width = 900, Height = 700, Text = "test" };
        var view = new DocumentView(WpDocument.FromText(text)) { Dock = DockStyle.Fill };
        form.Controls.Add(view);
        form.Show();
        view.Focus();
        return (form, view);
    }

    [Theory]
    [InlineData(1)]   // beside the text, lower than its line
    [InlineData(0)]   // in the line
    public void Clicking_a_picture_selects_it_so_that_it_can_be_deleted(int side)
    {
        var (form, view) = Open("some words here");
        view.Document.Insert(5, [new Element(CodeKind.Picture, side, new PictureData([1], 90, 60) { FloatDrop = 40 })]);
        view.CaretIndex = 0;
        var (x, y, h) = view.CaretPoint();
        var left = side == 1 ? x + 40 : x + 40 + 50;   // "some " is about 40 pixels wide
        var down = side == 1 ? y + (40 + 30) * 96 / 72.0 * view.Zoom : y + h / 2;
        HeadlessRenderer.Click(form, (int)left + HeadlessRenderer.ChromeOffset.Width, (int)down + HeadlessRenderer.ChromeOffset.Height);

        Assert.Equal((5, 6), view.Selection);
        HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        HeadlessRenderer.KeyDown(form, Keys.Delete);
        Assert.DoesNotContain(view.Document.Slice(0, view.Document.Count), e => e.Kind == CodeKind.Picture);
        Assert.Equal("some words here", view.Document.GetText());
    }

    [Fact]
    public void Typing_inserts_text_and_moves_the_caret()
    {
        var (form, view) = Open();
        HeadlessRenderer.TextInput(form, "Hello");
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        HeadlessRenderer.TextInput(form, "World");
        Assert.Equal("Hello\nWorld", view.Document.GetText());
        Assert.Equal(11, view.CaretIndex);
    }

#if FORMS_TEXT_INPUT
    [Fact]
    public void An_input_method_is_told_where_the_caret_is()
    {
        var (form, view) = Open();
        Assert.IsAssignableFrom<ITextInputControl>(view);
        var before = view.CaretPoint();

        HeadlessRenderer.TextInput(form, "\u65e5\u672c");

        Assert.True(view.AcceptsTextInput);
        Assert.True(view.CaretBounds.X > before.X);
        Assert.Equal(before.Y, view.CaretBounds.Y);
        Assert.Equal("\u65e5\u672c", view.Document.GetText());
    }
#endif

    [Fact]
    public void Arrows_home_end_and_backspace_edit()
    {
        var (form, view) = Open("abc def");
        view.CaretIndex = 7;
        HeadlessRenderer.KeyDown(form, Keys.Left);
        HeadlessRenderer.KeyDown(form, Keys.Back);
        Assert.Equal("abc df", view.Document.GetText());
        HeadlessRenderer.KeyDown(form, Keys.Home);
        Assert.Equal(0, view.CaretIndex);
        HeadlessRenderer.KeyDown(form, Keys.End);
        Assert.Equal(6, view.CaretIndex);
        HeadlessRenderer.KeyDown(form, Keys.Delete);   // nothing after the caret
        Assert.Equal("abc df", view.Document.GetText());
    }

    [Fact]
    public void Shift_arrow_selects_and_typing_replaces_the_selection()
    {
        var (form, view) = Open("hello world");
        view.CaretIndex = 0;
        for (var i = 0; i < 5; i++) Assert.True(view.HandleKey(Keys.Right, false, true, false));
        Assert.Equal((0, 5), view.Selection);
        Assert.Equal("hello", view.SelectedText);
        HeadlessRenderer.TextInput(form, "Howdy");
        Assert.Equal("Howdy world", view.Document.GetText());
        Assert.False(view.HasSelection);
    }

    [Fact]
    public void Ctrl_B_wraps_the_selection_in_bold_codes_and_undo_removes_them()
    {
        var (_, view) = Open("make bold");
        view.Select(5, 9);
        Assert.True(view.HandleKey(Keys.B, true, false, false));
        Assert.True(view.Document.StateAt(6).Has(Attr.Bold));
        Assert.False(view.Document.StateAt(0).Has(Attr.Bold));
        Assert.Equal("make bold", view.Document.GetText());
        view.Undo();
        Assert.Equal(9, view.Document.Count);
        Assert.False(view.Document.StateAt(6).Has(Attr.Bold));
    }

    [Fact]
    public void Up_and_down_keep_the_column_across_short_lines()
    {
        var (_, view) = Open("a long first line\nxy\nanother long line");
        view.CaretIndex = 12;   // inside the first line
        view.HandleKey(Keys.Down, false, false, false);
        Assert.Equal(20, view.CaretIndex);   // end of "xy"
        view.HandleKey(Keys.Down, false, false, false);
        Assert.InRange(view.CaretIndex, 29, 36);   // back near the original column
    }

    [Fact]
    public void Clicking_places_the_caret_where_the_text_is_drawn()
    {
        var (form, view) = Open("The quick brown fox");
        var c = view.TextLayout.Locate(10);
        var (cx, cy, ch) = view.CaretPoint();
        _ = (cx, cy, ch);
        view.CaretIndex = 10;
        var (x, y, h) = view.CaretPoint();
        view.CaretIndex = 0;
        HeadlessRenderer.Click(form, (int)x + HeadlessRenderer.ChromeOffset.Width, (int)(y + h / 2) + HeadlessRenderer.ChromeOffset.Height);
        Assert.Equal(10, view.CaretIndex);
        _ = c;
    }

    [Fact]
    public void The_page_renders_text_and_the_caret_lands_on_glyph_edges()
    {
        var (form, view) = Open("Hello world");
        view.CaretIndex = 11;
        var png = HeadlessRenderer.CapturePng(form, 900, 700);
        Assert.True(png.Length > 500);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
        // Ink checks need pixels; decode with Forms' own bitmap.
        var (x, y, h) = view.CaretPoint();
        view.CaretIndex = 0;
        var (x0, _, _) = view.CaretPoint();
        png = HeadlessRenderer.CapturePng(form, 900, 700);
        using var bmp0 = new Bitmap(new MemoryStream(png));
        // The capture includes the window's title bar and border: find where the control's grey background begins.
        var dy = 0;
        while (dy < 100 && !IsBackground(bmp0.GetPixel(10, dy))) dy++;
        var dx = 0;
        while (dx < 100 && !IsBackground(bmp0.GetPixel(dx, dy + 5))) dx++;
        int inkLeft = int.MaxValue, inkRight = -1;
        for (var py = (int)y + dy; py < (int)(y + h) + dy; py++)
            for (var px = 0; px < bmp0.Width - 20; px++)
            {
                var c = bmp0.GetPixel(px, py);
                if (px > x0 + dx - 6 && px < x0 + dx + 300 && c.R < 140 && c.G < 140 && c.B < 140) { inkLeft = Math.Min(inkLeft, px); inkRight = Math.Max(inkRight, px); }
            }

        Assert.True(inkRight > inkLeft, $"no text ink found: y={y} h={h} dx={dx} dy={dy} x0={x0}");
        // The ink starts at the caret for index 0, and the caret after the last character is just past the ink's right edge.
        Assert.True(Math.Abs(inkLeft - (x0 + dx)) <= 3, $"ink starts at {inkLeft}, caret 0 at {x0 + dx}");
        Assert.True(x + dx - inkRight is >= -2 and <= 6, $"ink ends at {inkRight}, caret at {x + dx}");
    }

    private static bool IsBackground(System.Drawing.Color c) => ViewColors.Paper.Desk is var d && (c.R, c.G, c.B) == (d.R, d.G, d.B);

    [Fact]
    public void Long_documents_scroll_and_zoom_changes_the_page_size()
    {
        var (_, view) = Open(string.Join('\n', Enumerable.Range(0, 300).Select(i => "Line " + i)));
        Assert.True(view.TextLayout.Pages.Count > 3);
        view.CaretIndex = view.Document.Count;
        var (_, y, _) = view.CaretPoint();
        Assert.InRange(y, 0, 700);   // scrolled so the caret is visible
        var before = view.CaretPoint().Height;
        view.Zoom = 2;
        Assert.True(view.CaretPoint().Height > before * 1.5);
    }

    [Fact]
    public void Find_selects_matches_and_replace_all_counts_them()
    {
        var (_, view) = Open("one two one three one");
        Assert.True(view.Find("one"));
        Assert.Equal((0, 3), view.Selection);
        Assert.True(view.FindNext());
        Assert.Equal((8, 11), view.Selection);
        Assert.Equal(3, view.ReplaceAll("one", "1"));
        Assert.Equal("1 two 1 three 1", view.Document.GetText());
        view.Undo();
        Assert.Equal("one two one three one", view.Document.GetText());
    }

    [Fact]
    public void Typeover_replaces_characters()
    {
        var (form, view) = Open("abcd");
        view.CaretIndex = 1;
        HeadlessRenderer.KeyDown(form, Keys.Insert);
        Assert.True(view.Typeover);
        HeadlessRenderer.TextInput(form, "XY");
        Assert.Equal("aXYd", view.Document.GetText());
    }

    [Fact]
    public void Two_pages_view_puts_pages_side_by_side_and_clicks_land_on_the_right_page()
    {
        var (form, view) = Open("first page");
        view.Document.Insert(view.Document.Count, Element.HPg);
        view.Document.InsertText(view.Document.Count, "second page");
        view.Zoom = 0.4;
        view.Mode = ViewMode.TwoPages;
        var secondStart = view.Document.GetText().IndexOf("second", StringComparison.Ordinal);
        view.CaretIndex = 0;
        var (x1, y1, _) = view.CaretPoint();
        view.CaretIndex = secondStart + 3;
        var (x2, y2, _) = view.CaretPoint();
        Assert.True(x2 > x1 + 100, $"second page should be to the right ({x1} vs {x2})");
        Assert.Equal(y1, y2, 1);   // same row
        view.CaretIndex = 0;
        HeadlessRenderer.Click(form, (int)x2 + 4, (int)y2 + 4);
        Assert.InRange(view.CaretIndex, secondStart, secondStart + "second page".Length);
    }

    [Fact]
    public void Spell_scan_finds_misspelled_words_through_formatting_codes_and_skips_acronyms_and_numbers()
    {
        var doc = WpDocument.FromText("The quick brwon fox. NASA saw 42 teh dogs.");
        Formatting.ToggleAttribute(doc, 10, 12, Attr.Bold);   // "br" bold, "won" not: still one word
        var found = SpellingScan.Find(doc, new Majorsilence.Forms.SpellCheck.SpellChecker());
        Assert.Equal(["brwon", "teh"], found.Select(w => w.Word));
        Assert.DoesNotContain(found, w => w.Word is "NASA" or "42");
    }

    [Fact]
    public void Replacing_a_misspelled_word_fixes_it_and_undo_restores_it()
    {
        var (_, view) = Open("a speling error");
        var word = Assert.Single(view.MisspelledWords);
        Assert.Equal("speling", word.Word);
        view.ReplaceWord(word, "spelling");
        Assert.Equal("a spelling error", view.Document.GetText());
        Assert.Empty(view.MisspelledWords);
        view.Undo();
        Assert.Equal("a speling error", view.Document.GetText());
        view.SpellCheckAsYouGo = false;
        Assert.Empty(view.MisspelledWords);
    }

    private static void TypeKeys(Form form, string text)
    {
        foreach (var c in text) HeadlessRenderer.TextInput(form, c.ToString());
    }

    [Fact]
    public void QuickCorrect_fixes_typos_capitals_and_quotes_as_you_type()
    {
        var (form, view) = Open();
        TypeKeys(form, "teh cat. i said \"hi\" and it's TWo dont ");
        Assert.Equal("The cat. I said \u201Chi\u201D and it\u2019s Two don't ", view.Document.GetText());
        Assert.Equal(view.Document.Count, view.CaretIndex);
        view.Undo();
        Assert.DoesNotContain("don't", view.Document.GetText(), StringComparison.Ordinal);
    }

    [Fact]
    public void QuickCorrect_can_be_turned_off_and_leaves_pasted_text_alone()
    {
        var (form, view) = Open();
        HeadlessRenderer.TextInput(form, "teh ");
        Assert.Equal("teh ", view.Document.GetText());
        view.QuickCorrectEnabled = false;
        TypeKeys(form, "teh ");
        Assert.Equal("teh teh ", view.Document.GetText());
    }

    [Fact]
    public void Make_it_fit_shrinks_margins_until_the_page_count_is_reached_or_gives_up_unchanged()
    {
        var (_, view) = Open(string.Join("\n", Enumerable.Range(0, 49).Select(i => "Line " + i)));
        var before = view.TextLayout.Pages.Count;
        Assert.True(before >= 2);
        var lastLine = view.TextLayout.Pages[^1].Lines.Count; var firstLines = view.TextLayout.Pages[0].Lines.Count;
        Assert.True(view.MakeItFit(before - 1), $"before={before} first={firstLines} last={lastLine} after={view.TextLayout.Pages.Count} top={view.Document.Page.Top}");
        Assert.True(view.TextLayout.Pages.Count <= before - 1);
        Assert.True(view.Document.Page.Top < 1.0);
        var (_, tooMany) = Open(string.Join("\n", Enumerable.Range(0, 400).Select(i => "Line " + i)));
        var margin = tooMany.Document.Page.Top;
        Assert.False(tooMany.MakeItFit(1));
        Assert.Equal(margin, tooMany.Document.Page.Top);
    }

    [Fact]
    public void Bullets_and_numbering_mark_each_selected_paragraph_and_toggle_off()
    {
        var (_, view) = Open("one\ntwo\nthree");
        view.SelectAll();
        view.ToggleList(false);
        Assert.Equal("\u2022one\n\u2022two\n\u2022three", view.Document.GetText());
        Assert.Equal(3, Enumerable.Range(0, view.Document.Count).Count(i => view.Document[i].Kind == CodeKind.Indent));
        view.ToggleList(true);   // bullets -> numbers
        Assert.Equal("1.one\n2.two\n3.three", view.Document.GetText());
        view.ToggleList(true);   // numbers -> plain
        Assert.Equal("one\ntwo\nthree", view.Document.GetText());
        Assert.DoesNotContain(Enumerable.Range(0, view.Document.Count), i => view.Document[i].Kind == CodeKind.Indent);
        view.Undo();
        Assert.Equal("1.one\n2.two\n3.three", view.Document.GetText());
    }

    // The element index of the nth character (text indices ignore codes).
    private static int ElementIndex(DocumentView view, int textIndex)
    {
        var seen = 0;
        for (var i = 0; i < view.Document.Count; i++)
        {
            if (!view.Document[i].IsChar) continue;
            if (seen == textIndex) return i;
            seen++;
        }

        return view.Document.Count;
    }

    [Fact]
    public void QuickFormat_copies_attributes_and_applies_them_to_other_text()
    {
        var (_, view) = Open("Bold word and plain text and mixed");
        view.Select(0, 4);
        view.ToggleAttribute(Attr.Bold);
        view.ToggleAttribute(Attr.Italic);
        view.CopyFormat();
        Assert.True(view.HasCopiedFormat);
        var plain = ElementIndex(view, view.Document.GetText().IndexOf("plain", StringComparison.Ordinal));
        view.Select(plain, plain + 5);
        view.ApplyFormat();
        var at = view.Document.StateAt(ElementIndex(view, view.Document.GetText().IndexOf("plain", StringComparison.Ordinal) + 2));
        Assert.True(at.Has(Attr.Bold), "bold not applied");
        Assert.True(at.Has(Attr.Italic));
        Assert.False(view.Document.StateAt(ElementIndex(view, view.Document.GetText().IndexOf("plain", StringComparison.Ordinal) + 8)).Has(Attr.Bold));   // " text" after the selection is untouched

        // Copy plain format from "and": applying it removes bold and italic again, even over mixed text.
        view.Select(ElementIndex(view, 9), ElementIndex(view, 12));
        view.CopyFormat();
        view.Select(0, ElementIndex(view, 20));
        view.ApplyFormat();
        for (var i = 0; i < ElementIndex(view, 20); i++) Assert.False(view.Document.StateAt(i).Has(Attr.Bold) || view.Document.StateAt(i).Has(Attr.Italic), "index " + i);
    }

    [Fact]
    public void Styles_format_whole_paragraphs_and_can_be_saved_from_text()
    {
        var (_, view) = Open("A heading\nBody one\nBody two");
        view.CaretIndex = 3;                         // inside the first paragraph, no selection
        view.SelectAll();
        Assert.False(view.ApplyStyle("No such style"));
        view.CaretIndex = 3;
        Assert.True(view.ApplyStyle("Title"));
        var first = view.Document.StateAt(ElementIndex(view, 4));
        Assert.True(first.Has(Attr.Bold));
        Assert.Equal(20, first.FontSize);
        Assert.Equal(Justification.Center, first.Justification);
        Assert.False(view.Document.StateAt(ElementIndex(view, 14)).Has(Attr.Bold));   // second paragraph untouched
        Assert.Equal("A heading\nBody one\nBody two", view.Document.GetText());

        // Save the formatted first paragraph as a new style and use it on the last paragraph.
        view.Select(0, ElementIndex(view, 9));
        view.SaveStyle("My title");
        Assert.True(view.Document.Styles.ContainsKey("My title"));
        view.CaretIndex = view.Document.Count - 2;
        Assert.True(view.ApplyStyle("My title"));
        Assert.True(view.Document.StateAt(ElementIndex(view, 24)).Has(Attr.Bold));
        view.Undo();
        Assert.False(view.Document.StateAt(ElementIndex(view, 24)).Has(Attr.Bold));
    }

    [Fact]
    public void Tables_can_be_created_navigated_extended_protected_and_deleted()
    {
        var (form, view) = Open("before");
        view.CaretIndex = view.Document.Count;
        view.InsertTable(2, 2);
        Assert.NotNull(view.TextLayout.CellAt(view.CaretIndex));
        Assert.Equal(0, view.TextLayout.CellAt(view.CaretIndex)!.Value.Cell);
        TypeKeysTo(form, "A");
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        TypeKeysTo(form, "B");
        Assert.Equal(1, view.TextLayout.CellAt(view.CaretIndex)!.Value.Cell);
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        TypeKeysTo(form, "D");
        Assert.Equal(3, view.TextLayout.CellAt(view.CaretIndex)!.Value.Cell);

        // Tab from the last cell adds a row.
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        var cell = view.TextLayout.CellAt(view.CaretIndex)!.Value;
        Assert.Equal(3, cell.Rows);
        Assert.Equal(4, cell.Cell);

        // Backspace at the start of a cell cannot eat the previous cell's end.
        var cells = Enumerable.Range(0, view.Document.Count).Count(i => view.Document[i].Kind == CodeKind.Cell);
        HeadlessRenderer.KeyDown(form, Keys.Back);
        HeadlessRenderer.KeyDown(form, Keys.Back);
        Assert.Equal(cells, Enumerable.Range(0, view.Document.Count).Count(i => view.Document[i].Kind == CodeKind.Cell));
        view.SelectAll();
        HeadlessRenderer.KeyDown(form, Keys.Delete);   // deleting everything keeps the structure
        Assert.Equal(cells, Enumerable.Range(0, view.Document.Count).Count(i => view.Document[i].Kind == CodeKind.Cell));
        Assert.DoesNotContain("A", view.Document.GetText(), StringComparison.Ordinal);

        Assert.True(view.DeleteTable());
        Assert.Equal(0, Enumerable.Range(0, view.Document.Count).Count(i => view.Document[i].Kind is CodeKind.Cell or CodeKind.TableStart));
        Assert.True(HeadlessRenderer.CapturePng(form, 900, 700).Length > 1000);
    }

    private static void TypeKeysTo(Form form, string text)
    {
        foreach (var c in text) HeadlessRenderer.TextInput(form, c.ToString());
    }

    [Fact]
    public void Outline_numbers_follow_levels_continue_on_enter_and_end_on_an_empty_item()
    {
        var (form, view) = Open("Intro\nSecond\nThird");
        view.SelectAll();
        view.ToggleOutline();
        string Labels() => string.Join(" ", view.TextLayout.Pages[0].Lines.SelectMany(l => l.Atoms).Where(a => a.Kind == AtomKind.Word && a.Start >= 0 && view.Document[a.Start].Kind == CodeKind.ParaNumber).Select(a => a.Text));
        Assert.Equal("I. II. III.", Labels());
        view.CaretIndex = ElementIndexAfterNumber(view, 1);
        HeadlessRenderer.KeyDown(form, Keys.Tab);                // demote "Second"
        Assert.Equal("I. A. II.", Labels());
        view.CaretIndex = view.Document.Count;
        HeadlessRenderer.KeyDown(form, Keys.Enter);              // a new numbered paragraph
        Assert.Equal("I. A. II. III.", Labels());
        HeadlessRenderer.KeyDown(form, Keys.Enter);              // empty item: the outline ends
        Assert.Equal("I. A. II.", Labels());
        view.Select(0, view.Document.Count);
        view.ToggleOutline();
        Assert.DoesNotContain(Enumerable.Range(0, view.Document.Count), i => view.Document[i].Kind == CodeKind.ParaNumber);
    }

    private static int ElementIndexAfterNumber(DocumentView view, int paragraph)
    {
        var seen = 0;
        for (var i = 0; i < view.Document.Count; i++)
            if (view.Document[i].Kind == CodeKind.ParaNumber)
            {
                if (seen == paragraph) return i + 1;
                seen++;
            }

        return 0;
    }

    [Fact]
    public void Find_Code_finds_wraps_replaces_and_deletes_codes()
    {
        var (_, view) = Open("one two three");
        view.Select(0, 3);
        view.ToggleAttribute(Attr.Bold);
        view.Select(8, 13);
        view.ToggleAttribute(Attr.Bold);
        var bold = CodeSearch.Codes.Single(c => c.Label == "Bold");
        var italic = CodeSearch.Codes.Single(c => c.Label == "Italic");
        var first = CodeSearch.Find(view.Document, bold, 0, false);
        Assert.Equal(CodeKind.AttrOn, view.Document[first].Kind);
        var second = CodeSearch.Find(view.Document, bold, first + 1, false);
        Assert.True(second > first);
        Assert.Equal(first, CodeSearch.Find(view.Document, bold, view.Document.Count, false));   // wraps round
        Assert.Equal(-1, CodeSearch.Find(view.Document, italic, 0, false));

        Assert.True(bold.CanReplaceWith(italic));
        Assert.False(bold.CanReplaceWith(CodeSearch.Codes.Single(c => c.Label == "Tab")));
        Assert.Equal(4, CodeSearch.ReplaceAll(view.Document, bold, italic));                  // two pairs
        Assert.False(view.Document.StateAt(ElementIndex(view, 1)).Has(Attr.Bold));
        Assert.True(view.Document.StateAt(ElementIndex(view, 1)).Has(Attr.Italic));
        Assert.Equal(0, CodeSearch.ReplaceAll(view.Document, bold, null));
        Assert.Equal(4, CodeSearch.ReplaceAll(view.Document, italic, null));
        Assert.Equal("one two three", view.Document.GetText());
        Assert.DoesNotContain(Enumerable.Range(0, view.Document.Count), i => !view.Document[i].IsChar);
    }

    [Fact]
    public void Guidelines_change_what_is_drawn()
    {
        var (form, view) = Open("text");
        var plain = HeadlessRenderer.CapturePng(form, 900, 700);
        view.ShowGuidelines = true;
        view.Document.Page.Columns = 2;
        view.ApplyPageSetup();
        var guided = HeadlessRenderer.CapturePng(form, 900, 700);
        Assert.False(plain.AsSpan().SequenceEqual(guided));
    }

    [Fact]
    public void Typing_after_a_click_past_the_end_of_a_line_fills_the_gap_with_tabs()
    {
        var (form, view) = Open("Name");
        view.CaretIndex = 4;
        var (x, y, h) = view.CaretPoint();
        // A click about two inches to the right of the end of the line.
        HeadlessRenderer.Click(form, (int)(x + 2 * 96 * view.Zoom) + HeadlessRenderer.ChromeOffset.Width, (int)(y + h / 2) + HeadlessRenderer.ChromeOffset.Height);
        Assert.Equal(4, view.CaretIndex);
        HeadlessRenderer.TextInput(form, "X");
        Assert.Equal(CodeKind.Tab, view.Document[4].Kind);
        Assert.True(Enumerable.Range(0, view.Document.Count).Count(i => view.Document[i].Kind == CodeKind.Tab) >= 2);
        Assert.Equal("NameX", view.Document.GetText().Replace("\t", ""));
        view.ShadowCursor = false;
        view.CaretIndex = view.Document.Count;
        HeadlessRenderer.TextInput(form, "Y");
        Assert.EndsWith("XY", view.Document.GetText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Clicking_the_ruler_sets_a_tab_stop_and_dragging_it_off_removes_it()
    {
        var (_, view) = Open("text");
        var ruler = new RulerControl(view) { Width = 900 };
        var (pageLeft, ppi, l, _) = view.RulerMetrics();
        var x = (int)(pageLeft + (l + 1.5) * ppi);
        void Send(string handler, int px, int py)
        {
            var args = new MouseEventArgs(MouseButtons.Left, 1, px, py, 0);
            typeof(RulerControl).GetMethod(handler, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(ruler, [args]);
        }

        Send("OnMouseDown", x, 15);
        Send("OnMouseUp", x, 15);
        Assert.Equal([1.5], view.Document.Page.TabStops);
        Send("OnMouseDown", x, 15);                // on the stop: drag it
        Send("OnMouseMove", x + (int)(0.5 * ppi), 15);
        Send("OnMouseUp", x + (int)(0.5 * ppi), 15);
        Assert.Equal([2.0], view.Document.Page.TabStops);
        var x2 = (int)(pageLeft + (l + 2.0) * ppi);
        Send("OnMouseDown", x2, 15);
        Send("OnMouseUp", x2, 80);                 // released below the ruler: removed
        Assert.Empty(view.Document.Page.TabStops);
    }

    [Fact]
    public void Paragraphs_are_indented_to_tab_stops_with_the_first_line_apart()
    {
        var (_, view) = Open("one\ntwo");
        view.CaretIndex = 1;
        List<CodeKind> Codes() => [.. view.Document.Slice(0, view.Document.Count).TakeWhile(e => !e.IsChar).Select(e => e.Kind)];

        view.SetParagraphIndent(1.1, 0.4);          // to the nearest stops: 1 and 0.5

        Assert.Equal((1.0, 0.5), view.ParagraphIndent());
        Assert.Equal([CodeKind.Indent, CodeKind.Indent, CodeKind.BackTab], Codes());
        Assert.Equal('n', view.Document[view.CaretIndex].Value);
        view.SetParagraphIndent(0.5, 1);
        Assert.Equal([CodeKind.Indent, CodeKind.Tab], Codes());
        view.SetParagraphIndent(0, 0);
        Assert.Empty(Codes());
        Assert.Equal(1, view.CaretIndex);
        view.Undo();
        Assert.Equal((0.5, 1.0), view.ParagraphIndent());
        view.CaretIndex = view.Document.Count;
        Assert.Equal((0.0, 0.0), view.ParagraphIndent());
    }

    [Fact]
    public void Dragging_an_indent_marker_on_the_ruler_indents_the_paragraph()
    {
        var (_, view) = Open("text");
        var ruler = new RulerControl(view) { Width = 900 };
        var (pageLeft, ppi, l, _) = view.RulerMetrics();
        int X(double inches) => (int)(pageLeft + (l + inches) * ppi);
        void Drag(double from, double to, int y)
        {
            foreach (var (handler, at) in new[] { ("OnMouseDown", from), ("OnMouseMove", to), ("OnMouseUp", to) })
                typeof(RulerControl).GetMethod(handler, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(ruler, [new MouseEventArgs(MouseButtons.Left, 1, X(at), y, 0)]);
        }

        Drag(0, 1, 20);                             // the bottom marker: the whole paragraph
        Assert.Equal((1.0, 1.0), view.ParagraphIndent());
        Drag(1, 1.5, 10);                           // the one under the margin marker: the first line
        Assert.Equal((1.0, 1.5), view.ParagraphIndent());
        Drag(1, 0.5, 20);                           // the first line goes with the rest
        Assert.Equal((0.5, 1.0), view.ParagraphIndent());
        Assert.Empty(view.Document.Page.TabStops);
        Assert.Equal(1.0, view.Document.Page.Left);
    }

    [Fact]
    public void A_text_box_is_inserted_found_at_the_caret_and_edited()
    {
        var (_, view) = Open("Some text");
        view.CaretIndex = 4;
        view.InsertTextBox("Boxed words", 2, Justification.Center);
        var at = view.TextBoxNearCaret();
        Assert.True(at >= 0 && view.Document[at].Kind == CodeKind.TextBox);
        view.EditTextBox(at, "New words", 3, Justification.Right);
        var data = (TextBoxData)view.Document[at].Data!;
        Assert.Equal(("New words", 3.0, 2), (data.Text, data.Width, view.Document[at].Value));
    }

    [Fact]
    public void Table_format_sets_widths_and_borders_and_survives_a_new_row()
    {
        var (_, view) = Open("x");
        view.CaretIndex = view.Document.Count;
        Assert.Null(view.TableFormat());
        view.InsertTable(1, 2);
        Assert.True(view.SetTableFormat([2.0, 4.0], TableBorders.None));
        Assert.False(view.SetTableFormat([2.0], TableBorders.None));
        view.InsertTableRow();
        var format = view.TableFormat()!.Value;
        Assert.Equal([2.0, 4.0], format.Widths);
        Assert.Equal(TableBorders.None, format.Borders);
        Assert.Equal(2, view.Document[Enumerable.Range(0, view.Document.Count).First(i => view.Document[i].Kind == CodeKind.TableStart)].TableRows);
    }

    [Fact]
    public void Cells_can_be_joined_split_filled_given_header_rows_and_summed()
    {
        var (form, view) = Open("x");
        view.CaretIndex = view.Document.Count;
        view.InsertTable(3, 2);
        TypeKeysTo(form, "10");
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        TypeKeysTo(form, "5");
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        TypeKeysTo(form, "20");
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        HeadlessRenderer.KeyDown(form, Keys.Tab);   // to cell 4, under "20"
        Assert.True(view.CalculateCell("=SUM(ABOVE)", out var total));
        Assert.Equal("30", total);                   // 20 and 10 above it
        Assert.False(view.CalculateCell("SUM(NOWHERE)", out _));
        Assert.False(view.SplitCell());
        Assert.True(view.SetTableFill(TableScope.Row, 0x00FF00));
        Assert.True(view.SetHeaderRows(1));
        Assert.Equal(1, view.TableHeaderRows);
        var start = Enumerable.Range(0, view.Document.Count).First(i => view.Document[i].Kind == CodeKind.TableStart);
        Assert.Equal(0x00FF00, view.Document[start].TableDef.FillOf(4));
        Assert.Equal(-1, view.Document[start].TableDef.FillOf(0));
        view.CaretIndex = start + 1;
        Assert.True(view.JoinCellRight());
        Assert.Equal(2, view.Document[start].TableDef.SpanOf(0));
        Assert.Equal(0, view.Document[start].TableDef.SpanOf(1));
        Assert.False(view.JoinCellRight());          // the row has no cell left to take
        Assert.True(view.SplitCell());
        Assert.Equal(1, view.Document[start].TableDef.SpanOf(1));
    }

    [Fact]
    public void A_cell_joined_down_the_rows_is_passed_over_grown_and_split()
    {
        var (_, view) = Open("");
        var items = new List<Element> { new(CodeKind.TableStart, 2, new TableData(3, null, Spans: [1, 1, 1, 1, 1, 1], RowSpans: [3, 1, 0, 1, 0, 1])) };
        foreach (var text in new[] { "a", "b", "", "d", "", "f" })
        {
            items.AddRange(WpDocument.ToElements(text));
            items.Add(new Element(CodeKind.Cell));
        }

        view.Document.Insert(0, items);
        TableData Table() => view.Document[0].TableDef;
        int At(char c) => Enumerable.Range(0, view.Document.Count).First(i => view.Document[i].IsChar && view.Document[i].Value == c);

        view.CaretIndex = At('b') + 1;
        view.MoveToCell(1);
        Assert.Equal(At('d'), view.CaretIndex);            // past the covered cell
        view.MoveToCell(-1);
        Assert.Equal(At('b'), view.CaretIndex);
        view.CaretIndex = At('b') + 1;
        view.HandleKey(Keys.Right, false, false, false);
        Assert.Equal(At('d'), view.CaretIndex);
        Assert.False(view.JoinCellRight());

        // A row put in beside the joined cell goes below the whole of it.
        view.CaretIndex = At('a');
        Assert.True(view.InsertTableRow());
        Assert.Equal([3, 1, 0, 1, 0, 1, 1, 1], Table().RowSpans!);

        // One put in part way down makes the joined cell a row taller.
        view.CaretIndex = At('d');
        Assert.True(view.InsertTableRow());
        Assert.Equal([4, 1, 0, 1, 0, 1, 0, 1, 1, 1], Table().RowSpans!);

        view.CaretIndex = At('a');
        Assert.True(view.SplitCell());
        Assert.Null(Table().RowSpans);
        Assert.Equal(5, Table().Rows);
    }

    [Fact]
    public void Rows_and_columns_are_added_joined_and_deleted_from_the_caret_and_undone_in_one_step()
    {
        var (_, view) = Open("");
        view.InsertTable(2, 2);
        view.TypeText("a");
        TableData Table() => view.Document[0].TableDef;

        Assert.True(view.InsertTableColumn());
        view.TypeText("b");
        Assert.Equal(3, view.Document[0].Value);
        Assert.True(view.JoinCellDown());
        Assert.Equal([1, 2, 1, 1, 0, 1], Table().RowSpans!);
        Assert.True(view.DeleteTableRow());
        Assert.Equal(1, Table().Rows);
        view.Document.Undo();
        Assert.Equal(2, Table().Rows);
        view.CaretIndex = Enumerable.Range(0, view.Document.Count).First(i => view.Document[i].IsChar && view.Document[i].Value == 'b');
        Assert.True(view.DeleteTableColumn());
        Assert.Equal(2, view.Document[0].Value);
        Assert.Equal("a", view.Document.GetText().Trim());

        // The last column takes the table with it.
        Assert.True(view.DeleteTableColumn());
        Assert.True(view.DeleteTableColumn());
        Assert.DoesNotContain(view.Document.Slice(0, view.Document.Count), e => e.Kind is CodeKind.TableStart or CodeKind.Cell);
    }

    [Fact]
    public void A_notes_text_is_changed_from_beside_it_in_one_undo_step()
    {
        var (_, view) = Open("word");
        view.CaretIndex = 4;
        view.InsertFootnote("first", endnote: true);
        var at = view.NoteNearCaret();
        Assert.Equal(4, at);

        view.EditNote(at, "  second ");
        Assert.Equal("second", view.Document[at].NoteText);
        Assert.Equal(1, view.Document[at].Value);       // still an endnote
        view.EditNote(at, "   ");
        Assert.Equal("second", view.Document[at].NoteText);
        view.Document.Undo();
        Assert.Equal("first", view.Document[at].NoteText);
    }

    // A list as it reads: a tab stands for the indent after each marker.
    private static string ListText(DocumentView view)
        => string.Concat(view.Document.Slice(0, view.Document.Count).Select(e => e.IsChar ? ((char)e.Value).ToString() : e.Kind == CodeKind.HardReturn ? "/" : e.Kind == CodeKind.Indent ? " " : ""));

    [Fact]
    public void Enter_carries_a_numbered_list_on_and_ends_it_on_an_empty_item()
    {
        var (form, view) = Open("a");
        view.ToggleList(numbered: true);
        view.CaretIndex = view.Document.Count;
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        HeadlessRenderer.TextInput(form, "b");
        Assert.Equal("1. a/2. b", ListText(view));
        view.Document.Undo();
        view.Document.Undo();
        Assert.Equal("1. a", ListText(view));

        view.CaretIndex = view.Document.Count;
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        HeadlessRenderer.TextInput(form, "after");
        Assert.Equal("1. a/after", ListText(view));
    }

    [Fact]
    public void Numbers_follow_items_that_are_added_removed_and_taken_out_of_the_list()
    {
        var (form, view) = Open("a\nb\nc");
        view.SelectAll();
        view.ToggleList(numbered: true);
        int After(char c) => Enumerable.Range(0, view.Document.Count).First(i => view.Document[i].IsChar && view.Document[i].Value == c) + 1;

        view.CaretIndex = After('a');
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        HeadlessRenderer.TextInput(form, "x");
        Assert.Equal("1. a/2. x/3. b/4. c", ListText(view));

        // Delete at the end of an item joins the next one to it, without its marker.
        view.CaretIndex = After('a');
        view.DeleteForward();
        Assert.Equal("1. ax/2. b/3. c", ListText(view));
        view.Document.Undo();
        Assert.Equal("1. a/2. x/3. b/4. c", ListText(view));

        // Backspace just after a marker takes that paragraph out; the rest carry on from its number.
        view.CaretIndex = After('x') - 1;
        view.Backspace();
        Assert.Equal("1. a/x/2. b/3. c", ListText(view));

        view.Select(After('a'), After('b'));
        view.Backspace();
        Assert.Equal("1. a/2. c", ListText(view));
    }

    [Fact]
    public void Numbers_stay_in_order_past_nine_and_when_an_item_is_pasted_at_the_top()
    {
        var (form, view) = Open("a\nb\nc\nd\ne\nf\ng\nh\ni");
        view.SelectAll();
        view.ToggleList(numbered: true);
        view.CaretIndex = view.Document.Count;
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        HeadlessRenderer.TextInput(form, "j");
        Assert.EndsWith("9. i/10. j", ListText(view), StringComparison.Ordinal);

        // The first item copied, with its number, and put in front of itself.
        view.Select(0, view.Document.ParagraphEnd(0) + 1);
        view.Copy();
        view.CaretIndex = 0;
        view.Paste();
        Assert.StartsWith("1. a/2. a/3. b", ListText(view), StringComparison.Ordinal);
    }

    [Fact]
    public void Copy_puts_plain_rtf_and_html_on_the_clipboard_and_paste_brings_the_formatting_back()
    {
        var (_, view) = Open("Say hello world");
        view.Select(4, 9);
        view.ToggleAttribute(Attr.Bold);
        view.Select(5, 10);   // past the [Bold] code, up to the [Bold off]
        view.Copy();
        Assert.Equal("hello", Clipboard.GetText());
        Assert.Contains("\\b", Clipboard.GetText(TextDataFormat.Rtf));
        Assert.Contains("<b>", Clipboard.GetText(TextDataFormat.Html));
        view.CaretIndex = view.Document.Count;
        view.Paste();
        Assert.EndsWith("hello", view.Document.GetText());
        Assert.True(view.Document.StateAt(view.Document.Count - 1).Has(Attr.Bold));   // the pasted word is bold
        Assert.False(view.Document.StateAt(view.Document.Count).Has(Attr.Bold));      // and the text after it is not
    }

    [Fact]
    public void Paste_of_html_or_rtf_from_another_program_brings_its_formatting_but_plain_text_does_not()
    {
        var (_, view) = Open("A ");
        view.CaretIndex = 2;
        Clipboard.SetText("one");
        Clipboard.SetText("<p>one <i>two</i></p>", TextDataFormat.Html);
        view.Paste();
        Assert.EndsWith("one two", view.Document.GetText());
        Assert.True(view.Document.StateAt(view.Document.Count - 1).Has(Attr.Italic));
        Clipboard.SetText("{\\rtf1 {\\b bold}}", TextDataFormat.Rtf);
        view.CaretIndex = view.Document.Count;
        view.Paste();
        Assert.EndsWith("bold", view.Document.GetText());
        Clipboard.SetText("plain only");
        view.CaretIndex = view.Document.Count;
        view.Paste();
        Assert.EndsWith("plain only", view.Document.GetText());
        Assert.False(view.Document.StateAt(view.Document.Count).Has(Attr.Bold));
    }

    [Fact]
    public void Paragraphs_sort_by_text_or_number_ascending_or_descending_keeping_their_codes()
    {
        var (_, view) = Open("pear\nApple\n10 b\n9 a\nfig");
        view.Document.Insert(0, new[] { Element.On(Attr.Bold) });
        view.Document.Insert(5, new[] { Element.Off(Attr.Bold) });   // "pear" is bold
        view.SelectAll();
        Assert.Equal(5, view.SortParagraphs(false, false));
        Assert.Equal("10 b\n9 a\nApple\nfig\npear", view.Document.GetText());
        Assert.True(view.Document.StateAt(view.Document.GetText().Length - 1).Has(Attr.Bold));   // pear's bold went with it
        view.SelectAll();
        view.SortParagraphs(false, true);
        Assert.StartsWith("Apple\nfig\npear\n9 a\n10 b", view.Document.GetText());
        view.SelectAll();
        view.SortParagraphs(true, false);
        Assert.StartsWith("pear\nfig\nApple\n9 a\n10 b", view.Document.GetText());
        Assert.Equal(0, Open("single").Item2.SortParagraphs(false, false));
    }

    [Fact]
    public void A_drawing_is_rendered_to_a_png_with_its_colours()
    {
        HeadlessRenderer.Use();
        byte[] wpg = [0x0F, 6, 1, 0, 0x60, 0x09, 0xB0, 0x04, 0x01, 2, 1, 4, 0x07, 8, 0, 0, 0, 0, 0xB0, 0x04, 0xB0, 0x04, 0x10, 0, 0, 0, 0, 0];

        var png = DrawingRenderer.ToPng(new PictureData(wpg, 144, 72));

        Assert.NotNull(png);
        using var image = new Bitmap(new MemoryStream(png));
        Assert.Equal((400, 200), (image.Width, image.Height));
        var left = image.GetPixel(100, 100);
        Assert.Equal((0x7F, 0, 0), ((int)left.R, (int)left.G, (int)left.B));   // the rectangle covers the left half
        Assert.Equal(0, image.GetPixel(300, 100).A);
    }

    [Fact]
    public void A_metafile_inside_a_drawing_is_rendered()
    {
        HeadlessRenderer.Use();
        // A placeable WMF, 100 x 100 units: solid red brush, rectangle from (10,10) to (90,90).
        short[] words =
        [
            unchecked((short)0xCDD7), unchecked((short)0x9AC6), 0, 0, 0, 100, 100, 100, 0, 0, 0,   // placeable header
            1, 9, 0x300, 33, 0, 1, 7, 0, 0,                                                        // metafile header
            5, 0, 0x020C, 100, 100,                                                                // window extent
            7, 0, 0x02FC, 0, 0x00FF, 0, 0,                                                         // create brush
            4, 0, 0x012D, 0,                                                                       // select it
            7, 0, 0x041B, 90, 90, 10, 10,                                                          // rectangle
            3, 0, 0,                                                                               // end
        ];
        var wmf = new byte[words.Length * 2];
        Buffer.BlockCopy(words, 0, wmf, 0, wmf.Length);
        var drawing = new VectorDrawing(1, 1, [new VectorImage(wmf, 0, 0, 1, 1)]);
        using var image = new Bitmap(100, 100);

        using (var g = Majorsilence.Forms.Drawing.Graphics.FromImage(image)) DrawingRenderer.Draw(g, drawing, new System.Drawing.RectangleF(0, 0, 100, 100));

        var middle = image.GetPixel(50, 50);
        Assert.Equal((255, 0, 0), ((int)middle.R, (int)middle.G, (int)middle.B));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_double_click_opens_a_text_box_and_editing_keeps_its_place(bool floating)
    {
        var (form, view) = Open("some words here");
        view.Document.Insert(0, [new Element(CodeKind.TextBox, 0, new TextBoxData("Boxed", 2) { Floating = floating, FloatDrop = 30 })]);
        view.CaretIndex = 0;
        var opened = 0;
        view.TextBoxActivated += (_, _) => opened++;
        var (x, y, _) = view.CaretPoint();

        // The window's title bar is above the view: look down the page for the box.
        var hits = new List<int>();
        for (var down = (int)y; down < y + 160; down += 5)
        {
            view.CaretIndex = 0;
            HeadlessRenderer.Click(form, (int)x + 60, down);
            if (view.Selection == (0, 1)) hits.Add(down);
        }

        Assert.InRange(hits.Count, 3, 8);   // about 31 pixels high
        Assert.Equal(0, opened);
        HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        HeadlessRenderer.Click(form, (int)x + 60, hits[2]);
        HeadlessRenderer.Click(form, (int)x + 60, hits[2]);
        Assert.Equal(1, opened);

        view.EditTextBox(0, "Other", 1.5, Justification.Left, floating);
        var box = (TextBoxData)view.Document[0].Data!;
        Assert.Equal(("Other", 1.5, floating, floating ? 30.0 : 0), (box.Text, box.Width, box.Floating, box.FloatDrop));
        view.EditTextBox(0, "Other", 1.5, Justification.Right, floating);
        Assert.Equal(0, ((TextBoxData)view.Document[0].Data!).FloatDrop);
    }
}
