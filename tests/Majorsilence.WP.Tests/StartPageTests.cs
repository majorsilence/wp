using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>The start page, the list of recent files and the recovery of unsaved documents.</summary>
[Collection("process-wide UI state")]
public sealed class StartPageTests : IDisposable
{
    private readonly string oldPath = AppSettings.FilePath;
    private readonly string oldAutosave = FileOperations.AutosaveDirectory;
    private readonly string dir = Directory.CreateTempSubdirectory("wp-start-").FullName;

    public StartPageTests()
    {
        HeadlessRenderer.Use();
        AppSettings.FilePath = Path.Combine(dir, "settings.json");
        FileOperations.AutosaveDirectory = Path.Combine(dir, "autosave");
    }

    public void Dispose()
    {
        AppSettings.FilePath = oldPath;
        FileOperations.AutosaveDirectory = oldAutosave;
        Directory.Delete(dir, true);
    }

    private static MainForm Open(int width = 1200)
    {
        var form = new MainForm { Width = width, Height = 800 };
        form.Show();
        return form;
    }

    private static void Shot(MainForm form, string name)
    {
        var png = HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, name), png);
    }

    private static StartItem Item(MainForm form, string text) => form.Start.Items.Single(i => i.Text == text);

    private static void Click(MainForm form, string text)
    {
        var item = Item(form, text);
        var at = item.PointToScreen(new System.Drawing.Point(item.Width / 2, item.Height / 2));
        HeadlessRenderer.Click(form, at.X - form.Left, at.Y - form.Top);
    }

    private string Saved(string name, string text)
    {
        var path = Path.Combine(dir, name);
        FileOperations.Save(WpDocument.FromText(text), path);
        return path;
    }

    [Fact]
    public void It_is_shown_at_the_start_and_typing_begins_a_document()
    {
        using var form = Open();
        Assert.False(form.StartPageShown);
        form.Welcome();
        Assert.True(form.StartPageShown);
        Assert.Equal("Majorsilence.WP", form.Text);
        Assert.True(Item(form, "Blank document").Focused);
        Shot(form, "start.png");
        HeadlessRenderer.TextInput(form, "Hi");
        Assert.False(form.StartPageShown);
        Assert.Equal("Hi", form.View.Document.GetText());
        Assert.True(form.View.Focused);
    }

    [Fact]
    public void A_setting_turns_it_off_and_classic_never_has_it()
    {
        new AppSettings { StartPage = false }.Save();
        using (var form = Open())
        {
            form.Welcome();
            Assert.False(form.StartPageShown);
            form.RunCommand("View.StartPage");   // asked for by name it still opens
            Assert.True(form.StartPageShown);
        }

        new AppSettings { Workspace = Workspace.Classic }.Save();
        using var classic = Open();
        classic.Welcome();
        Assert.False(classic.StartPageShown);
    }

    [Fact]
    public void A_tile_starts_a_document_and_closing_the_last_one_comes_back()
    {
        using var form = Open();
        form.Welcome();
        Click(form, "Memo");
        Assert.False(form.StartPageShown);
        Assert.Contains("MEMO", form.View.Document.GetText(), StringComparison.Ordinal);
        form.View.Document.Modified = false;
        form.RunCommand("File.Close");
        Assert.True(form.StartPageShown);
        Click(form, "Blank document");
        Assert.False(form.StartPageShown);
        Assert.Equal(0, form.View.Document.Count);
    }

    [Fact]
    public void Escape_and_ordinary_commands_leave_it_and_window_choices_do_not()
    {
        using var form = Open();
        form.Welcome();
        form.RunCommand("Theme.Dark");
        Assert.True(form.StartPageShown);
        Shot(form, "start-dark.png");
        form.RunCommand("Theme.Light");
        Click(form, "Word-like");
        Assert.True(form.StartPageShown);
        Assert.Equal(Workspace.WordLike, AppSettings.Load().Workspace);
        Assert.True(Item(form, "Word-like").Chosen);
        HeadlessRenderer.KeyDown(form, Keys.Escape);
        Assert.False(form.StartPageShown);
        form.RunCommand("View.StartPage");
        form.RunCommand("Format.Page");
        Assert.False(form.StartPageShown);
        form.RunCommand("View.StartPage");
        Click(form, "Classic, blue screen");
        Assert.False(form.StartPageShown);
    }

    [Fact]
    public void Files_opened_and_saved_are_listed_newest_first_and_open_again()
    {
        var first = Saved("first.wpd", "one");
        var second = Saved("second.docx", "two");
        using (var form = Open())
        {
            Assert.True(form.OpenPath(first));
            Assert.True(form.OpenPath(second));
            Assert.True(form.OpenPath(first));
        }

        Assert.Equal([first, second], AppSettings.Load().RecentFiles.Select(f => f.Path));
        using var again = Open(800);
        again.Welcome();
        Assert.Equal(["first.wpd", "second.docx"], again.Start.Items.Where(i => i.Kind == StartKind.File).Select(i => i.Text));
        Shot(again, "start-narrow.png");
        File.Delete(first);
        again.RunCommand("View.StartPage");
        Assert.DoesNotContain(again.Start.Items, i => i.Text == "first.wpd");
        Item(again, "second.docx").PerformClick();
        Assert.False(again.StartPageShown);
        Assert.Equal("two", again.View.Document.GetText().Trim());
    }

    [Fact]
    public void The_list_keeps_ten_and_the_settings_dialog_leaves_it_alone()
    {
        var settings = new AppSettings { RecentFiles = [.. Enumerable.Range(0, 14).Select(i => new RecentFile("/x/" + i, DateTime.UtcNow))] };
        Assert.Equal(10, settings.Normalised().RecentFiles.Count);
        using var dialog = new SettingsDialog(settings);
        Assert.Equal(10, dialog.Result.RecentFiles.Count);
        Assert.True(dialog.Result.StartPage);
    }

    private static void LeaveUnsaved(params string[] titles)
    {
        foreach (var title in titles)
            FileOperations.WriteAutosave(Guid.NewGuid().ToString("N"), WpDocument.FromText("text of " + title), title);
    }

    [Fact]
    public void Unsaved_documents_are_offered_first_and_can_be_restored()
    {
        LeaveUnsaved("Letter to tenant");
        using var form = Open();
        form.Welcome();
        Assert.Equal("Restore", form.Start.Items[0].Text);
        Shot(form, "start-recovery.png");
        Click(form, "Restore");
        Assert.False(form.StartPageShown);
        Assert.Equal("text of Letter to tenant", form.View.Document.GetText().Trim());
        Assert.StartsWith("*Recovered Letter to tenant", form.Text, StringComparison.Ordinal);
        // There is a new copy of it, under the document's own name, and the old one is gone.
        var file = Assert.Single(FileOperations.FindAutosaves());
        Assert.Equal("Recovered Letter to tenant", FileOperations.AutosaveTitle(file));
        form.RunCommand("View.StartPage");
        Assert.DoesNotContain(form.Start.Items, i => i.Text == "Restore");
        form.View.Document.Modified = false;
    }

    [Fact]
    public void Discarding_asks_first()
    {
        LeaveUnsaved("a", "b");
        using var form = Open();
        var asked = "";
        form.ConfirmDiscardRecovery = question => { asked = question; return false; };
        form.Welcome();
        Click(form, "Discard");
        Assert.Contains("2 unsaved documents", asked, StringComparison.Ordinal);
        Assert.Equal(2, FileOperations.FindAutosaves().Length);
        form.ConfirmDiscardRecovery = _ => true;
        Click(form, "Discard");
        Assert.Empty(FileOperations.FindAutosaves());
        Assert.Empty(Directory.GetFiles(FileOperations.AutosaveDirectory));
        Assert.True(form.StartPageShown);
        Assert.DoesNotContain(form.Start.Items, i => i.Text == "Discard");
    }
}
