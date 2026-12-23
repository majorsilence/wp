using System.Text;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class ThesaurusDialogTests
{
    private const string Fixture = "UTF-8\nglad|2\n(adj)|happy|sad (antonym)\n(noun)|gladiolus\nhappy|1\n(adj)|cheerful\n";

    private static (DocumentView View, ThesaurusDialog Dialog) Open(WpDocument doc, int start, int end)
    {
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(doc, "Test");
        form.View.Select(start, end);
        return (form.View, new ThesaurusDialog(form.View, Thesaurus.Load(new MemoryStream(Encoding.UTF8.GetBytes(Fixture)))));
    }

    [Fact]
    public void A_selected_word_is_replaced_with_its_formatting_and_capitals_kept_as_one_undo_step()
    {
        var doc = WpDocument.FromText("Glad to be here");
        Formatting.ToggleAttribute(doc, 0, 4, Attr.Bold);
        var (view, dialog) = Open(doc, 0, doc.Count - " to be here".Length);
        Assert.Equal("Glad", dialog.WordBox.Text);
        Assert.Equal(["(adj) happy", "(noun) gladiolus"], dialog.MeaningList.Items.Cast<string>());
        Assert.Equal(["happy", "sad (opposite)"], dialog.SynonymList.Items.Cast<string>());
        dialog.Replace();
        Assert.Equal("Happy to be here", doc.GetText());
        Assert.Equal([CodeKind.AttrOn, CodeKind.Char, CodeKind.Char, CodeKind.Char, CodeKind.Char, CodeKind.Char, CodeKind.AttrOff, CodeKind.Char],
            doc.Slice(0, 8).Select(e => e.Kind));
        view.Undo();
        Assert.Equal("Glad to be here", doc.GetText());
    }

    [Fact]
    public void Codes_inside_the_word_survive_and_the_word_at_the_caret_leaves_its_possessive()
    {
        var doc = WpDocument.FromText("a glad's b");
        Formatting.ToggleAttribute(doc, 4, 6, Attr.Bold);   // "gl" plain, "ad" bold
        var (view, dialog) = Open(doc, 3, 3);
        Assert.Equal("glad", dialog.WordBox.Text);
        dialog.Replace();
        Assert.Equal("a happy's b", doc.GetText());
        Assert.Equal(1, doc.Slice(0, doc.Count).Count(e => e.Kind == CodeKind.AttrOn));
        Assert.Equal(1, doc.Slice(0, doc.Count).Count(e => e.Kind == CodeKind.AttrOff));
        dialog.Replace();   // the replacement is now the target
        Assert.Equal("a happy's b", doc.GetText());
        Assert.Equal("happy", view.SelectedText);
    }

    [Fact]
    public void Another_word_can_be_looked_up_and_its_synonym_used()
    {
        var doc = WpDocument.FromText("glad");
        var (_, dialog) = Open(doc, 0, 4);
        dialog.WordBox.Text = "happy";
        dialog.LookUp();
        dialog.Replace();
        Assert.Equal("cheerful", doc.GetText());
        dialog.WordBox.Text = "nonesuch";
        dialog.LookUp();
        Assert.Empty(dialog.SynonymList.Items);
        Assert.Contains("not in the thesaurus", dialog.Status, StringComparison.Ordinal);
        dialog.Replace();
        Assert.Equal("cheerful", doc.GetText());
    }

    [Fact]
    public void With_no_word_at_the_caret_nothing_is_replaced()
    {
        var doc = WpDocument.FromText("a  b\nc");
        var (_, dialog) = Open(doc, 2, 2);
        Assert.Equal("", dialog.WordBox.Text);
        dialog.WordBox.Text = "glad";
        dialog.LookUp();
        dialog.Replace();
        Assert.Equal("a  b\nc", doc.GetText());
        Assert.Null(WordFinder.In(doc, 0, doc.Count));   // more than one line
    }

    [Fact]
    public void The_shipped_thesaurus_loads_and_its_licence_is_beside_it()
    {
        var t = ThesaurusDialog.LoadData();
        Assert.True(t.Count > 100_000, $"{t.Count} words");
        Assert.Contains(t.LookUp("happy")!.Meanings, m => m.Words.Any(w => w.Text == "glad"));
        Assert.Equal("dog", t.LookUp("dogs")!.Word);
        Assert.Contains("Princeton University", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Thesaurus", "WordNet_license.txt")), StringComparison.Ordinal);
    }

    [Fact]
    public void Dialog_renders()
    {
        var doc = WpDocument.FromText("happy");
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(doc, "Test");
        var dialog = new ThesaurusDialog(form.View, ThesaurusDialog.LoadData());
        dialog.Show();
        var png = HeadlessRenderer.CapturePng(dialog, dialog.Width, dialog.Height);
        Assert.True(png.Length > 1000);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, "thesaurus.png"), png);
    }
}
