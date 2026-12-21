using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

/// <summary>Find and Replace: a small window that stays open while the document is edited.</summary>
internal sealed class FindReplaceDialog : Form
{
    private readonly DocumentView view;
    private readonly TextBox find = new() { Left = 90, Top = 12, Width = 240 };
    private readonly TextBox replace = new() { Left = 90, Top = 42, Width = 240 };
    private readonly CheckBox matchCase = new() { Text = "Match case", Left = 90, Top = 72, Width = 120 };
    private readonly Label status = new() { Left = 12, Top = 140, Width = 330 };

    public FindReplaceDialog(DocumentView documentView)
    {
        view = documentView;
        Text = "Find and Replace";
        Width = 370;
        Height = 215;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(new Label { Text = "Find:", Left = 12, Top = 15, Width = 70 });
        Controls.Add(new Label { Text = "Replace with:", Left = 12, Top = 45, Width = 78 });
        Controls.Add(find);
        Controls.Add(replace);
        Controls.Add(matchCase);
        Controls.Add(status);
        var next = new Button { Text = "Find Next", Left = 12, Top = 100, Width = 80 };
        var prev = new Button { Text = "Find Previous", Left = 98, Top = 100, Width = 95 };
        var one = new Button { Text = "Replace", Left = 199, Top = 100, Width = 70 };
        var all = new Button { Text = "Replace All", Left = 275, Top = 100, Width = 75 };
        next.Click += (_, _) => Search(false);
        prev.Click += (_, _) => Search(true);
        one.Click += (_, _) => ReplaceCurrent();
        all.Click += (_, _) =>
        {
            var n = view.ReplaceAll(find.Text, replace.Text, matchCase.Checked);
            status.Text = n == 1 ? "Replaced 1 match." : $"Replaced {n} matches.";
        };
        foreach (var b in new[] { next, prev, one, all }) Controls.Add(b);
    }

    public void Prepare()
    {
        if (view.HasSelection && !view.SelectedText.Contains('\n', StringComparison.Ordinal)) find.Text = view.SelectedText;
        find.Focus();
    }

    private void Search(bool backwards)
    {
        status.Text = view.Find(find.Text, backwards, matchCase.Checked) ? "" : "Not found.";
    }

    private void ReplaceCurrent()
    {
        var cmp = matchCase.Checked ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        if (view.HasSelection && string.Equals(view.SelectedText, find.Text, cmp)) view.TypeText(replace.Text);
        Search(false);
    }
}
