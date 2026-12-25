using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks how to sort the paragraphs of the selection.</summary>
internal sealed class SortDialog : DialogForm
{
    private readonly ComboBox order = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox kind = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    public SortDialog()
        : base("Sort", 260)
    {
        order.Items.AddRange(["Ascending", "Descending"]);
        order.SelectedIndex = 0;
        kind.Items.AddRange(["By text", "By number at the start"]);
        kind.SelectedIndex = 0;
        AddField("Order", order);
        AddField("Sort", kind);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    public bool Descending => order.SelectedIndex == 1;

    public bool Numeric => kind.SelectedIndex == 1;
}
