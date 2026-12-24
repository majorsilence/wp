using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Looks up the word at the caret (or the selection), lists its meanings and synonyms, and replaces it with one.</summary>
internal sealed class ThesaurusPage : PanelPage
{
    private static Thesaurus? shared;

    private readonly TextBox word;
    private readonly ListBox meanings;
    private readonly ListBox synonyms;
    private readonly Label status;
    private readonly Button replace;
    private WordSpan? target;
    private ThesaurusEntry? entry;
    private WordMeaning? meaning;

    public ThesaurusPage(DocumentView view) : base(view)
    {
        word = Field("Word");
        meanings = List("Meanings", 108);
        synonyms = List("Synonyms (double-click to look up)", 186);
        replace = Buttons(true, ("Replace", Replace), ("Look up", LookUp))[0];
        status = Note("", 54);
        meanings.SelectedIndexChanged += (_, _) => ShowSynonyms();
        synonyms.SelectedIndexChanged += (_, _) => replace.Enabled = target is not null && synonyms.SelectedIndex >= 0;
        synonyms.DoubleClick += (_, _) =>
        {
            if (Chosen is not { } c) return;
            word.Text = c.Text;
            LookUp();
        };
    }

    /// <summary>Gets or sets where the words come from: the thesaurus of the program, read on first use.</summary>
    internal Func<Thesaurus> Source { get; set; } = LoadData;

    /// <summary>Gets the thesaurus that comes with the program, read on first use.</summary>
    public static Thesaurus LoadData()
        => shared ??= Thesaurus.Load(Path.Combine(AppContext.BaseDirectory, "Thesaurus", "th_en_US_v2.dat.gz"));

    public override Control First => synonyms.Items.Count > 0 ? synonyms : word;

    internal TextBox WordBox => word;

    internal ListBox MeaningList => meanings;

    internal ListBox SynonymList => synonyms;

    internal string Status => status.Text;

    private RelatedWord? Chosen => meaning is { } m && synonyms.SelectedIndex is var i && i >= 0 && i < m.Words.Count ? m.Words[i] : null;

    public override void Opened(bool byCommand)
    {
        TakeWord();
        if (target is { } t) View.Select(t.Start, t.End);
    }

    public override void DocumentShown() => TakeWord();

    private void TakeWord()
    {
        target = View.CurrentWord();
        word.Text = target?.Text ?? "";
        LookUp();
    }

    public override void DocumentEdited(DocumentChange change)
    {
        if (target is not { } t) return;
        target = Touches(t.Start, t.End, change) ? null : t with { Start = Moved(t.Start, change), End = Moved(t.End, change) };
    }

    // The page follows the caret while the text has the focus.
    public override void Sync()
    {
        if (View.Focused && View.CurrentWord() is { } now && now != target) TakeWord();
        else if (target is null) replace.Enabled = false;
    }

    public override bool PressEnter(Control field, bool shift)
    {
        if (field == synonyms) Replace();
        else LookUp();
        return true;
    }

    /// <summary>Looks up the word in the box.</summary>
    internal void LookUp()
    {
        var text = word.Text.Trim();
        var problem = "";
        entry = null;
        try { entry = text.Length == 0 ? null : Source().LookUp(text); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { problem = "The thesaurus could not be read: " + e.Message; }

        meanings.Items.Clear();
        foreach (var m in entry?.Meanings ?? [])
            meanings.Items.Add((m.PartOfSpeech.Length > 0 ? "(" + m.PartOfSpeech + ") " : "") + m.Words[0].Text);
        if (meanings.Items.Count > 0) meanings.SelectedIndex = 0;
        ShowSynonyms();
        status.Text = problem.Length > 0 ? problem
            : text.Length == 0 ? "Click a word in the text, or type one to look up."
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
        target = View.ReplaceKeepingCodes(t, text, "Thesaurus");
        replace.Enabled = true;
        status.Text = "Replaced \"" + t.Text + "\" with \"" + text + "\".";
    }
}
