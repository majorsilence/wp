using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Sets the number of newspaper columns and the space between them.</summary>
internal sealed class ColumnsDialog : Form
{
    private readonly NumericUpDown count = new() { Left = 170, Top = 12, Width = 70, Minimum = 1, Maximum = 6 };
    private readonly NumericUpDown gap = new() { Left = 170, Top = 44, Width = 70, DecimalPlaces = 2, Increment = 0.1m, Minimum = 0, Maximum = 2 };

    public ColumnsDialog(int columns, double gapInches)
    {
        Text = "Columns";
        Width = 270;
        Height = 160;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        count.Value = Math.Clamp(columns, 1, 6);
        gap.Value = (decimal)Math.Clamp(gapInches, 0, 2);
        Controls.Add(new Label { Text = "Number of columns:", Left = 12, Top = 15, Width = 150 });
        Controls.Add(count);
        Controls.Add(new Label { Text = "Space between (inches):", Left = 12, Top = 47, Width = 150 });
        Controls.Add(gap);
        var ok = new Button { Text = "OK", Left = 90, Top = 85, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 168, Top = 85, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int Columns => (int)count.Value;

    public double Gap => (double)gap.Value;
}
