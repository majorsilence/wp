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
    private readonly CheckBox pleading = new() { Left = 12, Top = 116, Width = 210, Text = "Pleading paper, lines:" };
    private readonly NumericUpDown lines = new() { Left = 230, Top = 114, Width = 60, Minimum = 10, Maximum = 60, Value = 28 };
    private readonly CheckBox match = new() { Left = 30, Top = 144, Width = 270, Text = "Space the text to match the numbers", Checked = true, Enabled = false };
    private readonly PageSetup page;

    private static NumericUpDown Box(int x, int y) => new() { Left = x, Top = y, Width = 60, DecimalPlaces = 2, Increment = 0.125m, Minimum = 0, Maximum = 10 };

    public PageSetupDialog(PageSetup setup)
    {
        page = setup;
        Text = "Page Setup";
        Width = 330;
        Height = 252;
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
        pleading.Checked = match.Enabled = page.PleadingLines > 0;
        match.Checked = page.PleadingLines == 0;   // on for new pleading paper; not again over later changes
        if (page.PleadingLines > 0) lines.Value = Math.Clamp(page.PleadingLines, 10, 60);
        pleading.CheckedChanged += (_, _) => match.Enabled = pleading.Checked;
        Controls.Add(pleading);
        Controls.Add(lines);
        Controls.Add(match);
        var ok = new Button { Text = "OK", Left = 150, Top = 180, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 228, Top = 180, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    internal CheckBox PleadingBox => pleading;

    /// <summary>Gets whether the document's lines should be spaced to stand beside the numbers.</summary>
    public bool MatchLines => pleading.Checked && match.Checked;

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
        page.PleadingLines = pleading.Checked ? (int)lines.Value : 0;
        return true;
    }
}
