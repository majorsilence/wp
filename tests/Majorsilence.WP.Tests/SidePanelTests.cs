using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>The panel at the right of the page: finding and reviewing while the text stays open to editing.</summary>
[Collection("process-wide UI state")]
public sealed class SidePanelTests : IDisposable
{
    private readonly string oldPath = AppSettings.FilePath;
    private readonly string dir = Directory.CreateTempSubdirectory("wp-panel-").FullName;

    public SidePanelTests()
    {
        HeadlessRenderer.Use();
        AppSettings.FilePath = Path.Combine(dir, "settings.json");
    }

    public void Dispose()
    {
        AppSettings.FilePath = oldPath;
        Directory.Delete(dir, true);
    }

    private static MainForm Open(string text, int width = 1200)
    {
        var form = new MainForm { Width = width, Height = 780 };
        form.Show();
        form.OpenDocument(WpDocument.FromText(text), "Test");
        form.View.CaretIndex = 0;
        return form;
    }

    private static void Shot(MainForm form, string name)
    {
        var png = HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, name), png);
    }

    private static void Click(Control control, Rectangle place)
    {
        var form = control.FindForm()!;
        var at = control.PointToScreen(new Point(place.X + place.Width / 2, place.Y + place.Height / 2));
        HeadlessRenderer.Click(form, at.X - form.Left, at.Y - form.Top, MouseButtons.Left);
    }

    private static PanelStrip Strip(MainForm form) => form.Controls.OfType<PanelStrip>().Single();

    // ---- the panel itself --------------------------------------------------------------------------------------------

    [Fact]
    public void The_strip_opens_and_closes_the_panel_beside_the_page()
    {
        using var form = Open("text");
        Assert.False(form.Panel.Visible);
        var wide = form.View.Width;
        Click(Strip(form), PanelStrip.ButtonBounds(PanelSection.Review));
        Assert.True(form.Panel.Visible);
        Assert.Equal(["Spelling", "Grammar", "Thesaurus", "Redact"], form.Panel.Tabs.Names);
        Assert.True(form.Panel.Tabs.TabBounds(3).Right <= form.Panel.Tabs.Width);
        Assert.Equal(wide - SidePanel.PanelWidth, form.View.Width);
        Click(form.Panel.Tabs, form.Panel.Tabs.TabBounds(2));
        Assert.Same(form.Panel.Thesaurus, form.Panel.Page);
        Click(Strip(form), PanelStrip.ButtonBounds(PanelSection.Find));
        Assert.Same(form.Panel.FindText, form.Panel.Page);
        Click(Strip(form), PanelStrip.ButtonBounds(PanelSection.Review));
        Assert.Same(form.Panel.Thesaurus, form.Panel.Page);   // as it was left
        Click(form.Panel, form.Panel.CloseBounds);
        Assert.False(form.Panel.Visible);
        Assert.Null(Strip(form).Open);
        Assert.True(form.View.Focused);
        Assert.Equal(wide, form.View.Width);
    }

    [Fact]
    public void In_a_narrow_window_the_panel_lies_over_the_page()
    {
        using var form = Open("text", 800);
        var wide = form.View.Width;
        form.RunCommand("Edit.Find");
        Assert.Equal(wide, form.View.Width);
        Assert.Equal((Strip(form).Left, Strip(form).Top, Strip(form).Height), (form.Panel.Right, form.Panel.Top, form.Panel.Height));
        Shot(form, "panel-narrow.png");
        form.Width = 1200;
        Assert.Equal(Strip(form).Left, form.Panel.Right);
        Assert.Equal(form.Panel.Left, form.View.Right);
        Assert.Equal(Strip(form).Top, form.Panel.Top);   // beside the ruler
        form.OpenDocument(WpDocument.FromText("two"), "Two");
        Assert.Equal(Strip(form).Top, form.Panel.Top);   // and under the tabs
    }

    [Fact]
    public void Keys_stay_in_the_panel_until_escape_and_f6_comes_back()
    {
        using var form = Open("one two");
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.F);
        Assert.True(form.Panel.FindText.FindBox.Focused);
        HeadlessRenderer.TextInput(form, "two");
        Assert.Equal("one two", form.View.Document.GetText());
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        Assert.True(form.Panel.FindText.ReplaceBox.Focused);
        for (var i = 0; i < 30 && !form.Panel.FindText.FindBox.Focused; i++) HeadlessRenderer.KeyDown(form, Keys.Tab);
        Assert.True(form.Panel.FindText.FindBox.Focused);   // round again
        HeadlessRenderer.KeyDown(form, Keys.Shift | Keys.Tab);
        Assert.True(form.Panel.Tabs.Focused);
        HeadlessRenderer.KeyDown(form, Keys.Right);
        Assert.Same(form.Panel.FindCodes, form.Panel.Page);
        HeadlessRenderer.KeyDown(form, Keys.Left);
        HeadlessRenderer.KeyDown(form, Keys.Tab);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.A);   // the box's own
        Assert.False(form.View.HasSelection);
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal("two", form.View.SelectedText);
        HeadlessRenderer.KeyDown(form, Keys.Escape);
        Assert.True(form.View.Focused && form.Panel.Visible);
        HeadlessRenderer.KeyDown(form, Keys.F6);
        HeadlessRenderer.KeyDown(form, Keys.F6);
        Assert.True(form.Panel.ContainsFocus);
        HeadlessRenderer.KeyDown(form, Keys.F6);
        Assert.True(form.View.Focused);
    }

    [Fact]
    public void Classic_has_a_blue_panel_that_escape_closes()
    {
        using var form = Open("Teh text");
        form.RunCommand("Workspace.Classic");
        Assert.False(Strip(form).Visible);
        form.RunCommand("Tools.SpellCheck");
        Assert.Equal(form.ClientSize.Width, form.Panel.Right);
        Assert.Equal(Palette.Blue.Bar.ToArgb(), form.Panel.BackColor.ToArgb());
        Assert.NotNull(form.Panel.ThemeScope);
        Shot(form, "panel-classic.png");
        HeadlessRenderer.KeyDown(form, Keys.Escape);
        Assert.False(form.Panel.Visible);
        Assert.True(form.View.Focused);
        form.RunCommand("Workspace.Standard");
        form.RunCommand("Theme.Dark");
        form.RunCommand("Tools.SpellCheck");
        Assert.Null(form.Panel.ThemeScope);
        Shot(form, "panel-dark.png");
        form.RunCommand("Theme.Light");
    }

    // ---- find --------------------------------------------------------------------------------------------------------

    [Fact]
    public void Text_is_found_and_replaced_and_undo_takes_it_back()
    {
        using var form = Open("one Two two two");
        form.View.Select(4, 7);
        form.RunCommand("Edit.Replace");
        var page = form.Panel.FindText;
        Assert.True(page.ReplaceBox.Focused);
        Assert.Equal("Two", page.FindBox.Text);
        page.ReplaceBox.Text = "2";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Equal("one 2 two two", form.View.Document.GetText());
        Assert.Equal("two", form.View.SelectedText);
        page.ReplaceAll();
        Assert.Equal(("one 2 2 2", "Replaced 2 matches."), (form.View.Document.GetText(), page.Status));
        Shot(form, "panel-find.png");
        form.RunCommand("Edit.Undo");
        Assert.Equal("one 2 two two", form.View.Document.GetText());
        page.FindBox.Text = "nonesuch";
        page.Search(false);
        Assert.Equal("Not found.", page.Status);
        page.FindBox.Text = "";
        page.ReplaceAll();
        Assert.Equal("one 2 two two", form.View.Document.GetText());
    }

    [Fact]
    public void Codes_are_found_and_replaced()
    {
        using var form = Open("one two");
        Formatting.ToggleAttribute(form.View.Document, 4, 7, Attr.Bold);
        form.RunCommand("Edit.FindCode");
        var page = form.Panel.FindCodes;
        page.CodeBox.SelectedIndex = CodeSearch.Codes.ToList().FindIndex(c => c.Label.Contains("Bold", StringComparison.Ordinal));
        page.Search(false);
        Assert.Equal((4, 5), (form.View.Selection.Start, form.View.Selection.End));
        Shot(form, "panel-codes.png");
        page.WithBox.SelectedIndex = page.WithBox.Items.Cast<string>().ToList().FindIndex(c => c.Contains("Italic", StringComparison.Ordinal));
        page.ReplaceAll();
        Assert.True(form.View.Document.StateAt(6) is var s && s.Has(Attr.Italic) && !s.Has(Attr.Bold));
        page.CodeBox.SelectedIndex = page.CodeBox.SelectedIndex == 0 ? 1 : 0;
        page.CodeBox.SelectedIndex = CodeSearch.Codes.ToList().FindIndex(c => c.Label.Contains("Bold", StringComparison.Ordinal));
        page.Search(false);
        Assert.StartsWith("No ", page.Status, StringComparison.Ordinal);
    }

    // ---- spelling ----------------------------------------------------------------------------------------------------

    [Fact]
    public void Spelling_goes_round_once_from_the_caret_and_keeps_formatting()
    {
        using var form = Open("Teh first. The recieve word. Anothr seperate one.");
        var doc = form.View.Document;
        var bold = doc.GetText().IndexOf("ieve", StringComparison.Ordinal);
        Formatting.ToggleAttribute(doc, bold, bold + 4, Attr.Bold);   // half of the word
        form.View.CaretIndex = 8;
        HeadlessRenderer.KeyDown(form, form.CommandFor(Keys.F7) == "Tools.SpellCheck" ? Keys.F7 : Keys.Control | Keys.F1);
        var page = form.Panel.Spelling;
        Assert.Equal("recieve", page.Word);
        Assert.Equal("Teh first. The recieve word. Anothr seperate\u2026", page.Context);
        Assert.Contains("receive", page.SuggestionList.Items.Cast<string>());
        Assert.True(page.Replacement.Focused);
        Shot(form, "panel-spelling.png");
        page.Replacement.Text = "receive";
        HeadlessRenderer.KeyDown(form, Keys.Enter);
        Assert.Contains("The receive word", doc.GetText(), StringComparison.Ordinal);
        Assert.False(doc.StateAt(doc.Count).Has(Attr.Bold));
        Assert.Equal("Anothr", page.Word);
        page.Skip();
        Assert.Equal("seperate", page.Word);
        page.Skip();
        Assert.Equal("Teh", page.Word);   // round to the start
        page.Skip();
        Assert.Equal(("", "No more misspelled words."), (page.Word, page.Head));
        page.Skip();   // now "Check again"
        Assert.NotEqual("", page.Word);
    }

    [Fact]
    public void Spelling_works_while_marking_is_off_and_replaces_all()
    {
        using var form = Open("seperate one and seperate two, Seperate three");
        form.View.SpellCheckAsYouGo = false;
        form.RunCommand("Tools.SpellCheck");
        var page = form.Panel.Spelling;
        Assert.Equal("seperate", page.Word);
        Assert.False(page.MarkBox.Checked);
        page.Replacement.Text = "separate";
        page.ReplaceAll();
        Assert.Equal("separate one and separate two, Seperate three", form.View.Document.GetText());
        Assert.Equal("Seperate", page.Word);
        form.RunCommand("Edit.Undo");
        Assert.Equal("seperate one and seperate two, Seperate three", form.View.Document.GetText());
        page.MarkBox.Checked = true;
        Assert.True(form.View.SpellCheckAsYouGo);
    }

    [Fact]
    public void The_text_can_be_edited_while_spelling_is_open()
    {
        using var form = Open("One seperate word and anothr.");
        form.RunCommand("Tools.SpellCheck");
        var page = form.Panel.Spelling;
        Assert.Equal("seperate", page.Word);
        // Typing before the word moves it along.
        form.View.Focus();
        form.View.CaretIndex = 0;
        HeadlessRenderer.TextInput(form, "Well: ");
        Assert.Equal("seperate", page.Word);
        page.Replacement.Text = "separate";
        page.Replace();
        Assert.Equal("Well: One separate word and anothr.", form.View.Document.GetText());
        Assert.Equal("anothr", page.Word);
        // Typing in the word itself: the panel waits, and leaves the caret alone.
        form.View.Focus();
        form.View.CaretIndex = form.View.Document.Count - 2;
        HeadlessRenderer.TextInput(form, "e");
        Assert.Equal(("", "The text was changed."), (page.Word, page.Head));
        Assert.False(form.View.HasSelection);
        page.Replace();
        Assert.Equal("Well: One separate word and another.", form.View.Document.GetText());
        page.Skip();
        Assert.Equal("No more misspelled words.", page.Head);
    }

    [Fact]
    public void Another_document_starts_the_page_over()
    {
        using var form = Open("One seperate word");
        form.RunCommand("Tools.SpellCheck");
        form.OpenDocument(WpDocument.FromText("Short"), "Two");
        var page = form.Panel.Spelling;
        Assert.Equal("", page.Word);
        page.Replace();
        Assert.Equal("Short", form.View.Document.GetText());
        form.RunCommand("Window.Next");
        Assert.Equal("seperate", page.Word);
    }

    // ---- the others --------------------------------------------------------------------------------------------------

    [Fact]
    public void Grammar_says_it_is_off_and_a_click_on_its_tab_sends_nothing()
    {
        using var form = Open("text");
        form.RunCommand("Tools.GrammarCheck");
        Assert.Contains("Grammar check is off", form.Panel.Grammar.Status, StringComparison.Ordinal);
        // An address nobody answers at: had anything been sent, the page would say so.
        form.ApplySettings(new AppSettings { GrammarCheck = true, GrammarAddress = "http://127.0.0.1:1" });
        form.Panel.Show(PanelSection.Review, 0, false);
        form.Panel.Show(PanelSection.Review, 1, false);
        Assert.StartsWith("Check sends", form.Panel.Grammar.Status, StringComparison.Ordinal);
        Shot(form, "panel-grammar.png");
    }

    [Fact]
    public void The_thesaurus_follows_the_caret_and_does_not_replace_a_word_that_changed()
    {
        using var form = Open("happy days");
        form.RunCommand("Tools.Thesaurus");
        var page = form.Panel.Thesaurus;
        Assert.Equal("happy", page.WordBox.Text);
        Shot(form, "panel-thesaurus.png");
        form.View.Focus();
        form.View.CaretIndex = 8;
        Assert.Equal("days", page.WordBox.Text);
        form.Panel.FocusPage();
        form.View.Document.Delete(6, 4);
        page.Replace();
        Assert.Equal("happy ", form.View.Document.GetText());
    }

    [Fact]
    public void Marks_for_redaction_are_listed_as_they_are_made()
    {
        using var form = Open("one two");
        form.RunCommand("Tools.SaveRedacted");
        var page = form.Panel.Redaction;
        Assert.Empty(page.MarkList.Items);
        form.View.Select(0, 3);
        form.RunCommand("Tools.MarkForRedaction");
        Assert.Equal(["one"], page.MarkList.Items.Cast<string>());
        Shot(form, "panel-redact.png");
        page.Unmark();
        Assert.Empty(page.MarkList.Items);
        Assert.False(form.View.Document.StateAt(2).Has(Attr.Redact));
    }

    [Fact]
    public void A_macro_goes_on_when_a_command_opens_the_panel_and_a_search_in_it_is_recorded()
    {
        using var form = Open("one two");
        form.Player.Play("Tools.SpellCheck()\nEdit.Find()\nType(\"X\")\n");
        Assert.True(form.Panel.Visible);
        Assert.Contains("X", form.View.Document.GetText(), StringComparison.Ordinal);
        form.StartRecording("find");
        form.RunCommand("Edit.Find");
        form.Panel.FindText.FindBox.Text = "two";
        form.Panel.FindText.Search(false);
        var dirBefore = Macros.MacroStore.Directory;
        Macros.MacroStore.Directory = dir;
        try { Assert.Contains("Find(\"two\")", form.StopRecording(), StringComparison.Ordinal); }
        finally { Macros.MacroStore.Directory = dirBefore; }
    }
}
