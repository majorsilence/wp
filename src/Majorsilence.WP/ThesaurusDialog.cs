using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Looks up the word at the caret (or the selection), lists its meanings and synonyms, and replaces it with one.</summary>
internal sealed class ThesaurusDialog : Form
{
    private static Thesaurus? shared;

    private readonly DocumentView view;
    private readonly Thesaurus thesaurus;
    private readonly TextBox word = new() { Left = 60, Top = 12, Width = 288 };
    private readonly ListBox meanings = new() { Left = 12, Top = 66, Width = 200, Height = 190 };
    private readonly ListBox synonyms = new() { Left = 220, Top = 66, Width = 220, Height = 190 };
    private readonly Label status = new() { Left = 12, Top = 264, Width = 428, Text = "" };
    private readonly Button replace = new() { Text = "Replace", Left = 270, Top = 292, Width = 80 };
    private WordSpan? target;
    private ThesaurusEntry? entry;
    private WordMeaning? meaning;

    public ThesaurusDialog(DocumentView view, Thesaurus thesaurus)
    {
        this.view = view;
        this.thesaurus = thesaurus;
        Text = "Thesaurus";
        Width = 466;
        Height = 364;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(new Label { Text = "Word:", Left = 12, Top = 15, Width = 46 });
        Controls.Add(word);
        var lookUp = new Button { Text = "Look Up", Left = 360, Top = 11, Width = 80 };
        lookUp.Click += (_, _) => LookUp();
        Controls.Add(lookUp);
        AcceptButton = lookUp;
        Controls.Add(new Label { Text = "Meanings:", Left = 12, Top = 44, Width = 200 });
        Controls.Add(new Label { Text = "Synonyms (double-click to look up):", Left = 220, Top = 44, Width = 228 });
        Controls.Add(meanings);
        Controls.Add(synonyms);
        Controls.Add(status);
        replace.Click += (_, _) => Replace();
        Controls.Add(replace);
        var close = new Button { Text = "Close", Left = 360, Top = 292, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(close);
        CancelButton = close;
        meanings.SelectedIndexChanged += (_, _) => ShowSynonyms();
        synonyms.SelectedIndexChanged += (_, _) => replace.Enabled = target is not null && synonyms.SelectedIndex >= 0;
        synonyms.DoubleClick += (_, _) =>
        {
            if (Chosen is not { } c) return;
            word.Text = c.Text;
            LookUp();
        };

        target = view.CurrentWord();
        if (target is { } t)
        {
            view.Select(t.Start, t.End);
            word.Text = t.Text;
        }

        LookUp();
    }

    /// <summary>Gets the thesaurus that comes with the program, read on first use.</summary>
    public static Thesaurus LoadData()
        => shared ??= Thesaurus.Load(Path.Combine(AppContext.BaseDirectory, "Thesaurus", "th_en_US_v2.dat.gz"));

    internal TextBox WordBox => word;

    internal ListBox MeaningList => meanings;

    internal ListBox SynonymList => synonyms;

    internal string Status => status.Text;

    private RelatedWord? Chosen => meaning is { } m && synonyms.SelectedIndex is var i && i >= 0 && i < m.Words.Count ? m.Words[i] : null;

    /// <summary>Looks up the word in the box.</summary>
    internal void LookUp()
    {
        var text = word.Text.Trim();
        entry = thesaurus.LookUp(text);
        meanings.Items.Clear();
        foreach (var m in entry?.Meanings ?? [])
            meanings.Items.Add((m.PartOfSpeech.Length > 0 ? "(" + m.PartOfSpeech + ") " : "") + m.Words[0].Text);
        if (meanings.Items.Count > 0) meanings.SelectedIndex = 0;
        ShowSynonyms();
        status.Text = text.Length == 0 ? "Type a word to look up."
            : entry is null ? "\"" + text + "\" is not in the thesaurus."
            : !string.Equals(entry.Word, text, StringComparison.OrdinalIgnoreCase) ? "Showing \"" + entry.Word + "\"; synonyms are in their base form."
            : "";
    }

    private void ShowSynonyms()
    {
        var i = meanings.SelectedIndex;
        meaning = entry is not null && i >= 0 && i < entry.Meanings.Count ? entry.Meanings[i] : null;
        synonyms.Items.Clear();
        foreach (var w in meaning?.Words ?? []) synonyms.Items.Add(w.Text + Note(w.Relation));
        if (synonyms.Items.Count > 0) synonyms.SelectedIndex = 0;
        replace.Enabled = target is not null && synonyms.Items.Count > 0;
    }

    private static string Note(WordRelation relation) => relation switch
    {
        WordRelation.Similar => " (similar)",
        WordRelation.Related => " (related)",
        WordRelation.Broader => " (broader)",
        WordRelation.Antonym => " (opposite)",
        _ => "",
    };

    /// <summary>Puts the chosen synonym in the document in place of the word, with that word's capitals and formatting.</summary>
    internal void Replace()
    {
        if (target is not { } t || Chosen is not { } c) return;
        var text = Thesaurus.MatchCase(t.Text, c.Text);
        target = view.ReplaceKeepingCodes(t, text, "Thesaurus");
        status.Text = "Replaced \"" + t.Text + "\" with \"" + text + "\".";
    }
}
