using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public sealed class WorkspaceTests : IDisposable
{
    private readonly string oldPath = AppSettings.FilePath;
    private readonly string dir = Directory.CreateTempSubdirectory("wp-workspace-").FullName;

    public WorkspaceTests()
    {
        HeadlessRenderer.Use();
        AppSettings.FilePath = Path.Combine(dir, "settings.json");
    }

    public void Dispose()
    {
        AppSettings.FilePath = oldPath;
        Directory.Delete(dir, true);
    }

    private static MainForm Open(string text, string workspace)
    {
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(WpDocument.FromText(text), "Test");
        Assert.True(form.RunCommand("Workspace." + workspace));
        form.View.Focus();
        return form;
    }

    private static void Shot(MainForm form, string name)
    {
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, name), HeadlessRenderer.CapturePng(form, form.Width, form.Height));
    }

    [Fact]
    public void Every_key_names_a_command_and_no_key_is_used_twice()
    {
        using var form = new MainForm();
        foreach (var workspace in Enum.GetValues<Workspace>())
        {
            var map = KeyMap.For(workspace).ToList();
            Assert.Empty(map.GroupBy(k => k.Key).Where(g => g.Count() > 1).Select(g => workspace + " " + KeyMap.Describe(g.Key)));
            Assert.All(map, k => Assert.Contains(k.Command, form.CommandNames));
        }

        Assert.False(form.RunCommand("No.Such"));
    }

    [Fact]
    public void Standard_keys_reach_the_document()
    {
        using var form = Open("word", "Standard");
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.A);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.B);
        Assert.True(form.View.Document.StateAt(2).Has(Attr.Bold));
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Z);
        Assert.False(form.View.Document.StateAt(2).Has(Attr.Bold));
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Y);
        Assert.True(form.View.Document.StateAt(2).Has(Attr.Bold));
        form.View.CaretIndex = 0;
        HeadlessRenderer.KeyDown(form, Keys.F7);
        Assert.Equal(CodeKind.Indent, form.View.Document[0].Kind);
        Assert.Equal("Table.Format", form.CommandFor(Keys.Control | Keys.F12));
    }

    [Fact]
    public void Word_like_keys_replace_the_standard_ones()
    {
        using var form = Open("word", "WordLike");
        form.View.CaretIndex = 0;
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Enter);
        Assert.Equal(CodeKind.HardPage, form.View.Document[0].Kind);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.M);
        Assert.Equal(CodeKind.Indent, form.View.Document[1].Kind);
        Assert.Equal("Tools.SpellCheck", form.CommandFor(Keys.F7));
        Assert.Equal("Edit.Replace", form.CommandFor(Keys.Control | Keys.H));
        Assert.Null(form.CommandFor(Keys.F9));
        Shot(form, "wordlike.png");
    }

    [Fact]
    public void Classic_blocks_with_F12_and_formats_with_function_keys()
    {
        using var form = Open("one two", "Classic");
        form.View.CaretIndex = 0;
        HeadlessRenderer.KeyDown(form, Keys.F12);
        for (var i = 0; i < 3; i++) HeadlessRenderer.KeyDown(form, Keys.Right);
        Assert.Equal("one", form.View.SelectedText);
        HeadlessRenderer.KeyDown(form, Keys.F6);
        Assert.False(form.View.Block);   // the change ends the block
        Assert.True(form.View.Document.StateAt(2).Has(Attr.Bold));
        Assert.False(form.View.Document.StateAt(form.View.Document.Count).Has(Attr.Bold));

        HeadlessRenderer.KeyDown(form, Keys.Alt | Keys.F4);
        HeadlessRenderer.KeyDown(form, Keys.End);
        Assert.True(form.View.HasSelection);
        HeadlessRenderer.KeyDown(form, Keys.F1);
        Assert.False(form.View.HasSelection);
        HeadlessRenderer.KeyDown(form, Keys.Home);
        Assert.False(form.View.HasSelection);
        // A letter key the workspace does not use does nothing rather than something from another workspace.
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.R);
        Assert.Equal(Justification.Left, form.View.StateAtCaret.Justification);
    }

    [Fact]
    public void Classic_hides_the_bars_and_leaving_it_puts_everything_back()
    {
        using var form = Open("", "Standard");
        var menu = form.MainMenuStrip!;
        form.RunCommand("View.TwoPages");
        form.RunCommand("View.Ruler");
        var ruler = form.Controls.OfType<RulerControl>().Single();
        var rulerShown = ruler.Visible;
        form.RunCommand("Workspace.Classic");
        Assert.False(menu.Visible);
        Assert.False(ruler.Visible);
        Assert.Equal(ViewMode.Draft, form.View.Mode);
        HeadlessRenderer.KeyDown(form, Keys.Alt | Keys.Oemplus);
        Assert.True(menu.Visible);
        HeadlessRenderer.KeyDown(form, Keys.Alt | Keys.Oemplus);
        Assert.False(menu.Visible);
        // Alt on its own must not leave the keyboard in a menu that cannot be seen.
        HeadlessRenderer.KeyDown(form, Keys.Menu | Keys.Alt);
        HeadlessRenderer.KeyUp(form, Keys.Menu);
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal(1, form.View.Document.Count);

        var saved = AppSettings.Load();
        Assert.Equal(Workspace.Classic, saved.Workspace);
        Assert.Equal(ViewMode.TwoPages, saved.View);   // the draft view is Classic's, not the user's choice
        using (var next = new MainForm()) Assert.Equal("Edit.Block", next.CommandFor(Keys.F12));

        form.RunCommand("Workspace.Standard");
        Assert.True(menu.Visible);
        Assert.Equal(rulerShown, ruler.Visible);
        Assert.Equal(ViewMode.TwoPages, form.View.Mode);
        Assert.Equal(ViewColors.Paper, form.View.Colors);
    }

    [Fact]
    public void The_settings_dialog_and_the_list_of_keys_know_the_workspace()
    {
        using var settings = new SettingsDialog(new AppSettings { Workspace = Workspace.Classic });
        Assert.Equal(Workspace.Classic, settings.Result.Workspace);
        settings.Show();
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, "settings.png"), HeadlessRenderer.CapturePng(settings, settings.Width, settings.Height));
        using var form = Open("", "Classic");
        Assert.Contains("Shift+F7   Print", form.KeyLines());
        Assert.Contains("Alt+=   Show or hide the menus", form.KeyLines());
    }

    [Fact]
    public void The_blue_screen_shows_coloured_and_plain_text()
    {
        using var form = Open("", "Classic");
        var doc = new WpDocument();
        doc.Load(
        [
            .. WpDocument.ToElements("Plain text, "), Element.On(Attr.Bold), .. WpDocument.ToElements("bold, "), Element.Off(Attr.Bold), new Element(CodeKind.Color, 0x000080), .. WpDocument.ToElements("navy, "),
            new Element(CodeKind.Color, 0xFFFF00), .. WpDocument.ToElements("yellow, "), new Element(CodeKind.Color, 0), Element.On(Attr.Redline), .. WpDocument.ToElements("redline"), Element.Off(Attr.Redline), .. WpDocument.ToElements(" and mispeled.\n"),
            new Element(CodeKind.TableStart, 2, new TableData(1, null, null, TableBorders.Grid, null, [0xFFFFCC, -1])), .. WpDocument.ToElements("filled"), new Element(CodeKind.Cell), .. WpDocument.ToElements("cell"), new Element(CodeKind.Cell),
            .. WpDocument.ToElements("The end"),
        ]);
        form.OpenDocument(doc, "Colours");
        form.View.Select(0, 5);
        var png = HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        Shot(form, "classic.png");
        using var bitmap = new Majorsilence.Forms.Drawing.Bitmap(new MemoryStream(png));
        var corner = bitmap.GetPixel(600, 500);
        Assert.Equal((0, 0, 0xA8), (corner.R, corner.G, corner.B));
    }
}
