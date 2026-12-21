using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

/// <summary>Steps through the misspelled words from the caret: replace, skip, skip all or add to the dictionary.</summary>
internal sealed class SpellCheckDialog : Form
{
    private readonly DocumentView view;
    private readonly Label word = new() { Left = 12, Top = 12, Width = 300, Text = "" };
    private readonly ListBox suggestions = new() { Left = 12, Top = 40, Width = 220, Height = 120 };
    private readonly Label status = new() { Left = 12, Top = 170, Width = 300, Text = "" };
    private int searchFrom;
    private MisspelledWord? current;

    public SpellCheckDialog(DocumentView view)
    {
        this.view = view;
        searchFrom = view.CaretIndex;
        Text = "Spell Check";
        Width = 340;
        Height = 240;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(word);
        Controls.Add(suggestions);
        Controls.Add(status);
        AddButton("Replace", 240, 40, Replace);
        AddButton("Skip", 240, 72, () => Next());
        AddButton("Skip All", 240, 104, () => { if (current is { } c) view.IgnoreWord(c.Word); Next(); });
        AddButton("Add", 240, 136, () => { if (current is { } c) view.AddToDictionary(c.Word); Next(); });
        var close = new Button { Text = "Close", Left = 240, Top = 168, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(close);
        CancelButton = close;
        suggestions.DoubleClick += (_, _) => Replace();
        Shown += (_, _) => Next();
    }

    private void AddButton(string text, int x, int y, Action click)
    {
        var b = new Button { Text = text, Left = x, Top = y, Width = 80 };
        b.Click += (_, _) => click();
        Controls.Add(b);
    }

    private void Replace()
    {
        if (current is not { } c || suggestions.SelectedItem is not string s) return;
        view.ReplaceWord(c, s);
        searchFrom = view.CaretIndex;
        Next();
    }

    /// <summary>Moves to the next misspelled word at or after the position, wrapping once.</summary>
    public void Next()
    {
        var words = view.MisspelledWords;
        var next = words.Where(w => w.Start >= searchFrom).Cast<MisspelledWord?>().FirstOrDefault()
                   ?? words.Cast<MisspelledWord?>().FirstOrDefault();
        current = next;
        suggestions.Items.Clear();
        if (next is not { } n)
        {
            word.Text = "";
            status.Text = "Spell check complete: no misspelled words.";
            return;
        }

        word.Text = "Not found: " + n.Word;
        foreach (var s in view.Suggestions(n.Word)) suggestions.Items.Add(s);
        if (suggestions.Items.Count > 0) suggestions.SelectedIndex = 0;
        status.Text = suggestions.Items.Count == 0 ? "No suggestions." : "";
        view.Select(n.Start, n.End);
        searchFrom = n.End;
    }
}
