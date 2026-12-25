using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks how many pages the document should fit in.</summary>
internal sealed class MakeItFitDialog : DialogForm
{
    private readonly NumericUpDown pages = new() { Minimum = 1, Maximum = 9999, Value = 1 };

    public MakeItFitDialog(int current)
        : base("Make It Fit", 240)
    {
        pages.Value = Math.Max(1, current - 1);
        AddField("Number of pages", pages, width: 100);
        var ok = new Button { Text = "Make It Fit", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    public int Pages => (int)pages.Value;
}
