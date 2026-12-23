using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Lists the text marked for redaction, takes words to remove everywhere, and asks for a redacted copy to be saved.</summary>
internal sealed class RedactionDialog : Form
{
    private readonly DocumentView view;
    private readonly ListBox marks = new() { Left = 12, Top = 32, Width = 340, Height = 120 };
    private readonly TextBox words = new() { Left = 12, Top = 182, Width = 446, Height = 70, Multiline = true };
    private readonly CheckBox everywhere = new() { Text = "Also remove marked text everywhere else it appears", Left = 12, Top = 260, Width = 446, Checked = true };
    private readonly CheckBox wholeWords = new() { Text = "Whole words only", Left = 12, Top = 284, Width = 200 };
    private readonly CheckBox noPictures = new() { Text = "Leave all pictures out", Left = 220, Top = 284, Width = 238 };
    private IReadOnlyList<RedactionMark> found = [];

    public RedactionDialog(DocumentView view)
    {
        this.view = view;
        Text = "Redaction";
        Width = 486;
        Height = 452;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(new Label { Text = "Marked text:", Left = 12, Top = 8, Width = 340 });
        Controls.Add(marks);
        AddButton("Go To", 368, 32, 90, GoTo);
        AddButton("Unmark", 368, 64, 90, Unmark);
        Controls.Add(new Label { Text = "Remove these words everywhere, notes and headers included (one per line):", Left = 12, Top = 157, Width = 446 });
        Controls.Add(words);
        Controls.Add(everywhere);
        Controls.Add(wholeWords);
        Controls.Add(noPictures);
        Controls.Add(new Label { Text = "Words shown inside pictures are not found: check pictures yourself,", Left = 12, Top = 310, Width = 446 });
        Controls.Add(new Label { Text = "or leave them out. The copy is a new file; this document is not changed.", Left = 12, Top = 334, Width = 446 });
        var save = new Button { Text = "Save Redacted Copy...", Left = 200, Top = 374, Width = 160, DialogResult = DialogResult.OK };
        var close = new Button { Text = "Close", Left = 368, Top = 374, Width = 90, DialogResult = DialogResult.Cancel };
        Controls.Add(save);
        Controls.Add(close);
        CancelButton = close;
        marks.DoubleClick += (_, _) => GoTo();
        Fill();
    }

    /// <summary>Gets what the user asked to have removed.</summary>
    public RedactionOptions Options => new()
    {
        Words = words.Text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        EverywhereMarked = everywhere.Checked,
        WholeWords = wholeWords.Checked,
        RemovePictures = noPictures.Checked,
    };

    internal ListBox MarkList => marks;

    internal TextBox WordBox => words;

    private void AddButton(string text, int x, int y, int width, Action click)
    {
        var b = new Button { Text = text, Left = x, Top = y, Width = width };
        b.Click += (_, _) => click();
        Controls.Add(b);
    }

    private void Fill()
    {
        found = Redaction.Marks(view.Document);
        marks.Items.Clear();
        foreach (var m in found)
        {
            var text = string.Join(' ', m.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            marks.Items.Add(text.Length == 0 ? "(picture, note or text box)" : text.Length > 50 ? text[..50] + "..." : text);
        }

        if (marks.Items.Count > 0) marks.SelectedIndex = 0;
    }

    private void GoTo()
    {
        if (marks.SelectedIndex is var i && i >= 0 && i < found.Count) view.Select(found[i].Start, found[i].End);
    }

    internal void Unmark()
    {
        if (marks.SelectedIndex is not (>= 0 and var i) || i >= found.Count) return;
        Redaction.Unmark(view.Document, found[i]);
        Fill();
    }
}
