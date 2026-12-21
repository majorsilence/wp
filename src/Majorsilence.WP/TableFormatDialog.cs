using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Asks for the column widths and borders of the table at the caret.</summary>
internal sealed class TableFormatDialog : Form
{
    private readonly TextBox widths = new() { Left = 12, Top = 32, Width = 300 };
    private readonly ComboBox borders = new() { Left = 100, Top = 70, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly int columns;

    public TableFormatDialog(double[] currentWidths, TableBorders currentBorders)
    {
        columns = currentWidths.Length;
        Text = "Table Format";
        Width = 340;
        Height = 190;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        widths.Text = string.Join(", ", currentWidths.Select(w => w.ToString("0.##", CultureInfo.InvariantCulture)));
        borders.Items.AddRange(["Every cell", "Outside only", "None"]);
        borders.SelectedIndex = (int)currentBorders;
        Controls.Add(new Label { Text = $"Column widths in inches ({columns}, separated by commas):", Left = 12, Top = 10, Width = 310 });
        Controls.Add(widths);
        Controls.Add(new Label { Text = "Borders:", Left = 12, Top = 73, Width = 80 });
        Controls.Add(borders);
        var ok = new Button { Text = "OK", Left = 156, Top = 108, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 234, Top = 108, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public TableBorders Borders => (TableBorders)Math.Max(0, borders.SelectedIndex);

    /// <summary>Gets the widths typed, or null when the text is not one width for each column.</summary>
    public double[]? Widths => Parse(widths.Text, columns);

    /// <summary>Reads comma-separated widths in inches; null unless there are exactly <paramref name="count"/> positive numbers.</summary>
    internal static double[]? Parse(string text, int count)
    {
        var parts = text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != count) return null;
        var result = new double[count];
        for (var i = 0; i < count; i++)
            if (!double.TryParse(parts[i].TrimEnd('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out result[i]) || result[i] < 0.2 || result[i] > 20) return null;
        return result;
    }
}
