using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks how many pages the document should fit in.</summary>
internal sealed class MakeItFitDialog : Form
{
    private readonly NumericUpDown pages = new() { Left = 150, Top = 12, Width = 70, Minimum = 1, Maximum = 9999, Value = 1 };

    public MakeItFitDialog(int current)
    {
        Text = "Make It Fit";
        Width = 260;
        Height = 130;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        pages.Value = Math.Max(1, current - 1);
        Controls.Add(new Label { Text = "Number of pages:", Left = 12, Top = 15, Width = 130 });
        Controls.Add(pages);
        var ok = new Button { Text = "Make It Fit", Left = 60, Top = 50, Width = 90, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 158, Top = 50, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int Pages => (int)pages.Value;
}
