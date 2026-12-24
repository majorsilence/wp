using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>The command bar, the search for commands, and light and dark.</summary>
[Collection("process-wide UI state")]
public sealed class LookTests : IDisposable
{
    private readonly string oldPath = AppSettings.FilePath;
    private readonly string oldMacros = Macros.MacroStore.Directory;
    private readonly string dir = Directory.CreateTempSubdirectory("wp-look-").FullName;

    public LookTests()
    {
        HeadlessRenderer.Use();
        AppSettings.FilePath = Path.Combine(dir, "settings.json");
        Macros.MacroStore.Directory = Path.Combine(dir, "macros");
    }

    public void Dispose()
    {
        HeadlessRenderer.PrefersDarkColorScheme = false;
        AppSettings.FilePath = oldPath;
        Macros.MacroStore.Directory = oldMacros;
        Directory.Delete(dir, true);
    }

    private static MainForm Open(string text = "some words to look at", int width = 1100)
    {
        var form = new MainForm { Width = width, Height = 780 };
        form.Show();
        form.OpenDocument(WpDocument.FromText(text), "Test");
        form.View.Focus();
        return form;
    }

    private static Majorsilence.Forms.Drawing.Bitmap Shot(Form form, string name)
    {
        var png = HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, name), png);
        return new Majorsilence.Forms.Drawing.Bitmap(new MemoryStream(png));
    }

    private static TextState LastLetter(MainForm form)
    {
        var doc = form.View.Document;
        return doc.StateAt(Enumerable.Range(0, doc.Count).Last(i => doc[i].IsChar));
    }

    private static CommandBar Bar(MainForm form) => form.Controls.OfType<CommandBar>().Single();

    private static CommandSearch Search(MainForm form) => form.Controls.OfType<CommandSearch>().Single();

    private static void Press(CommandBar bar, params Keys[] keys)
    {
        foreach (var key in keys) HeadlessRenderer.KeyDown(bar.FindForm()!, key);
    }

    [Fact]
    public void The_page_stays_white_in_the_dark_until_asked_otherwise()
    {
        using var form = Open();
        form.RunCommand("Theme.Dark");
        Assert.Equal(ViewColors.Paper.Page, form.View.Colors.Page);
        Assert.Equal(ViewColors.Paper.Ink, form.View.Colors.Ink);
        Assert.Equal(Palette.Night.Desk, form.View.Colors.Desk);
        using (var shot = Shot(form, "look-dark.png"))
        {
            Assert.Equal(255, shot.GetPixel(600, 500).R);
            Assert.True(shot.GetPixel(500, 60).R < 60);
        }

        form.RunCommand("View.DarkPage");
        Assert.Equal(Palette.Night.Page, form.View.Colors.Page);
        Shot(form, "look-dark-page.png").Dispose();
        var saved = AppSettings.Load();
        Assert.Equal((ThemeChoice.Dark, true), (saved.Theme, saved.DarkPage));
        using (var dialog = new SettingsDialog(saved)) Assert.Equal((ThemeChoice.Dark, true), (dialog.Result.Theme, dialog.Result.DarkPage));

        // The dark page is for a dark window only.
        form.RunCommand("Theme.Light");
        Assert.Equal(ViewColors.Paper, form.View.Colors);
    }

    [Fact]
    public void The_window_follows_the_system_unless_told_otherwise()
    {
        using var form = Open();
        Assert.Equal(Palette.Light, Bar(form).Palette);
        HeadlessRenderer.PrefersDarkColorScheme = true;
        Assert.Equal(Palette.Night, Bar(form).Palette);
        form.RunCommand("Theme.Light");
        Assert.Equal(Palette.Light, Bar(form).Palette);
    }

    [Fact]
    public void Text_can_be_read_in_every_set_of_colours()
    {
        static double Contrast(System.Drawing.Color a, System.Drawing.Color b)
        {
            static double Light(System.Drawing.Color c)
            {
                static double Part(int v) => v / 255.0 is var s && s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
                return 0.2126 * Part(c.R) + 0.7152 * Part(c.G) + 0.0722 * Part(c.B);
            }

            var (x, y) = (Light(a), Light(b));
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        foreach (var p in new[] { Palette.Light, Palette.Night, Palette.Blue })
        {
            foreach (var (ink, on) in new[] { (p.Text, p.Bar), (p.Text, p.Window), (p.Text, p.Field), (p.Text, p.Hover), (p.Text, p.AccentSoft), (p.Muted, p.Bar), (p.Accent, p.Bar), (p.Accent, p.AccentSoft), (p.Ink, p.Page), (p.Ink, p.Selection), (p.OnAccent, p.Accent) })
                Assert.True(Contrast(ink, on) >= 4.5, $"{ink} on {on}: {Contrast(ink, on):0.0}");
            Assert.True(Contrast(p.Edge, p.Field) >= 3);
        }
    }

    [Fact]
    public void The_command_bar_shows_and_changes_the_formatting()
    {
        using var form = Open();
        var bar = Bar(form);
        form.View.SelectAll();
        var bold = bar.Items.Single(i => i.Name == "Bold");
        Assert.Contains("Ctrl+B", bold.Tip, StringComparison.Ordinal);
        Assert.False(bold.Checked);
        var lists = bar.Items.Where(i => i.Host is not null).ToDictionary(i => i.Name, i => (ComboBox)i.Host!);
        Assert.Equal(("Body", "Times New Roman", "12"), (lists["Style"].Text, lists["Font"].Text, lists["Font size"].Text));
        void Choose(string list, string text)
        {
            lists[list].Focus();
            lists[list].Text = text;
            Press(bar, Keys.Enter);
        }

        Choose("Style", "Heading 1");
        Assert.True(LastLetter(form).Has(Attr.Bold));
        Assert.True(bold.Checked);
        Assert.Equal(("Heading 1", "16"), (lists["Style"].Text, lists["Font size"].Text));
        Assert.True(form.View.Focused);
        Choose("Font", "Arial");
        Assert.Equal("Arial", LastLetter(form).FontName);
        Assert.Equal("", lists["Style"].Text);   // no style looks like this
        Choose("Font size", "14.5");
        Assert.Equal(14.5, LastLetter(form).FontSize);
        Choose("Font size", "nonsense");
        Assert.Equal("14.5", lists["Font size"].Text);
        // An arrow key in the list chooses at once, and the same line can be chosen again after something else was typed.
        lists["Font size"].Focus();
        Press(bar, Keys.Down);
        Assert.NotEqual(14.5, LastLetter(form).FontSize);
        Shot(form, "look-light.png").Dispose();
    }

    [Fact]
    public void The_command_bar_works_from_the_keyboard()
    {
        using var form = Open();
        var bar = Bar(form);
        form.View.SelectAll();
        Press(bar, Keys.F6);
        Assert.True(bar.Focused);
        var at = bar.Items.Where(i => i.Press is not null || i.Menu is not null).TakeWhile(i => i.Name != "Bold").Count();
        for (var i = 0; i < at; i++) Press(bar, Keys.Right);
        Shot(form, "look-keyboard.png").Dispose();
        Press(bar, Keys.Enter);
        Assert.True(form.View.StateAtCaret.Has(Attr.Bold));
        Assert.True(form.View.Focused);
        Press(bar, Keys.F6);
        Assert.True(bar.Focused);
        Press(bar, Keys.Escape);
        Assert.True(form.View.Focused);
    }

    [Fact]
    public void The_command_bar_works_with_the_mouse()
    {
        using var form = Open();
        var bar = Bar(form);
        void Click(string name)
        {
            var b = bar.Items.Single(i => i.Name == name).Bounds;
            var at = bar.PointToScreen(new System.Drawing.Point(b.X + b.Width / 2, b.Y + b.Height / 2));
            HeadlessRenderer.Click(form, at.X - form.Left, at.Y - form.Top);   // the window draws its own title bar
        }

        form.View.SelectAll();
        Click("Italic");
        Assert.True(LastLetter(form).Has(Attr.Italic));
        Assert.True(form.View.Focused);
        Click("Undo");
        Assert.False(LastLetter(form).Has(Attr.Italic));
        Click("Reveal Codes");
        Assert.True(form.IsRevealCodesShown);
        Click("Line spacing");
        // What the menus do is the command itself.
        bar.Items.Single(i => i.Name == "Line spacing").Menu!().Items.OfType<ToolStripMenuItem>().Last().PerformClick();
        Assert.Equal(2, LastLetter(form).LineSpacing);
        Assert.True(bar.Items.Single(i => i.Name == "Undo").Enabled);
        Assert.Equal("", ((ComboBox)bar.Items.Single(i => i.Name == "Style").Host!).Text);
        Shot(form, "look-light.png").Dispose();
    }

    [Fact]
    public void Buttons_without_room_are_in_a_menu_at_the_end()
    {
        using var form = Open(width: 1100);
        Assert.Empty(Bar(form).Hidden);
        form.Width = 640;
        var hidden = Bar(form).Hidden.Select(i => i.Name).ToList();
        Assert.Contains("Insert", hidden);
        Assert.DoesNotContain("Save", hidden);
        Assert.DoesNotContain("Reveal Codes", hidden);
        Shot(form, "look-narrow.png").Dispose();
    }

    [Fact]
    public void Commands_are_found_by_part_of_their_name_their_menu_or_their_macro_name()
    {
        using var form = Open();
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Shift | Keys.P);
        var search = Search(form);
        Assert.True(search.Visible);
        HeadlessRenderer.TextInput(form, "bold");
        Assert.Equal("Font.Bold", search.Found[0].Name);
        Assert.Equal(("Format > Text", "Ctrl+B"), (search.Found[0].Path, search.Found[0].Key));
        Shot(form, "look-search.png").Dispose();
        search.Query = "Font.Dou";
        Assert.Equal(["Font.DoubleUnderline"], search.Found.Select(f => f.Name));
        search.Query = "theme dark";
        Assert.Equal("Theme.Dark", search.Found[0].Name);
        // Every command in the menus can be found by its name.
        foreach (var name in form.CommandNames.Where(n => n is not ("View.SearchCommands" or "View.NextArea" or "View.MenuBar")))
        {
            search.Query = name;
            Assert.Contains(search.Found, f => f.Name == name);
        }
    }

    [Fact]
    public void The_chosen_command_runs_on_the_selection_and_the_last_line_looks_in_the_document()
    {
        using var form = Open("one two three");
        form.View.SelectAll();
        form.RunCommand("View.SearchCommands");
        var search = Search(form);
        search.Query = "italic";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.False(search.Visible);
        Assert.True(form.View.Focused);
        Assert.True(form.View.Document.StateAt(3).Has(Attr.Italic));

        form.RunCommand("View.SearchCommands");
        search.Query = "two";
        HeadlessRenderer.KeyDown(form, Keys.PageDown);
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal("two", form.View.SelectedText);

        form.RunCommand("View.SearchCommands");
        HeadlessRenderer.KeyDown(form, Keys.Escape);
        Assert.False(search.Visible);
        Assert.Equal("two", form.View.SelectedText);
    }

    [Fact]
    public void The_search_works_in_classic_where_there_are_no_bars()
    {
        using var form = Open();
        form.RunCommand("Workspace.Classic");
        form.SetRevealCodes(true);
        Assert.Equal(Palette.Blue, form.Reveal.Palette);
        Assert.False(Bar(form).Visible);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Shift | Keys.P);
        Assert.True(Search(form).Visible);
        Shot(form, "look-classic.png").Dispose();
        HeadlessRenderer.KeyDown(form, Keys.Escape);
        Assert.False(Search(form).Visible);
        // Its keys do not reach the bar that is hidden: F6 is Bold here.
        Assert.Equal("Font.Bold", form.CommandFor(Keys.F6));
    }

    [Fact]
    public void Searching_and_moving_about_are_not_recorded_in_a_macro()
    {
        using var form = Open();
        form.StartRecording("look");
        form.RunCommand("View.SearchCommands");
        Search(form).Query = "bold";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        var text = form.StopRecording();
        Assert.NotNull(text);
        Assert.Contains("Font.Bold", text, StringComparison.Ordinal);
        Assert.DoesNotContain("SearchCommands", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_in_the_menus_is_there_for_show()
    {
        using var form = Open();
        IEnumerable<ToolStripMenuItem> All(IEnumerable<ToolStripMenuItem> items) => items.SelectMany(i => All(i.DropDownItems.OfType<ToolStripMenuItem>()).Prepend(i));
        var off = All(form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>()).Where(i => !i.Enabled).Select(i => i.Text.Replace("&", "", StringComparison.Ordinal));
        Assert.Equal(["Undo", "Redo"], off);

        // Nor in the menus of the command bar.
        foreach (var item in Bar(form).Items.Where(i => i.Menu is not null)) Assert.NotEmpty(item.Menu!().Items);
    }

    [Fact]
    public void Dialogs_take_the_colours()
    {
        using var form = Open();
        foreach (var theme in new[] { "Light", "Dark" })
        {
            form.RunCommand("Theme." + theme);
            using var settings = new SettingsDialog(new AppSettings());
            settings.Show();
            Shot(settings, $"look-settings-{theme}.png").Dispose();
            using var styles = new StylesDialog(form.View);
            styles.Show();
            Shot(styles, $"look-styles-{theme}.png").Dispose();
        }

        form.RunCommand("Theme.Light");
    }
}
