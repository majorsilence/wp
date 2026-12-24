using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Asks for the text, width and place of a text box.</summary>
internal sealed class TextBoxDialog : Form
{
    private readonly TextBox text = new() { Left = 12, Top = 32, Width = 300, Height = 90, Multiline = true };
    private readonly NumericUpDown width = new() { Left = 150, Top = 132, Width = 70, DecimalPlaces = 1, Increment = 0.5m, Minimum = 0.5m, Maximum = 12m, Value = 3m };
    private readonly ComboBox align = new() { Left = 150, Top = 164, Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };

    private readonly CheckBox beside = new() { Left = 12, Top = 196, Width = 300, Text = "&Text runs beside the box" };

    public TextBoxDialog(string initialText = "", double initialWidth = 3, Justification initialAlignment = Justification.Left, bool initialFloating = false)
    {
        Text = "Text Box";
        Width = 340;
        Height = 300;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        text.Text = initialText;
        width.Value = (decimal)Math.Clamp(initialWidth, 0.5, 12);
        align.Items.AddRange(["Left", "Center", "Right"]);
        align.SelectedIndex = initialAlignment == Justification.Center ? 1 : initialAlignment == Justification.Right ? 2 : 0;
        Controls.Add(new Label { Text = "Text in the box:", Left = 12, Top = 12, Width = 200 });
        Controls.Add(text);
        Controls.Add(new Label { Text = "Width (inches):", Left = 12, Top = 135, Width = 130 });
        Controls.Add(width);
        Controls.Add(new Label { Text = "Position:", Left = 12, Top = 167, Width = 130 });
        Controls.Add(align);
        beside.Checked = initialFloating;
        Controls.Add(beside);
        var ok = new Button { Text = "OK", Left = 156, Top = 230, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 234, Top = 230, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public string BoxText => text.Text.Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>Gets whether the box floats with the paragraph's text beside it, rather than having a line of its own.</summary>
    public bool Floating => beside.Checked;

    public double BoxWidth => (double)width.Value;

    public Justification Alignment => align.SelectedIndex switch { 1 => Justification.Center, 2 => Justification.Right, _ => Justification.Left };
}
