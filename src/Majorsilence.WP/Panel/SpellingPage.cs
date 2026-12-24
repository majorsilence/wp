using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Goes through the misspelled words from the caret round to where it began.</summary>
internal sealed class SpellingPage : PanelPage
{
    private readonly Label head;
    private readonly Label word;
    private readonly Label around;
    private readonly TextBox replacement;
    private readonly ListBox suggestions;
    private readonly Button replace;
    private readonly Button replaceAll;
    private readonly Button skip;
    private readonly Button skipAll;
    private readonly Button add;
    private readonly CheckBox mark;
    private readonly CheckBox quick;
    private MisspelledWord? current;
    private bool wrapped;
    private int from;
    private int began;

    public SpellingPage(DocumentView view, Action<string> run) : base(view)
    {
        head = Note("", 18, 0);
        word = Strong("", 17, 28, 0);
        around = Note("", 36, 6);
        replacement = Field("Replace with");
        suggestions = List("Suggestions", 134, false);
        (replace, replaceAll) = Pair(Buttons(true, ("Replace", Replace), ("Replace all", ReplaceAll)));
        (skip, skipAll) = Pair(Buttons(false, ("Skip", Skip), ("Skip all", SkipAll)));
        add = Buttons(false, ("Add to dictionary", AddWord))[0];
        Gap(10);
        Strong("While you type", 12, 20, 4);
        mark = Check("Mark spelling mistakes");
        quick = Check("QuickCorrect");
        suggestions.SelectedIndexChanged += (_, _) => { if (suggestions.SelectedItem is string s) replacement.Text = s; };
        suggestions.DoubleClick += (_, _) => Replace();
        mark.CheckedChanged += (_, _) => { if (mark.Checked != View.SpellCheckAsYouGo) run("Tools.SpellAsYouGo"); };
        quick.CheckedChanged += (_, _) => { if (quick.Checked != View.QuickCorrectEnabled) run("Tools.QuickCorrect"); };
    }

    private static (Button, Button) Pair(Button[] two) => (two[0], two[1]);

    public override Control First => current is null ? skip : replacement;

    internal string Word => word.Text;

    internal string Context => around.Text;

    internal string Head => head.Text;

    internal TextBox Replacement => replacement;

    internal ListBox SuggestionList => suggestions;

    internal CheckBox MarkBox => mark;

    public override void Opened(bool byCommand)
    {
        Sync();
        Start();
    }

    public override void DocumentShown() => Start();

    // A word the caret is in counts as after it.
    private void Start()
    {
        began = from = View.HasSelection ? View.Selection.Start : View.CurrentWord()?.Start ?? View.CaretIndex;
        wrapped = false;
        Next();
    }

    public override void DocumentEdited(DocumentChange change)
    {
        (began, from) = (Moved(began, change), Moved(from, change));
        if (current is not { } c) return;
        // Someone is correcting the word in the page itself.
        if (Touches(c.Start, c.End, change)) current = null;
        else current = c with { Start = Moved(c.Start, change), End = Moved(c.End, change) };
    }

    public override void Sync()
    {
        mark.Checked = View.SpellCheckAsYouGo;
        quick.Checked = View.QuickCorrectEnabled;
        if (current is null && word.Text.Length > 0) ShowNone("The text was changed.", "Go on");
    }

    private void Next()
    {
        var words = View.CheckSpelling();
        current = Find();
        if (current is null && !wrapped)
        {
            (wrapped, from) = (true, 0);
            current = Find();
        }

        if (current is not { } c)
        {
            ShowNone("No more misspelled words.", "Check again");
            return;
        }

        head.Text = "Not in the dictionary";
        word.Text = c.Word;
        around.Text = Around(c);
        suggestions.Items.Clear();
        foreach (var s in View.Suggestions(c.Word)) suggestions.Items.Add(s);
        replacement.Text = suggestions.Items.Count == 0 ? c.Word : "";
        if (suggestions.Items.Count > 0) suggestions.SelectedIndex = 0;
        skip.Text = "Skip";
        Enable(true);
        from = c.End;
        View.Select(c.Start, c.End);

        MisspelledWord? Find() => words.Where(w => w.Start >= from && (!wrapped || w.Start < began)).Cast<MisspelledWord?>().FirstOrDefault();
    }

    private void ShowNone(string text, string next)
    {
        head.Text = text;
        word.Text = around.Text = replacement.Text = "";
        suggestions.Items.Clear();
        skip.Text = next;
        Enable(false);
    }

    private void Enable(bool on) => replace.Enabled = replaceAll.Enabled = skipAll.Enabled = add.Enabled = replacement.Enabled = suggestions.Enabled = on;

    private string Around(MisspelledWord w)
    {
        const int Each = 26;
        var doc = View.Document;
        var start = Math.Max(0, w.Start - Each);
        var end = Math.Min(doc.Count, w.End + Each);
        // Whole words only.
        while (start > 0 && start < w.Start && doc[start - 1] is { IsChar: true } before && before.Value != ' ') start++;
        while (end < doc.Count && end > w.End && doc[end] is { IsChar: true } after && after.Value != ' ') end--;
        var text = doc.GetText(start, end - start);
        var clean = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return (start > 0 ? "\u2026" : "") + clean + (end < doc.Count ? "\u2026" : "");
    }

    public override bool PressEnter(Control field, bool shift)
    {
        Replace();
        return true;
    }

    internal void Replace()
    {
        if (current is not { } c || replacement.Text.Length == 0) return;
        from = View.ReplaceKeepingCodes(new WordSpan(c.Start, c.End, c.Word), replacement.Text, "Spelling").End;
        Next();
    }

    internal void ReplaceAll()
    {
        if (current is not { } c || replacement.Text.Length == 0) return;
        var (text, doc) = (replacement.Text, View.Document);
        doc.BeginGroup("Spelling");
        try
        {
            foreach (var w in View.CheckSpelling().Where(w => w.Word == c.Word).Reverse().ToList()) View.ReplaceKeepingCodes(new WordSpan(w.Start, w.End, w.Word), text, "Spelling");
        }
        finally { doc.EndGroup(); }

        Next();
    }

    internal void Skip()
    {
        if (current is null) Start();
        else Next();
    }

    internal void SkipAll()
    {
        if (current is not { } c) return;
        View.IgnoreWord(c.Word);
        Next();
    }

    internal void AddWord()
    {
        if (current is not { } c) return;
        View.AddToDictionary(c.Word);
        Next();
    }
}
