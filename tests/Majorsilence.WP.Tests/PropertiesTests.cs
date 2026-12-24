using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>The command bar that follows what is selected, and the Properties pages of the panel.</summary>
[Collection("process-wide UI state")]
public sealed class PropertiesTests : IDisposable
{
    private readonly string oldPath = AppSettings.FilePath;
    private readonly string oldMacros = Macros.MacroStore.Directory;
    private readonly string dir = Directory.CreateTempSubdirectory("wp-props-").FullName;

    public PropertiesTests()
    {
        HeadlessRenderer.Use();
        AppSettings.FilePath = Path.Combine(dir, "settings.json");
        Macros.MacroStore.Directory = dir;
    }

    public void Dispose()
    {
        AppSettings.FilePath = oldPath;
        Macros.MacroStore.Directory = oldMacros;
        Directory.Delete(dir, true);
    }

    private static MainForm Open(string text = "one two three", int width = 1200)
    {
        var form = new MainForm { Width = width, Height = 780 };
        form.Show();
        form.OpenDocument(WpDocument.FromText(text), "Test");
        form.View.CaretIndex = 0;
        form.View.Focus();
        return form;
    }

    private static void Shot(MainForm form, string name)
    {
        var png = HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, name), png);
    }

    private static CommandBar Bar(MainForm form) => form.Controls.OfType<CommandBar>().Single();

    private static CommandBarItem Item(MainForm form, string name) => Bar(form).Items.Single(i => i.Name == name);

    private static IEnumerable<string> Texts(MainForm form) => form.Controls.OfType<StatusLine>().Single().Texts.Select(t => t.Text);

    private static int Box(MainForm form, bool floating = false)
    {
        form.View.CaretIndex = 0;
        form.View.InsertTextBox("in the box", 2, Justification.Left, floating);
        var at = form.View.TextBoxNearCaret();
        form.View.Select(at, at + 1);
        return at;
    }

    private static TextBoxData BoxOf(MainForm form) => (TextBoxData)form.View.Document[form.View.SelectedObject].Data!;

    private static byte[] Png()
    {
        using var bitmap = new Majorsilence.Forms.Drawing.Bitmap(200, 100);
        using var stream = new MemoryStream();
        bitmap.Save(stream, Majorsilence.Forms.Drawing.Imaging.ImageFormat.Png);
        return stream.ToArray();
    }

    private static int Picture(MainForm form)
    {
        form.View.CaretIndex = 0;
        Assert.True(form.View.InsertPicture(Png()));
        var at = Enumerable.Range(0, form.View.Document.Count).First(i => form.View.Document[i].Kind == CodeKind.Picture);
        form.View.Select(at, at + 1);
        return at;
    }

    // ---- the bar ---------------------------------------------------------------------------------------------------

    [Fact]
    public void The_bar_follows_what_is_selected_and_stays_as_it_is_while_text_is_typed()
    {
        using var form = Open();
        Assert.Equal("text", Bar(form).Context);
        var items = Bar(form).Items.Select(i => i.Name).ToArray();
        HeadlessRenderer.TextInput(form, "typed ");
        Assert.Equal(items, Bar(form).Items.Select(i => i.Name));
        Box(form);
        Assert.Equal("box", Bar(form).Context);
        Assert.Contains(Bar(form).Items, i => i.Label == "Text box");
        Assert.DoesNotContain(Bar(form).Items, i => i.Name is "Bold" or "Font");
        Assert.True(Bar(form).Items.Where(i => i.Host is not null).All(i => i.Host!.Visible));
        Assert.Contains(Bar(form).Items, i => i.Name == "Undo");
        Assert.Contains(Texts(form), t => t.EndsWith("Text box 2.00\" wide", StringComparison.Ordinal));
        Shot(form, "bar-box.png");
        form.View.CaretIndex = form.View.Document.Count;
        Assert.Equal("text", Bar(form).Context);
        Assert.True(((ComboBox)Item(form, "Font").Host!).Visible);
        Picture(form);
        Assert.Equal("picture", Bar(form).Context);
        Assert.DoesNotContain(Bar(form).Controls.OfType<ComboBox>(), c => c.Visible);
        form.View.CaretIndex = form.View.Document.Count;
        form.View.InsertTable(2, 3);
        Assert.Equal("table", Bar(form).Context);
        Assert.Contains(Bar(form).Items, i => i.Name == "Insert row");
        Assert.Contains(Texts(form), t => t.EndsWith("Table row 1, column 1", StringComparison.Ordinal));
        Shot(form, "bar-table.png");
        form.RunCommand("Workspace.Classic");
        Assert.Equal("text", Bar(form).Context);
    }

    [Theory]
    [InlineData("Justify.Left", "Left justification", "&Left")]
    [InlineData("Justify.Center", "Center", "&Center")]
    [InlineData("Justify.Right", "Right justification", "&Right")]
    [InlineData("Justify.Full", "Full justification", "&Full")]
    public void The_justification_button_and_menu_item_that_are_ticked_are_the_ones_chosen(string command, string button, string item)
    {
        using var form = Open();
        form.RunCommand(command);
        Assert.Equal([button], Bar(form).Items.Where(i => i.Checked && i.Name.Contains("justification", StringComparison.Ordinal) || i.Checked && i.Name == "Center").Select(i => i.Name));
        var menu = form.Controls.OfType<MenuStrip>().Single().Items.OfType<ToolStripMenuItem>().Single(m => m.Text == "F&ormat")
            .DropDownItems.OfType<ToolStripMenuItem>().Single(m => m.Text == "&Justification");
        Assert.Equal([item], menu.DropDownItems.OfType<ToolStripMenuItem>().Where(m => m.Checked).Select(m => m.Text));
    }

    // ---- pictures and text boxes -------------------------------------------------------------------------------------

    [Fact]
    public void A_text_box_is_placed_from_the_bar_and_each_change_is_one_step()
    {
        using var form = Open();
        Box(form);
        Item(form, "Right").Press!();
        Assert.Equal(Justification.Right, form.View.ObjectSide);
        Assert.True(Item(form, "Right").Checked && !Item(form, "Left").Checked);
        Item(form, "Text beside it").Press!();
        Assert.True(BoxOf(form).Floating);
        Assert.Equal((Justification.Right, true), (form.View.ObjectSide, form.View.ObjectBeside));
        form.RunCommand("Edit.Undo");
        form.View.Select(0, 1);
        Assert.False(BoxOf(form).Floating);
        form.RunCommand("Edit.Undo");
        form.View.Select(0, 1);
        Assert.Equal(Justification.Left, form.View.ObjectSide);
        Item(form, "Delete").Press!();
        Assert.DoesNotContain(Enumerable.Range(0, form.View.Document.Count), i => form.View.Document[i].Kind == CodeKind.TextBox);
        Assert.Equal("text", Bar(form).Context);
    }

    [Fact]
    public void A_picture_can_be_put_beside_the_text_and_back_in_one_step_each()
    {
        using var form = Open();
        Picture(form);
        form.RunCommand("Object.Center");
        Assert.Equal((Justification.Center, false), (form.View.ObjectSide, form.View.ObjectBeside));
        Assert.Equal(0, form.View.Document[form.View.SelectedObject].Value);
        form.RunCommand("Object.Beside");
        Assert.Equal(2, form.View.Document[form.View.SelectedObject].Value);
        form.RunCommand("Object.Right");
        Assert.Equal(3, form.View.Document[form.View.SelectedObject].Value);
        form.RunCommand("Object.OwnLine");
        Assert.Equal((Justification.Right, false), (form.View.ObjectSide, form.View.ObjectBeside));
        var was = (PictureData)form.View.Document[form.View.SelectedObject].Data!;
        Assert.True(form.View.SetObjectWidth(3));
        var now = (PictureData)form.View.Document[form.View.SelectedObject].Data!;
        Assert.Equal(216, now.Width, 3);
        Assert.Equal(was.Height / was.Width, now.Height / now.Width, 6);
        Assert.Contains("one two three", form.View.Document.GetText(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_panel_shows_the_selected_box_and_what_is_typed_there_goes_in_at_enter()
    {
        using var form = Open();
        Box(form);
        form.RunCommand("View.SidePanel");
        Assert.Same(form.Panel.BoxProperties, form.Panel.Page);
        Assert.Equal("Text box", form.Panel.Title);
        var page = form.Panel.BoxProperties;
        Assert.Equal(("2", "in the box"), (page.WidthBox.Text, page.TextField!.Text));
        Shot(form, "props-box.png");
        page.WidthBox.Focus();
        page.WidthBox.SelectAll();
        HeadlessRenderer.TextInput(form, "3.5");
        Assert.Equal(2, BoxOf(form).Width);   // not at each key
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal(3.5, BoxOf(form).Width);
        form.RunCommand("Edit.Undo");
        Assert.Equal(2, ((TextBoxData)form.View.Document[0].Data!).Width);
        form.View.Select(0, 1);
        page.SideBox.SelectedIndex = 1;
        page.BesideBox.Checked = true;
        Assert.Equal((Justification.Center, true), (form.View.ObjectSide, form.View.ObjectBeside));
        // Leaving the field puts in what was typed.
        page.TextField.Focus();
        page.TextField.Text = "other words";
        form.View.Focus();
        Assert.Equal("other words", BoxOf(form).Text);
        page.WidthBox.Focus();
        page.WidthBox.Text = "nonsense";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal("2", page.WidthBox.Text);
    }

    private static void Click(MainForm form, Control control, int x, int y)
    {
        var at = control.PointToScreen(new System.Drawing.Point(x, y));
        HeadlessRenderer.Click(form, at.X - form.Left, at.Y - form.Top);
    }

    [Fact]
    public void What_was_typed_is_kept_when_the_page_is_clicked_or_a_command_is_run()
    {
        using var form = Open();
        Box(form);
        form.RunCommand("View.SidePanel");
        var field = form.Panel.BoxProperties.TextField!;
        field.Focus();
        field.Text = "kept by a click";
        Click(form, form.View, form.View.Width / 2, form.View.Height - 40);
        Assert.Equal("kept by a click", ((TextBoxData)form.View.Document[0].Data!).Text);
        form.View.Select(0, 1);
        field.Focus();
        field.Text = "kept by a command";
        form.RunCommand("View.Draft");
        Assert.Equal("kept by a command", ((TextBoxData)form.View.Document[0].Data!).Text);
    }

    [Fact]
    public void Positions_and_table_looks_chosen_from_the_bar_are_recorded()
    {
        using var form = Open();
        Box(form);
        form.StartRecording("bar");
        Item(form, "Right").Press!();
        Item(form, "Text beside it").Press!();
        var recorded = form.StopRecording()!;
        Assert.Contains("Object.Right", recorded, StringComparison.Ordinal);
        Assert.Contains("Object.Beside", recorded, StringComparison.Ordinal);
    }

    [Fact]
    public void The_panel_changes_page_with_the_selection_without_taking_the_focus()
    {
        using var form = Open();
        form.RunCommand("View.SidePanel");
        Assert.Same(form.Panel.TextProperties, form.Panel.Page);
        form.View.Focus();
        Box(form);
        Assert.Same(form.Panel.BoxProperties, form.Panel.Page);
        Assert.True(form.View.Focused);
        form.View.CaretIndex = form.View.Document.Count;
        Assert.Same(form.Panel.TextProperties, form.Panel.Page);
        form.View.InsertTable(2, 2);
        Assert.Same(form.Panel.TableProperties, form.Panel.Page);
        Assert.True(form.View.Focused);
    }

    [Fact]
    public void Insert_text_box_puts_one_in_and_opens_its_text()
    {
        using var form = Open();
        form.RunCommand("Insert.TextBox");
        var field = form.Panel.BoxProperties.TextField!;
        Assert.True(field.Focused);
        Assert.Equal("Text", BoxOf(form).Text);
        HeadlessRenderer.TextInput(form, "Hello");
        form.View.Focus();
        Assert.Equal("Hello", BoxOf(form).Text);
        form.RunCommand("Insert.TextBox");   // next to it: that one, not another
        Assert.Single(Enumerable.Range(0, form.View.Document.Count), i => form.View.Document[i].Kind == CodeKind.TextBox);
    }

    // ---- text and tables ----------------------------------------------------------------------------------------------

    [Fact]
    public void The_text_page_shows_and_changes_the_formatting_of_the_selection()
    {
        using var form = Open();
        form.View.Select(4, 7);
        form.RunCommand("Format.Font");
        var page = form.Panel.TextProperties;
        Assert.True(page.FontBox.Focused);
        page.AttributeBox("Bold").Checked = true;
        page.AlignBox.SelectedIndex = 1;
        page.SizeBox.SelectedIndex = page.SizeBox.Items.Cast<string>().ToList().IndexOf("18");
        Assert.Equal("two", form.View.SelectedText);
        form.View.CaretIndex = form.View.Selection.Start + 1;
        Assert.True(page.AttributeBox("Bold").Checked);
        Assert.Equal((1, "18"), (page.AlignBox.SelectedIndex, page.SizeBox.Text));
        page.FontBox.Focus();
        page.FontBox.Text = "Arial";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal("Arial", form.View.StateAtCaret.FontName);
        Shot(form, "props-text.png");
    }

    [Fact]
    public void The_table_page_sets_widths_borders_fill_and_header_rows()
    {
        using var form = Open("");
        form.View.InsertTable(3, 2);
        form.RunCommand("Table.Format");
        var page = form.Panel.TableProperties;
        Assert.True(page.WidthsBox.Focused);
        page.WidthsBox.Text = "1, 2";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal([1.0, 2.0], form.View.TableFormat()!.Value.Widths);
        page.WidthsBox.Focus();
        page.WidthsBox.Text = "1";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.StartsWith("Give 2 widths", page.Status, StringComparison.Ordinal);
        page.BordersBox.SelectedIndex = 2;
        Assert.Equal(TableBorders.None, form.View.TableFormat()!.Value.Borders);
        page.HeaderBox.SelectedIndex = 1;
        Assert.Equal(1, form.View.TableHeaderRows);
        page.ScopeBox.SelectedIndex = 1;
        page.ColorBox.Focus();
        page.ColorBox.Text = "#ffee99";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        var table = form.View.Document[0].TableDef;
        Assert.Equal((0xFFEE99, 0xFFEE99, -1), (table.FillOf(0), table.FillOf(1), table.FillOf(2)));
        // Every row is redrawn, not only the one the table's code is in.
        var rows = form.View.TextLayout.Pages[0].TableRows;
        Assert.Equal(3, rows.Count);
        Assert.All(rows, r => Assert.Equal(TableBorders.None, r.Borders));
        Assert.All(rows, r => Assert.Equal([72.0, 144.0], r.ColumnWidths!));
        Shot(form, "props-table.png");
        form.RunCommand("TableFill.None");
        Assert.Equal(-1, form.View.Document[0].TableDef.FillOf(0));
        form.RunCommand("TableBorders.Outside");
        Assert.Equal(TableBorders.Outside, form.View.TableFormat()!.Value.Borders);
    }

    // ---- the page, styles and symbols -----------------------------------------------------------------------------------

    private static void Enter(MainForm form, TextBox box, string text)
    {
        box.Focus();
        box.Text = text;
        HeadlessRenderer.KeyDown(form, Keys.Enter);
    }

    [Fact]
    public void The_page_columns_and_tabs_pages_change_the_document_and_undo_takes_each_back()
    {
        using var form = Open();
        var page = form.View.Document.Page;
        form.RunCommand("Format.Page");
        var setup = form.Panel.PageProperties;
        Assert.Same(setup, form.Panel.Page);
        Assert.Equal(["Text", "Page", "Columns", "Tabs"], form.Panel.Tabs.Names);
        setup.PaperBox.SelectedIndex = 2;
        Assert.Equal((8.27, 11.69), (page.Width, page.Height));
        Enter(form, setup.LeftBox, "2");
        Assert.Equal(2, page.Left);
        Enter(form, setup.LeftBox, "9");
        Assert.Equal(2, page.Left);
        Assert.Equal("The margins leave no room for text.", setup.Status);
        Shot(form, "props-page.png");
        form.View.Focus();
        form.RunCommand("Edit.Undo");
        Assert.Equal((1.0, 8.27), (page.Left, page.Width));
        Assert.Equal("1", setup.LeftBox.Text);
        form.RunCommand("Edit.Undo");
        Assert.Equal((8.5, 11.0, false), (page.Width, page.Height, page.Edited));
        form.RunCommand("Edit.Redo");
        Assert.Equal(8.27, page.Width);

        form.RunCommand("Format.Columns");
        form.Panel.ColumnProperties.CountBox.SelectedIndex = 1;
        Enter(form, form.Panel.ColumnProperties.GapBox, "0.25");
        Assert.Equal((2, 0.25), (page.Columns, page.ColumnGap));
        form.RunCommand("Edit.Undo");
        Assert.Equal((2, 0.5), (page.Columns, page.ColumnGap));

        form.RunCommand("Format.TabSet");
        Enter(form, form.Panel.TabProperties.StopsBox, "3, 1, x, 3");
        Enter(form, form.Panel.TabProperties.IntervalBox, "0.25");
        Assert.Equal([1.0, 3.0], page.TabStops);
        Assert.Equal(0.25, page.TabInterval);
        Shot(form, "props-tabs.png");
        form.RunCommand("Edit.Undo");
        form.RunCommand("Edit.Undo");
        Assert.Equal(0.5, page.TabInterval);
        Assert.Empty(page.TabStops);
        Assert.Equal("one two three", form.View.Document.GetText());
    }

    [Fact]
    public void Undoing_a_margin_leaves_a_header_made_since_alone()
    {
        using var form = Open();
        Assert.True(form.View.Document.ChangePage("Margins", p => p.Left = 2));
        var header = new HeaderFooter("kept");
        form.View.Document.Page.Header = header;
        form.RunCommand("Edit.Undo");
        Assert.Equal(1, form.View.Document.Page.Left);
        Assert.Same(header, form.View.Document.Page.Header);
        Assert.False(form.View.Document.ChangePage("Margins", p => p.Left = 1));
    }

    [Fact]
    public void Pleading_paper_is_one_step_with_its_spacing()
    {
        using var form = Open("one\ntwo");
        form.RunCommand("Format.PleadingPaper");
        form.Panel.PageProperties.PleadingBox.Checked = true;
        Assert.Equal(28, form.View.Document.Page.PleadingLines);
        Assert.NotEqual(1, form.View.StateAtCaret.LineSpacing);
        form.RunCommand("Edit.Undo");
        Assert.Equal(0, form.View.Document.Page.PleadingLines);
        Assert.Equal(1, form.View.Document.StateAt(form.View.Document.Count).LineSpacing);
        Assert.False(form.Panel.PageProperties.PleadingBox.Checked);
    }

    [Fact]
    public void A_page_chosen_by_name_stays_until_something_else_is_worked_on()
    {
        using var form = Open();
        form.View.InsertTable(2, 2);
        form.RunCommand("Format.Columns");
        Assert.Same(form.Panel.ColumnProperties, form.Panel.Page);
        form.View.Focus();
        HeadlessRenderer.TextInput(form, "a");
        Assert.Same(form.Panel.ColumnProperties, form.Panel.Page);
        // Back in the text, the page chosen there last is shown.
        form.View.CaretIndex = form.View.Document.Count;
        Assert.Same(form.Panel.ColumnProperties, form.Panel.Page);
        form.View.CaretIndex = 2;
        Assert.Same(form.Panel.TableProperties, form.Panel.Page);
        Assert.False(form.Panel.Tabs.Visible);
        // Font is asked for by name, so it opens in a table too.
        form.RunCommand("Format.Font");
        Assert.Same(form.Panel.TextProperties, form.Panel.Page);
        Assert.True(form.Panel.TextProperties.FontBox.Focused);
    }

    [Fact]
    public void The_styles_page_applies_saves_and_deletes()
    {
        using var form = Open();
        form.View.Select(0, 3);
        form.RunCommand("Font.Bold");
        form.RunCommand("Format.Styles");
        var page = form.Panel.Styles;
        Assert.Contains("Heading 1", page.StyleNames.Names);
        Enter(form, page.NameBox, "Mine");
        Assert.Contains("Mine", page.StyleNames.Names);
        Assert.Equal("Mine", page.StyleNames.SelectedName);
        Shot(form, "styles.png");
        // Somewhere in the words that are not bold.
        form.View.CaretIndex = form.View.Document.Count - 2;
        Assert.False(form.View.StateAtCaret.Has(Attr.Bold));
        page.StyleNames.Focus();
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.True(form.View.StateAtCaret.Has(Attr.Bold));
        var all = page.StyleNames.Names.Count;
        HeadlessRenderer.KeyDown(form, Keys.Up);
        Assert.NotEqual("Mine", page.StyleNames.SelectedName);
        page.StyleNames.Select("Mine");
        Click(form, page, page.Controls.OfType<Button>().Single(b => b.Text == "Delete"));
        Assert.Equal(all - 1, page.StyleNames.Names.Count);
        form.RunCommand("Edit.Undo");
        Assert.True(form.View.Document.Styles.ContainsKey("Mine"));
    }

    private static void Click(MainForm form, Control page, Button button) => Click(form, button, button.Width / 2, button.Height / 2);

    [Fact]
    public void A_symbol_goes_in_where_the_caret_is_and_is_recorded()
    {
        Assert.Contains('€', SymbolsPage.CharactersOf("Currency"));
        using var form = Open("");
        form.RunCommand("Insert.Symbol");
        var page = form.Panel.Symbols;
        page.SetBox.SelectedIndex = 1;
        form.StartRecording("symbol");
        var euro = page.SymbolButtons.Single(b => b.Text == "€");
        Click(form, page, euro);
        Assert.Equal("€", form.View.Document.GetText());
        Assert.True(form.View.Focused);
        Assert.Contains("Type(\"€\")", form.StopRecording()!, StringComparison.Ordinal);
        Shot(form, "symbols.png");
    }

    [Fact]
    public void Page_and_style_changes_are_recorded_and_play_back()
    {
        using var form = Open();
        form.RunCommand("Format.Page");
        form.StartRecording("page");
        form.Panel.PageProperties.PaperBox.SelectedIndex = 1;
        Enter(form, form.Panel.PageProperties.TopBox, "1.5");
        form.RunCommand("Format.Columns");
        form.Panel.ColumnProperties.CountBox.SelectedIndex = 2;
        form.RunCommand("Format.TabSet");
        Enter(form, form.Panel.TabProperties.StopsBox, "2, 4");
        form.RunCommand("Format.Styles");
        Enter(form, form.Panel.Styles.NameBox, "Mine");
        var recorded = form.StopRecording()!;
        Assert.DoesNotContain("Format.", recorded, StringComparison.Ordinal);

        using var other = Open();
        other.Player.Play(recorded);
        var page = other.View.Document.Page;
        Assert.Equal((14.0, 1.5, 3), (page.Height, page.Top, page.Columns));
        Assert.Equal([2.0, 4.0], page.TabStops);
        Assert.True(other.View.Document.Styles.ContainsKey("Mine"));
        Assert.Throws<Macros.MacroException>(() => other.Player.Play("PaperSize(\"Foolscap\")\n"));
    }

    [Fact]
    public void A_code_double_clicked_in_reveal_codes_opens_its_page()
    {
        using var form = Open();
        form.View.Select(4, 7);
        form.RunCommand("Font.Bold");
        form.RunCommand("Justify.Center");
        var doc = form.View.Document;
        int Find(CodeKind kind) => Enumerable.Range(0, doc.Count).First(i => doc[i].Kind == kind);

        form.View.CaretIndex = 0;
        var was = doc[Find(CodeKind.Justification)].Value;
        form.EditCode(Find(CodeKind.Justification));
        Assert.Same(form.Panel.TextProperties, form.Panel.Page);
        Assert.True(form.Panel.TextProperties.AlignBox.Focused);
        Assert.Equal(was, doc[Find(CodeKind.Justification)].Value);   // shown, not changed

        form.EditCode(Find(CodeKind.AttrOn));
        Assert.True(form.Panel.TextProperties.AttributeBox("Bold").Checked);

        Box(form);
        form.View.CaretIndex = doc.Count;
        form.EditCode(Find(CodeKind.TextBox));
        Assert.Same(form.Panel.BoxProperties, form.Panel.Page);

        form.View.CaretIndex = doc.Count;
        form.View.InsertTable(2, 2);
        var table = Find(CodeKind.TableStart);
        form.View.CaretIndex = 0;
        form.EditCode(table);
        Assert.Same(form.Panel.TableProperties, form.Panel.Page);
    }

    // ---- macros -------------------------------------------------------------------------------------------------------

    [Fact]
    public void Changes_made_in_the_panel_are_recorded_and_play_back()
    {
        using var form = Open("");
        form.View.InsertTable(2, 2);
        form.RunCommand("View.SidePanel");
        form.StartRecording("table");
        var page = form.Panel.TableProperties;
        page.WidthsBox.Focus();
        page.WidthsBox.Text = "2, 1";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        page.BordersBox.SelectedIndex = 1;
        page.HeaderBox.SelectedIndex = 1;
        var recorded = form.StopRecording()!;
        Assert.Contains("TableColumnWidths(\"2, 1\")", recorded, StringComparison.Ordinal);
        Assert.Contains("TableBorders(\"Outside\")", recorded, StringComparison.Ordinal);
        Assert.Contains("HeaderRows(1)", recorded, StringComparison.Ordinal);

        using var other = Open("");
        other.View.InsertTable(2, 2);
        other.Player.Play(recorded);
        Assert.Equal([2.0, 1.0], other.View.TableFormat()!.Value.Widths);
        Assert.Equal((TableBorders.Outside, 1), (other.View.TableFormat()!.Value.Borders, other.View.TableHeaderRows));

        using var third = Open();
        third.View.InsertTextBox("x", 2, Justification.Left);
        third.View.Select(third.View.TextBoxNearCaret(), third.View.TextBoxNearCaret() + 1);
        third.Player.Play("Object.Right()\nObject.Beside()\nObjectWidth(3)\nObjectText(\"new\")\n");
        Assert.Equal((Justification.Right, true, 3.0, "new"), (third.View.ObjectSide, third.View.ObjectBeside, third.View.ObjectWidth, BoxOf(third).Text));
    }
}
