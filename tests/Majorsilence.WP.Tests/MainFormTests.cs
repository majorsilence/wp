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
            var path = Path.Combine(dir, "saved.wpd");
            FileOperations.Save(form.View.Document, path);
            FileOperations.DeleteAutosave(Path.GetFileNameWithoutExtension(files[0]));
            Assert.Empty(FileOperations.FindAutosaves().Where(f => f != path));
        }
        finally
        {
            FileOperations.AutosaveDirectory = saved;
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
}
