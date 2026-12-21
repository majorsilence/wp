using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Paper size and margins.</summary>
internal sealed class PageSetupDialog : Form
{
    private static readonly (string Name, double W, double H)[] Papers =
    [
        ("Letter (8.5 x 11 in)", 8.5, 11), ("Legal (8.5 x 14 in)", 8.5, 14), ("A4 (8.27 x 11.69 in)", 8.27, 11.69), ("A5 (5.83 x 8.27 in)", 5.83, 8.27),
    ];

    private readonly ComboBox paper = new() { Left = 90, Top = 12, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown left = Box(90, 52);
    private readonly NumericUpDown right = Box(230, 52);
    private readonly NumericUpDown top = Box(90, 82);
    private readonly NumericUpDown bottom = Box(230, 82);
    private readonly PageSetup page;

    private static NumericUpDown Box(int x, int y) => new() { Left = x, Top = y, Width = 60, DecimalPlaces = 2, Increment = 0.125m, Minimum = 0, Maximum = 10 };

    public PageSetupDialog(PageSetup setup)
    {
        page = setup;
        Text = "Page Setup";
        Width = 330;
        Height = 190;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        foreach (var p in Papers) paper.Items.Add(p.Name);
        var current = Array.FindIndex(Papers, p => Math.Abs(p.W - page.Width) < 0.02 && Math.Abs(p.H - page.Height) < 0.02);
        paper.SelectedIndex = Math.Max(0, current);
        left.Value = (decimal)page.Left;
        right.Value = (decimal)page.Right;
        top.Value = (decimal)page.Top;
        bottom.Value = (decimal)page.Bottom;
        Controls.Add(new Label { Text = "Paper:", Left = 12, Top = 15, Width = 70 });
        Controls.Add(paper);
        Controls.Add(new Label { Text = "Left (in):", Left = 12, Top = 55, Width = 75 });
        Controls.Add(left);
        Controls.Add(new Label { Text = "Right:", Left = 175, Top = 55, Width = 50 });
        Controls.Add(right);
        Controls.Add(new Label { Text = "Top (in):", Left = 12, Top = 85, Width = 75 });
        Controls.Add(top);
        Controls.Add(new Label { Text = "Bottom:", Left = 175, Top = 85, Width = 55 });
        Controls.Add(bottom);
        var ok = new Button { Text = "OK", Left = 150, Top = 118, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 228, Top = 118, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    /// <summary>Copies the values into the page setup. Returns false (changing nothing) when the margins leave no room for text.</summary>
    public bool Apply()
    {
        var p = Papers[Math.Max(0, paper.SelectedIndex)];
        if ((double)(left.Value + right.Value) > p.W - 1 || (double)(top.Value + bottom.Value) > p.H - 1) return false;
        page.Width = p.W;
        page.Height = p.H;
        page.Left = (double)left.Value;
        page.Right = (double)right.Value;
        page.Top = (double)top.Value;
        page.Bottom = (double)bottom.Value;
        return true;
    }
}
