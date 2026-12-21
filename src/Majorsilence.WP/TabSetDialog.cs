using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Sets the distance between tab stops.</summary>
internal sealed class TabSetDialog : Form
{
    private readonly NumericUpDown interval = new() { Left = 170, Top = 12, Width = 70, DecimalPlaces = 2, Increment = 0.1m, Minimum = 0.1m, Maximum = 4m };

    private readonly TextBox stops = new() { Left = 12, Top = 70, Width = 228 };

    public TabSetDialog(double current, IEnumerable<double>? currentStops = null)
    {
        Text = "Tab Set";
        Width = 270;
        Height = 190;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        interval.Value = (decimal)Math.Clamp(current, 0.1, 4);
        Controls.Add(new Label { Text = "Tab stop every (inches):", Left = 12, Top = 15, Width = 155 });
        Controls.Add(interval);
        stops.Text = string.Join(", ", (currentStops ?? []).Select(v => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));
        Controls.Add(new Label { Text = "Extra stops (inches, e.g. 1, 2.5, 4):", Left = 12, Top = 48, Width = 228 });
        Controls.Add(stops);
        var ok = new Button { Text = "OK", Left = 90, Top = 110, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 168, Top = 110, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public double Interval => (double)interval.Value;

    /// <summary>Gets the stops typed in: positive numbers of inches, sorted, without repeats. Anything that is not a number is ignored.</summary>
    public List<double> Stops => ParseStops(stops.Text);

    internal static List<double> ParseStops(string text)
        => [.. text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : -1)
            .Where(v => v is > 0 and <= 30).Distinct().Order()];
}
