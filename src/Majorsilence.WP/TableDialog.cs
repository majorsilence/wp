using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks for the size of a new table.</summary>
internal sealed class TableDialog : Form
{
    private readonly NumericUpDown cols = new() { Left = 130, Top = 12, Width = 70, Minimum = 1, Maximum = 12, Value = 3 };
    private readonly NumericUpDown rows = new() { Left = 130, Top = 44, Width = 70, Minimum = 1, Maximum = 200, Value = 3 };

    public TableDialog()
    {
        Text = "Create Table";
        Width = 250;
        Height = 160;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(new Label { Text = "Columns:", Left = 12, Top = 15, Width = 110 });
        Controls.Add(cols);
        Controls.Add(new Label { Text = "Rows:", Left = 12, Top = 47, Width = 110 });
        Controls.Add(rows);
        var ok = new Button { Text = "OK", Left = 70, Top = 85, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 148, Top = 85, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int Columns => (int)cols.Value;

    public int Rows => (int)rows.Value;
}
