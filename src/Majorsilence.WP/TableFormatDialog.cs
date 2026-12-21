using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Asks for the column widths and borders of the table at the caret.</summary>
internal sealed class TableFormatDialog : Form
{
    private readonly TextBox widths = new() { Left = 12, Top = 32, Width = 300 };
    private readonly ComboBox borders = new() { Left = 100, Top = 70, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown headerRows = new() { Left = 150, Top = 102, Width = 60, Minimum = 0, Maximum = 50 };
    private readonly ComboBox fillScope = new() { Left = 100, Top = 134, Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox fillColor = new() { Left = 210, Top = 134, Width = 100 };
    private readonly int columns;

    public TableFormatDialog(double[] currentWidths, TableBorders currentBorders, int currentHeaderRows)
    {
        columns = currentWidths.Length;
        Text = "Table Format";
        Width = 340;
        Height = 255;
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
        var ok = new Button { Text = "OK", Left = 156, Top = 195, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 234, Top = 195, Width = 70, DialogResult = DialogResult.Cancel };
        headerRows.Value = Math.Clamp(currentHeaderRows, 0, 50);
        fillScope.Items.AddRange(["Cell", "Row", "Column", "Table"]);
        fillScope.SelectedIndex = 0;
        Controls.Add(new Label { Text = "Header rows (repeat on each page):", Left = 12, Top = 105, Width = 135 });
        Controls.Add(headerRows);
        Controls.Add(new Label { Text = "Fill:", Left = 12, Top = 137, Width = 80 });
        Controls.Add(fillScope);
        Controls.Add(fillColor);
        Controls.Add(new Label { Text = "Fill colour as RRGGBB, e.g. FFEE99; 'none' clears it; leave empty to keep the fill as it is.", Left = 12, Top = 160, Width = 310, Height = 30 });
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int HeaderRows => (int)headerRows.Value;

    public TableScope FillScope => (TableScope)Math.Max(0, fillScope.SelectedIndex);

    /// <summary>Gets what the fill box asks for: null to leave fills alone, -1 to clear, or a colour.</summary>
    public int? Fill => ParseFill(fillColor.Text);

    /// <summary>Whether the fill box holds something that is neither empty, 'none' nor a six-digit hex colour.</summary>
    public bool FillInvalid => fillColor.Text.Trim().Length > 0 && Fill is null;

    internal static int? ParseFill(string text)
    {
        var t = text.Trim().TrimStart('#');
        if (t.Length == 0) return null;
        if (t.Equals("none", StringComparison.OrdinalIgnoreCase)) return -1;
        return t.Length == 6 && int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb) ? rgb : null;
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
