using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Lists the templates to start a new document from.</summary>
internal sealed class TemplatesDialog : DialogForm
{
    private readonly ListBox list = new() { };

    public TemplatesDialog()
        : base("New from Template", 260)
    {
        foreach (var n in Templates.List()) list.Items.Add(n);
        if (list.Items.Count > 0) list.SelectedIndex = 0;
        list.DoubleClick += (_, _) => DialogResult = DialogResult.OK;
        AddField("Template", list, 150);
        var ok = new Button { Text = "Create", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    public string? Selected => list.SelectedItem as string;
}
