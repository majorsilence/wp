using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks for a table formula for the cell at the caret.</summary>
internal sealed class FormulaDialog : Form
{
    private readonly TextBox formula = new() { Left = 12, Top = 54, Width = 280, Text = "SUM(ABOVE)" };

    public FormulaDialog()
    {
        Text = "Formula";
        Width = 320;
        Height = 190;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(new Label { Text = "SUM, AVG, MIN, MAX or COUNT of ABOVE, LEFT or a range like A1:B3. The result is typed into the cell; it is not updated later.", Left = 12, Top = 8, Width = 285, Height = 44 });
        Controls.Add(formula);
        var ok = new Button { Text = "OK", Left = 136, Top = 92, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 214, Top = 92, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public string Formula => formula.Text;
}
