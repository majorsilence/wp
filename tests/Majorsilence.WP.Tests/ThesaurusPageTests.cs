using System.Text;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class ThesaurusPageTests
{
    private const string Fixture = "UTF-8\nglad|2\n(adj)|happy|sad (antonym)\n(noun)|gladiolus\nhappy|1\n(adj)|cheerful\n";

    private static (DocumentView View, ThesaurusPage Page) Open(WpDocument doc, int start, int end)
    {
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(doc, "Test");
        form.View.Select(start, end);
        var words = Thesaurus.Load(new MemoryStream(Encoding.UTF8.GetBytes(Fixture)));
        form.Panel.Thesaurus.Source = () => words;
        form.RunCommand("Tools.Thesaurus");
        return (form.View, form.Panel.Thesaurus);
    }

    [Fact]
    public void A_selected_word_is_replaced_with_its_formatting_and_capitals_kept_as_one_undo_step()
    {
        var doc = WpDocument.FromText("Glad to be here");
        Formatting.ToggleAttribute(doc, 0, 4, Attr.Bold);
        var (view, page) = Open(doc, 0, doc.Count - " to be here".Length);
        Assert.Equal("Glad", page.WordBox.Text);
        Assert.Equal(["(adj) happy", "(noun) gladiolus"], page.MeaningList.Items.Cast<string>());
        Assert.Equal(["happy", "sad (opposite)"], page.SynonymList.Items.Cast<string>());
        page.Replace();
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
        var (view, page) = Open(doc, 3, 3);
        Assert.Equal("glad", page.WordBox.Text);
        page.Replace();
        Assert.Equal("a happy's b", doc.GetText());
        Assert.Equal(1, doc.Slice(0, doc.Count).Count(e => e.Kind == CodeKind.AttrOn));
        Assert.Equal(1, doc.Slice(0, doc.Count).Count(e => e.Kind == CodeKind.AttrOff));
        page.Replace();   // the replacement is now the target
        Assert.Equal("a happy's b", doc.GetText());
        Assert.Equal("happy", view.SelectedText);
    }

    [Fact]
    public void Another_word_can_be_looked_up_and_its_synonym_used()
    {
        var doc = WpDocument.FromText("glad");
        var (_, page) = Open(doc, 0, 4);
        page.WordBox.Text = "happy";
        page.LookUp();
        page.Replace();
        Assert.Equal("cheerful", doc.GetText());
        page.WordBox.Text = "nonesuch";
        page.LookUp();
        Assert.Empty(page.SynonymList.Items);
        Assert.Contains("not in the thesaurus", page.Status, StringComparison.Ordinal);
        page.Replace();
        Assert.Equal("cheerful", doc.GetText());
    }

    [Fact]
    public void With_no_word_at_the_caret_nothing_is_replaced()
    {
        var doc = WpDocument.FromText("a  b\nc");
        var (_, page) = Open(doc, 2, 2);
        Assert.Equal("", page.WordBox.Text);
        page.WordBox.Text = "glad";
        page.LookUp();
        page.Replace();
        Assert.Equal("a  b\nc", doc.GetText());
        Assert.Null(WordFinder.In(doc, 0, doc.Count));   // more than one line
    }

    [Fact]
    public void The_shipped_thesaurus_loads_and_its_licence_is_beside_it()
    {
        var t = ThesaurusPage.LoadData();
        Assert.True(t.Count > 100_000, $"{t.Count} words");
        Assert.Contains(t.LookUp("happy")!.Meanings, m => m.Words.Any(w => w.Text == "glad"));
        Assert.Equal("dog", t.LookUp("dogs")!.Word);
        Assert.Contains("Princeton University", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Thesaurus", "WordNet_license.txt")), StringComparison.Ordinal);
    }
}
