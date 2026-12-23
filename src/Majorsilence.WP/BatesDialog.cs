using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Asks how to number the pages of a print or PDF.</summary>
internal sealed class BatesDialog : Form
{
    private static readonly Justification[] Positions = [Justification.Left, Justification.Center, Justification.Right];
    private readonly TextBox prefix = new() { Left = 110, Top = 12, Width = 200 };
    private readonly NumericUpDown start = new() { Left = 110, Top = 44, Width = 120, Minimum = 0, Maximum = 999_999_999_999 };
    private readonly NumericUpDown digits = new() { Left = 110, Top = 76, Width = 60, Minimum = 1, Maximum = 12 };
    private readonly ComboBox position = new() { Left = 110, Top = 108, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label sample = new() { Left = 12, Top = 142, Width = 330 };
    private readonly int pages;

    public BatesDialog(BatesStamp stamp, int pages)
    {
        this.pages = pages;
        Text = "Bates Numbering";
        Width = 368;
        Height = 252;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        foreach (var (text, y) in new[] { ("Prefix:", 15), ("First number:", 47), ("Digits:", 79), ("Position:", 111) }) Controls.Add(new Label { Text = text, Left = 12, Top = y, Width = 96 });
        prefix.Text = stamp.Prefix;
        start.Value = Math.Clamp(stamp.Start, 0, 999_999_999_999);
        digits.Value = Math.Clamp(stamp.Digits, 1, 12);
        position.Items.AddRange(["Bottom left", "Bottom centre", "Bottom right"]);
        position.SelectedIndex = Math.Max(0, Array.IndexOf(Positions, stamp.Position));
        Controls.Add(prefix);
        Controls.Add(start);
        Controls.Add(digits);
        Controls.Add(position);
        Controls.Add(sample);
        prefix.TextChanged += (_, _) => ShowSample();
        start.ValueChanged += (_, _) => ShowSample();
        digits.ValueChanged += (_, _) => ShowSample();
        // Yes saves a PDF, No prints.
        var pdf = new Button { Text = "Save as PDF...", Left = 66, Top = 174, Width = 110, DialogResult = DialogResult.Yes };
        var print = new Button { Text = "Print...", Left = 184, Top = 174, Width = 74, DialogResult = DialogResult.No };
        var cancel = new Button { Text = "Cancel", Left = 266, Top = 174, Width = 74, DialogResult = DialogResult.Cancel };
        Controls.Add(pdf);
        Controls.Add(print);
        Controls.Add(cancel);
        AcceptButton = pdf;
        CancelButton = cancel;
        ShowSample();
    }

    internal string Sample => sample.Text;

    /// <summary>Gets the stamp as asked for.</summary>
    public BatesStamp Stamp => new(prefix.Text.Trim(), (long)start.Value, (int)digits.Value, Positions[Math.Max(0, position.SelectedIndex)]);

    private void ShowSample() => sample.Text = pages == 1 ? "One page: " + Stamp.For(0) : Stamp.For(0) + " to " + Stamp.For(pages - 1) + " (" + pages + " pages)";
}
