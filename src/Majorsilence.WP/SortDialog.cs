using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks how to sort the paragraphs of the selection.</summary>
internal sealed class SortDialog : Form
{
    private readonly ComboBox order = new() { Left = 100, Top = 14, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox kind = new() { Left = 100, Top = 46, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };

    public SortDialog()
    {
        Text = "Sort";
        Width = 280;
        Height = 160;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        order.Items.AddRange(["Ascending", "Descending"]);
        order.SelectedIndex = 0;
        kind.Items.AddRange(["By text", "By number at the start"]);
        kind.SelectedIndex = 0;
        Controls.Add(new Label { Text = "Order:", Left = 12, Top = 17, Width = 80 });
        Controls.Add(order);
        Controls.Add(new Label { Text = "Sort:", Left = 12, Top = 49, Width = 80 });
        Controls.Add(kind);
        var ok = new Button { Text = "OK", Left = 96, Top = 84, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 174, Top = 84, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public bool Descending => order.SelectedIndex == 1;

    public bool Numeric => kind.SelectedIndex == 1;
}
