using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks for a table formula for the cell at the caret.</summary>
internal sealed class FormulaDialog : DialogForm
{
    private readonly TextBox formula = new() { Text = "SUM(ABOVE)" };

    public FormulaDialog()
        : base("Formula", 380)
    {
        AddNote("SUM, AVG, MIN, MAX or COUNT of ABOVE, LEFT or a range like A1:B3. The result is typed into the cell; it is not updated later.", 52);
        AddField("Formula", formula);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    public string Formula => formula.Text;
}
