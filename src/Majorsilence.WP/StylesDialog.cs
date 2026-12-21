using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

/// <summary>Lists the document's named styles: apply one, save the selection's formatting as a style, or delete one.</summary>
internal sealed class StylesDialog : Form
{
    private readonly DocumentView view;
    private readonly ListBox list = new() { Left = 12, Top = 12, Width = 180, Height = 160 };
    private readonly TextBox name = new() { Left = 12, Top = 182, Width = 180 };

    public StylesDialog(DocumentView view)
    {
        this.view = view;
        Text = "Styles";
        Width = 320;
        Height = 270;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(list);
        Controls.Add(name);
        AddButton("Apply", 205, 12, () => { if (list.SelectedItem is string s) { view.ApplyStyle(s); DialogResult = DialogResult.OK; } });
        AddButton("Save As", 205, 44, SaveAs);
        AddButton("Delete", 205, 76, () => { if (list.SelectedItem is string s) { view.Document.Styles.Remove(s); Fill(); } });
        var close = new Button { Text = "Close", Left = 205, Top = 182, Width = 90, DialogResult = DialogResult.Cancel };
        Controls.Add(close);
        CancelButton = close;
        list.SelectedIndexChanged += (_, _) => { if (list.SelectedItem is string s) name.Text = s; };
        list.DoubleClick += (_, _) => { if (list.SelectedItem is string s) { view.ApplyStyle(s); DialogResult = DialogResult.OK; } };
        Fill();
    }

    private void AddButton(string text, int x, int y, Action click)
    {
        var b = new Button { Text = text, Left = x, Top = y, Width = 90 };
        b.Click += (_, _) => click();
        Controls.Add(b);
    }

    private void SaveAs()
    {
        view.SaveStyle(name.Text);
        Fill();
    }

    private void Fill()
    {
        list.Items.Clear();
        foreach (var n in view.Document.Styles.Keys) list.Items.Add(n);
        if (list.Items.Count > 0) list.SelectedIndex = 0;
    }
}
