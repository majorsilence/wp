using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

/// <summary>Finds a code in the document, and removes or replaces all codes of a kind.</summary>
internal sealed class FindCodeDialog : Form
{
    private readonly DocumentView view;
    private readonly ComboBox find = new() { Left = 100, Top = 12, Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox with = new() { Left = 100, Top = 44, Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label status = new() { Left = 12, Top = 110, Width = 270, Text = "" };

    public FindCodeDialog(DocumentView view)
    {
        this.view = view;
        Text = "Find Code";
        Width = 310;
        Height = 190;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        foreach (var c in CodeSearch.Codes) find.Items.Add(c.Label);
        find.SelectedIndex = 0;
        find.SelectedIndexChanged += (_, _) => FillReplacements();
        Controls.Add(new Label { Text = "Find code:", Left = 12, Top = 15, Width = 85 });
        Controls.Add(find);
        Controls.Add(new Label { Text = "Replace with:", Left = 12, Top = 47, Width = 85 });
        Controls.Add(with);
        Controls.Add(status);
        AddButton("Find Next", 12, 76, () => Find(false));
        AddButton("Find Prev", 100, 76, () => Find(true));
        AddButton("Replace All", 188, 76, ReplaceAll);
        var close = new Button { Text = "Close", Left = 188, Top = 128, Width = 90, DialogResult = DialogResult.Cancel };
        Controls.Add(close);
        CancelButton = close;
        FillReplacements();
    }

    private CodeSpec Selected => CodeSearch.Codes[Math.Max(0, find.SelectedIndex)];

    private void AddButton(string text, int x, int y, Action click)
    {
        var b = new Button { Text = text, Left = x, Top = y, Width = 88 };
        b.Click += (_, _) => click();
        Controls.Add(b);
    }

    private void FillReplacements()
    {
        with.Items.Clear();
        with.Items.Add("(delete the code)");
        foreach (var c in CodeSearch.Codes.Where(c => Selected.CanReplaceWith(c))) with.Items.Add(c.Label);
        with.SelectedIndex = 0;
    }

    private void Find(bool backwards)
    {
        var spec = Selected;
        var from = backwards ? view.Selection.Start : view.Selection.End;
        var at = CodeSearch.Find(view.Document, spec, from, backwards);
        if (at < 0) { status.Text = "No " + spec.Label + " codes in the document."; return; }
        view.Select(at, at + 1);
        status.Text = "";
    }

    private void ReplaceAll()
    {
        var spec = Selected;
        var target = with.SelectedIndex <= 0 ? null : CodeSearch.Codes.Where(c => spec.CanReplaceWith(c)).ElementAtOrDefault(with.SelectedIndex - 1);
        var n = CodeSearch.ReplaceAll(view.Document, spec, target);
        status.Text = n == 0 ? "No " + spec.Label + " codes found." : n + " code(s) " + (target is null ? "deleted." : "replaced.");
    }
}
