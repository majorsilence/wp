using Majorsilence.WP.Controls;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class MainFormTests
{
    private static MainForm Open()
    {
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.View.Focus();
        return form;
    }

    [Fact]
    public void MainForm_renders_headless()
    {
        var form = Open();
        var png = HeadlessRenderer.CapturePng(form, 1100, 780);
        Assert.True(png.Length > 1000);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
        Assert.Equal("Document1 - Majorsilence.WP", form.Text);
    }

    [Fact]
    public void Typing_updates_the_document_title_and_position_bar()
    {
        var form = Open();
        HeadlessRenderer.TextInput(form, "Hello");
        Assert.Equal("Hello", form.View.Document.GetText());
        Assert.StartsWith("*Document1", form.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Writes_a_pdf_with_one_page_per_laid_out_page()
    {
        var form = Open();
        HeadlessRenderer.TextInput(form, "Hello PDF");
        for (var i = 0; i < 3; i++) form.View.Document.Insert(form.View.Document.Count, Element.HPg);
        form.View.Document.InsertText(form.View.Document.Count, "last page");
        var path = Path.Combine(Path.GetTempPath(), "wp-test-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            form.WritePdf(path);
            var bytes = File.ReadAllBytes(path);
            var text = System.Text.Encoding.Latin1.GetString(bytes);
            Assert.StartsWith("%PDF-", text, StringComparison.Ordinal);
            Assert.Equal(4, System.Text.RegularExpressions.Regex.Count(text, "/Type\\s*/Page[^s]"));
        }
        finally { if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.Copy(path, Path.Combine(d, "out.pdf"), true); File.Delete(path); }
    }

    [Fact]
    public void Autosave_writes_unsaved_documents_and_deletes_them_when_saved()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wp-autosave-" + Guid.NewGuid().ToString("N"));
        var saved = FileOperations.AutosaveDirectory;
        FileOperations.AutosaveDirectory = dir;
        try
        {
            var form = Open();
            form.AutosaveNow();
            Assert.Empty(FileOperations.FindAutosaves());   // nothing modified yet
            HeadlessRenderer.TextInput(form, "unsaved words");
            form.AutosaveNow();
            var files = FileOperations.FindAutosaves();
            Assert.Single(files);
            Assert.Equal("unsaved words", Wp6Format.Read(File.ReadAllBytes(files[0])).GetText());
            FileOperations.DeleteAutosave(Path.GetFileNameWithoutExtension(files[0]));
            Assert.Empty(FileOperations.FindAutosaves());
        }
        finally
        {
            FileOperations.AutosaveDirectory = saved;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Saving_as_wp6_keeps_headers_so_there_is_no_warning()
    {
        var doc = new WpDocument();
        Assert.False(FileOperations.WouldLoseHeaderFooter(doc));
        doc.Page.Header = new HeaderFooter("Title");
        Assert.False(FileOperations.WouldLoseHeaderFooter(doc));
        var fromWp6 = Wp6Format.Read(Majorsilence.WP.Document.Tests.CrossCheck.Write(doc));
        Assert.Equal("Title", fromWp6.Page.Header!.Text);
        Assert.False(FileOperations.WouldLoseHeaderFooter(new WpDocument { Preserved = fromWp6.Preserved }));
    }

    [Fact]
    public void Page_numbering_adds_and_removes_the_number()
    {
        HeadlessRenderer.Use();
        var page = new PageSetup();
        var dialog = new PageNumberDialog();
        dialog.Apply(page);
        Assert.Equal(HeaderFooter.PageNumber.ToString(), page.Footer!.Text);
        page.Footer = new HeaderFooter("Confidential", Justification.Left);
        dialog.Apply(page);
        Assert.Equal("Confidential\n" + HeaderFooter.PageNumber, page.Footer!.Text);
        dialog.Apply(page);   // applying again must not add a second number
        Assert.Equal("Confidential\n" + HeaderFooter.PageNumber, page.Footer!.Text);
    }

    [Fact]
    public void Header_and_footer_are_drawn_on_the_page_and_in_the_pdf()
    {
        var form = Open();
        HeadlessRenderer.TextInput(form, "Body");
        form.View.Document.Page.Header = new HeaderFooter("Quarterly Report");
        form.View.Document.Page.Footer = new HeaderFooter("Page " + HeaderFooter.PageNumber, Justification.Right);
        form.View.ApplyHeaderFooter();
        Assert.True(HeadlessRenderer.CapturePng(form, 1100, 780).Length > 1000);
        var path = Path.Combine(Path.GetTempPath(), "wp-hf-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            form.WritePdf(path);
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("pdftotext", [path, "-"]) { RedirectStandardOutput = true })!;
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            Assert.Contains("Quarterly Report", text, StringComparison.Ordinal);
            Assert.Contains("Page 1", text, StringComparison.Ordinal);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void A_footnote_is_drawn_on_the_page_and_printed_to_the_pdf()
    {
        var form = Open();
        HeadlessRenderer.TextInput(form, "Body text");
        form.View.InsertFootnote("Source: the annual report");
        Assert.Null(FileOperations.Wp6Losses(form.View.Document));   // notes are written to .wpd, so there is nothing to warn about
        Assert.True(HeadlessRenderer.CapturePng(form, 1100, 780).Length > 1000);
        var path = Path.Combine(Path.GetTempPath(), "wp-fn-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            form.WritePdf(path);
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("pdftotext", [path, "-"]) { RedirectStandardOutput = true })!;
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            Assert.Contains("1 Source: the annual report", text, StringComparison.Ordinal);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Settings_round_trip_through_their_file_and_a_damaged_file_gives_the_defaults()
    {
        var old = AppSettings.FilePath;
        var dir = Path.Combine(Path.GetTempPath(), "wp-settings-" + Guid.NewGuid().ToString("N"));
        try
        {
            AppSettings.FilePath = Path.Combine(dir, "settings.json");
            Assert.Equal(120, AppSettings.Load().AutosaveSeconds);
            Assert.True(new AppSettings { AutosaveSeconds = 30, SpellAsYouGo = false, View = ViewMode.TwoPages }.Save());
            var back = AppSettings.Load();
            Assert.Equal(30, back.AutosaveSeconds);
            Assert.False(back.SpellAsYouGo);
            Assert.Equal(ViewMode.TwoPages, back.View);
            File.WriteAllText(AppSettings.FilePath, "{ not json");
            Assert.Equal(120, AppSettings.Load().AutosaveSeconds);
            File.WriteAllText(AppSettings.FilePath, "{\"AutosaveSeconds\": 1}");
            Assert.Equal(10, AppSettings.Load().AutosaveSeconds);
            var form = Open();
            form.ApplySettings(new AppSettings { SpellAsYouGo = false, QuickCorrect = false, View = ViewMode.Draft });
            Assert.False(form.View.SpellCheckAsYouGo);
            Assert.False(form.View.QuickCorrectEnabled);
            Assert.Equal(ViewMode.Draft, form.View.Mode);
        }
        finally
        {
            AppSettings.FilePath = old;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Templates_list_the_starters_and_saved_files_and_create_untitled_copies()
    {
        var old = Templates.Directory;
        var dir = Path.Combine(Path.GetTempPath(), "wp-templates-" + Guid.NewGuid().ToString("N"));
        try
        {
            Templates.Directory = dir;
            Assert.Equal(["Letter", "Memo", "Report"], Templates.List());
            var letter = Templates.Create("letter")!;
            Assert.Contains("Dear [name]", letter.GetText(), StringComparison.Ordinal);
            Assert.Null(letter.FilePath);
            var report = Templates.Create("Report")!;
            Assert.NotNull(report.Page.Footer);

            var mine = WpDocument.FromText("Company letterhead\nBody");
            mine.Page.Header = new HeaderFooter("Acme Ltd");
            var path = Templates.Save(mine, "Acme: letter?");
            Assert.True(File.Exists(path));
            Assert.Equal(dir, Path.GetDirectoryName(path));
            Assert.Contains("Acme letter", Templates.List());
            var copy = Templates.Create("Acme letter")!;
            Assert.Equal("Company letterhead\nBody", copy.GetText());
            Assert.Equal("Acme Ltd", copy.Page.Header!.Text);
            Assert.Null(copy.FilePath);
            Assert.Null(Templates.Create("../escape"));
            Assert.Throws<ArgumentException>(() => Templates.Save(mine, "  "));
        }
        finally
        {
            Templates.Directory = old;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Alt_F3_toggles_Reveal_Codes()
    {
        var form = Open();
        Assert.False(form.IsRevealCodesShown);
        HeadlessRenderer.KeyDown(form, Keys.Alt | Keys.F3);
        Assert.True(form.IsRevealCodesShown);
        HeadlessRenderer.KeyDown(form, Keys.Alt | Keys.F3);
        Assert.False(form.IsRevealCodesShown);
    }

    [Fact]
    public void Ctrl_B_on_a_selection_shows_boldness_in_the_document()
    {
        var form = Open();
        HeadlessRenderer.TextInput(form, "make bold");
        form.View.Select(5, 9);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.B);
        Assert.True(form.View.Document.StateAt(7).Has(Attr.Bold));
    }

    [Fact]
    public void Reveal_Codes_shows_the_codes_and_the_whole_window_renders()
    {
        var form = Open();
        HeadlessRenderer.TextInput(form, "make bold");
        form.View.Select(5, 9);
        HeadlessRenderer.KeyDown(form, Keys.Control | Keys.B);
        form.SetRevealCodes(true);
        var png = HeadlessRenderer.CapturePng(form, 1100, 780);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wp-main.png"), png);
        Assert.True(png.Length > 2000);
    }

    [Fact]
    public void Save_and_open_round_trips_through_a_wpd_file()
    {
        var form = Open();
        HeadlessRenderer.TextInput(form, "Saved text");
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wp-test-" + Guid.NewGuid().ToString("N") + ".wpd");
        try
        {
            FileOperations.Save(form.View.Document, path);
            Assert.True(System.IO.File.Exists(path));
            Assert.True(form.OpenPath(path));
            Assert.Equal("Saved text", form.View.Document.GetText());
            Assert.False(form.View.Document.Modified);
        }
        finally
        {
            System.IO.File.Delete(path);
            System.IO.File.Delete(path + ".bak");
        }
    }

    [Fact]
    public void Symbol_dialog_offers_each_set_and_renders()
    {
        Assert.Contains('€', SymbolDialog.CharactersOf("Currency"));
        Assert.Contains('Ω', SymbolDialog.CharactersOf("Greek"));
        using var dialog = new SymbolDialog();
        Assert.True(HeadlessRenderer.CapturePng(dialog, 410, 340).Length > 1000);
        Assert.Equal("", dialog.Chosen);
    }
}
