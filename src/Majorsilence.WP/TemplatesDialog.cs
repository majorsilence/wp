using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Lists the templates to start a new document from.</summary>
internal sealed class TemplatesDialog : Form
{
    private readonly ListBox list = new() { Left = 12, Top = 12, Width = 240, Height = 150 };

    public TemplatesDialog()
    {
        Text = "New from Template";
        Width = 280;
        Height = 260;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        foreach (var n in Templates.List()) list.Items.Add(n);
        if (list.Items.Count > 0) list.SelectedIndex = 0;
        list.DoubleClick += (_, _) => DialogResult = DialogResult.OK;
        Controls.Add(list);
        var ok = new Button { Text = "Create", Left = 100, Top = 175, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 178, Top = 175, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public string? Selected => list.SelectedItem as string;
}
