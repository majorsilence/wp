using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks for the size of a new table.</summary>
internal sealed class TableDialog : DialogForm
{
    private readonly NumericUpDown cols = new() { Minimum = 1, Maximum = 12, Value = 3 };
    private readonly NumericUpDown rows = new() { Minimum = 1, Maximum = 200, Value = 3 };

    public TableDialog()
        : base("Create Table", 240)
    {
        AddFields(("Columns", cols), ("Rows", rows));
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    public int Columns => (int)cols.Value;

    public int Rows => (int)rows.Value;
}
