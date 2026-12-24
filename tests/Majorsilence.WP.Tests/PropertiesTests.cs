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
