using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>The tabs of the open documents and the line at the bottom of the window.</summary>
[Collection("process-wide UI state")]
public sealed class TabsAndStatusTests : IDisposable
{
    private readonly string oldPath = AppSettings.FilePath;
    private readonly string dir = Directory.CreateTempSubdirectory("wp-tabs-").FullName;

    public TabsAndStatusTests()
    {
        HeadlessRenderer.Use();
        AppSettings.FilePath = Path.Combine(dir, "settings.json");
    }

    public void Dispose()
    {
        AppSettings.FilePath = oldPath;
        Directory.Delete(dir, true);
    }

    private static MainForm Open(params string[] titles)
    {
        var form = new MainForm { Width = 1200, Height = 780 };
        form.Show();
        foreach (var title in titles) form.OpenDocument(WpDocument.FromText("The text of " + title), title);
        form.View.Focus();
        return form;
    }

    private static void Shot(MainForm form, string name)
    {
        var png = HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, name), png);
    }

    private static DocumentTabs Tabs(MainForm form) => form.Controls.OfType<DocumentTabs>().Single();

    private static StatusLine Status(MainForm form) => form.Controls.OfType<StatusLine>().Single();

    private static string Text(MainForm form, string name) => Status(form).Texts.Single(t => t.Name == name).Text;

    private static void Click(Control control, Rectangle place, MouseButtons button = MouseButtons.Left)
    {
        Assert.False(place.IsEmpty);
        var form = control.FindForm()!;
        Pointer.Click(form, control, new Point(place.X + place.Width / 2, place.Y + place.Height / 2), button);
    }

    [Fact]
    public void Tabs_appear_with_the_second_document_and_show_the_one_that_is_clicked()
    {
        using var form = Open("One");
        var tabs = Tabs(form);
        Assert.False(tabs.Visible);
        form.OpenDocument(WpDocument.FromText("two"), "Two");
        Assert.True(tabs.Visible);
        Assert.Equal((1, "Two - Majorsilence.WP"), (tabs.SelectedTab, form.Text));
        form.View.CaretIndex = 2;
        Click(tabs, new Rectangle(tabs.TabBounds(0).X, tabs.TabBounds(0).Y, 40, 28));
        Assert.Equal((0, "One - Majorsilence.WP"), (tabs.SelectedTab, form.Text));
        Assert.True(form.View.Focused);
        HeadlessRenderer.TextInput(form, "x");
        Assert.Equal([true, false], tabs.Tabs.Select(t => t.Unsaved));
        Assert.True(form.Controls.OfType<CommandBar>().Single().Items.Single(i => i.Name == "Undo").Enabled);   // at the first letter
        Shot(form, "tabs.png");
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Tab);
        Assert.Equal(1, tabs.SelectedTab);
        Assert.Equal(2, form.View.CaretIndex);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Shift | Keys.Tab);
        Assert.Equal(0, tabs.SelectedTab);
        Click(tabs, tabs.NewBounds);
        Assert.Equal((3, 2), (tabs.Tabs.Count, tabs.SelectedTab));
    }

    [Fact]
    public void Closing_a_tab_leaves_the_document_shown_unless_it_is_that_one()
    {
        using var form = Open("One", "Two", "Three", "Four");
        var tabs = Tabs(form);
        Click(tabs, tabs.CloseBounds(0));
        Assert.Equal(["Two", "Three", "Four"], tabs.Tabs.Select(t => t.Title));
        Assert.Equal(2, tabs.SelectedTab);
        Click(tabs, tabs.TabBounds(0), MouseButtons.Middle);
        Assert.Equal(["Three", "Four"], tabs.Tabs.Select(t => t.Title));
        Click(tabs, new Rectangle(tabs.TabBounds(0).X, tabs.TabBounds(0).Y, 40, 28));
        Click(tabs, tabs.CloseBounds(0));
        Assert.Equal("The text of Four", form.View.Document.GetText());
        Assert.False(tabs.Visible);
        // The change that comes next belongs to the document left, not to one that was closed.
        HeadlessRenderer.TextInput(form, "x");
        Assert.Equal("*Four - Majorsilence.WP", form.Text);
    }

    [Fact]
    public void With_many_documents_the_one_shown_has_a_tab_and_the_rest_are_in_a_list()
    {
        using var form = Open([.. Enumerable.Range(1, 20).Select(i => "A document with a long name " + i)]);
        var tabs = Tabs(form);
        foreach (var i in new[] { 19, 0, 10 })
        {
            tabs.DocumentList().Items.OfType<ToolStripMenuItem>().ElementAt(i).PerformClick();
            Assert.Equal(i, tabs.SelectedTab);
            Assert.False(tabs.TabBounds(i).IsEmpty);
            Assert.True(tabs.TabBounds(i).Right < tabs.Width);
        }

        Shot(form, "tabs-many.png");
        form.Width = 420;
        Assert.False(tabs.TabBounds(10).IsEmpty);
        Shot(form, "tabs-narrow.png");
    }

    [Fact]
    public void Ctrl_tab_changes_the_document_and_tab_alone_still_moves_in_a_table()
    {
        using var form = Open("One", "Two");
        form.View.CaretIndex = 0;
        form.View.InsertTable(1, 2);
        var at = form.View.CaretIndex;
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        Assert.Equal(1, Tabs(form).SelectedTab);
        Assert.True(form.View.CaretIndex > at);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.Tab);
        Assert.Equal(0, Tabs(form).SelectedTab);
        Assert.Equal("The text of One", form.View.Document.GetText());
    }

    [Fact]
    public void The_status_line_says_where_the_caret_is_and_what_state_the_document_is_in()
    {
        using var form = Open("One");
        Assert.StartsWith("Page 1 of 1   Ln ", Text(form, "Go to a page"), StringComparison.Ordinal);
        Assert.Equal(("Insert", "4 words", ""), (Text(form, "Insert or typeover"), Text(form, "Word count"), Text(form, "Whether the changes are saved")));
        form.View.CaretIndex = form.View.Document.Count;
        HeadlessRenderer.TextInput(form, " and");
        HeadlessRenderer.TextInput(form, " more");
        Assert.Equal(("6 words", "Not saved"), (Text(form, "Word count"), Text(form, "Whether the changes are saved")));
        form.View.Document.FilePath = Path.Combine(dir, "One.wpd");
        form.RunCommand("File.Save");
        Assert.Equal("Saved", Text(form, "Whether the changes are saved"));
        var status = Status(form);
        Click(status, status.Texts.Single(t => t.Name == "Insert or typeover").Bounds);
        Assert.True(form.View.Typeover);
        Assert.Equal("Typeover", Text(form, "Insert or typeover"));
        form.StartRecording("x");
        Assert.Equal("Recording", Text(form, "Insert or typeover"));
        Click(status, status.Texts.Single(t => t.Name == "Insert or typeover").Bounds);
        Assert.False(form.Recording);
        Shot(form, "status.png");
    }

    [Fact]
    public void The_status_line_changes_the_view_and_the_zoom()
    {
        using var form = Open("One");
        var status = Status(form);
        Click(status, status.ViewBounds(2));
        Assert.Equal(ViewMode.TwoPages, form.View.Mode);
        Click(status, status.ViewBounds(1));
        var slider = status.SliderBounds;
        Click(status, slider);
        Assert.Equal(1, form.View.Zoom);
        Click(status, new Rectangle(slider.Right - 6, slider.Y, 4, slider.Height));
        Assert.Equal(4, form.View.Zoom);
        Click(status, new Rectangle(slider.X + 2, slider.Y, 4, slider.Height));
        Assert.Equal(0.25, form.View.Zoom);
        var larger = new Rectangle(slider.Right, slider.Y, 24, slider.Height);
        Click(status, larger);
        Assert.Equal(0.3, form.View.Zoom, 6);
        Click(status, larger);
        Assert.Equal(0.4, form.View.Zoom, 6);
        Click(status, new Rectangle(slider.X - 24, slider.Y, 24, slider.Height));
        Assert.Equal(0.3, form.View.Zoom, 6);
        status.ZoomMenu!().Items.OfType<ToolStripMenuItem>().First(i => i.Text.Contains("200", StringComparison.Ordinal)).PerformClick();
        Assert.Equal(2, form.View.Zoom);

        // Narrow: the slider goes, the percentage stays.
        form.Width = 560;
        Assert.True(status.SliderBounds.IsEmpty);
        Assert.False(status.PercentBounds.IsEmpty);
    }

    [Fact]
    public void A_right_click_on_the_page_keeps_the_selection_and_offers_the_clipboard()
    {
        using var form = Open("One");
        form.View.Select(4, 8);
        Click(form.View, new Rectangle(300, 100, 10, 10), MouseButtons.Right);
        Assert.Equal((4, 8), (form.View.Selection.Start, form.View.Selection.End));
        var menu = form.PageMenu();
        Assert.Equal(4, menu.Items.OfType<ToolStripMenuItem>().Count());
        menu.Items.OfType<ToolStripMenuItem>().First().PerformClick();
        Assert.Equal("The  of One", form.View.Document.GetText());
        menu.Items.OfType<ToolStripMenuItem>().Last().PerformClick();
        Assert.Equal((0, form.View.Document.Count), (form.View.Selection.Start, form.View.Selection.End));
    }

    [Fact]
    public void Classic_has_its_own_line_and_no_tabs()
    {
        using var form = Open("One", "Two");
        form.RunCommand("Workspace.Classic");
        Assert.False(Tabs(form).Visible);
        Assert.StartsWith("Doc 2  Two", Text(form, "Document"), StringComparison.Ordinal);
        Assert.Equal(Palette.Blue, Status(form).Palette);
        Assert.True(Status(form).PercentBounds.IsEmpty);
        Shot(form, "classic-line.png");
        form.RunCommand("Workspace.Standard");
        Assert.True(Tabs(form).Visible);
        Assert.Equal("", Text(form, "Document"));
        Assert.Equal("4 words", Text(form, "Word count"));
        form.RunCommand("Theme.Dark");
        Shot(form, "tabs-dark.png");
        using var after = new Majorsilence.Forms.Drawing.Bitmap(new MemoryStream(HeadlessRenderer.CapturePng(form, form.Width, form.Height)));
        Assert.Equal(Palette.Night.Window.ToArgb(), after.Pixel(form, 300, 18).ToArgb());   // the title bar as well
        for (var button = 0; button < 3; button++)
        {
            var left = form.Width - 1 - 46 * (button + 1);
            // Every device pixel: the marks on the buttons are one of them wide at any scale.
            int Device(int logical) => (int)(logical * form.Scaling);
            Assert.Contains(Enumerable.Range(Device(left), Device(46)).SelectMany(x => Enumerable.Range(Device(4), Device(26)).Select(y => after.GetPixel(x, y))), c => c.R > 180 && c.G > 180 && c.B > 180);
        }

        form.RunCommand("Theme.Light");
    }
}
