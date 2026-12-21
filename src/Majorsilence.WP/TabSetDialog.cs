using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Sets the distance between tab stops.</summary>
internal sealed class TabSetDialog : Form
{
    private readonly NumericUpDown interval = new() { Left = 170, Top = 12, Width = 70, DecimalPlaces = 2, Increment = 0.1m, Minimum = 0.1m, Maximum = 4m };

    public TabSetDialog(double current)
    {
        Text = "Tab Set";
        Width = 270;
        Height = 130;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        interval.Value = (decimal)Math.Clamp(current, 0.1, 4);
        Controls.Add(new Label { Text = "Tab stop every (inches):", Left = 12, Top = 15, Width = 155 });
        Controls.Add(interval);
        var ok = new Button { Text = "OK", Left = 90, Top = 50, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 168, Top = 50, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public double Interval => (double)interval.Value;
}
