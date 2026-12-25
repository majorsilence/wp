using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Asks how to number the pages of a print or PDF.</summary>
internal sealed class BatesDialog : DialogForm
{
    private static readonly Justification[] Positions = [Justification.Left, Justification.Center, Justification.Right];
    private readonly TextBox prefix = new() { };
    private readonly NumericUpDown start = new() { Minimum = 0, Maximum = 999_999_999_999 };
    private readonly NumericUpDown digits = new() { Minimum = 1, Maximum = 12 };
    private readonly ComboBox position = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label sample = new() { };
    private readonly int pages;

    public BatesDialog(BatesStamp stamp, int pages)
        : base("Bates Numbering", 340)
    {
        this.pages = pages;
        prefix.Text = stamp.Prefix;
        start.Value = Math.Clamp(stamp.Start, 0, 999_999_999_999);
        digits.Value = Math.Clamp(stamp.Digits, 1, 12);
        position.Items.AddRange(["Bottom left", "Bottom centre", "Bottom right"]);
        position.SelectedIndex = Math.Max(0, Array.IndexOf(Positions, stamp.Position));
        AddField("Prefix", prefix);
        AddFields(("First number", start), ("Digits", digits));
        AddField("Position", position);
        AddWide(sample, 20);
        prefix.TextChanged += (_, _) => ShowSample();
        start.ValueChanged += (_, _) => ShowSample();
        digits.ValueChanged += (_, _) => ShowSample();
        // Yes saves a PDF, No prints.
        var pdf = new Button { Text = "Save as PDF...", DialogResult = DialogResult.Yes };
        var print = new Button { Text = "Print...", DialogResult = DialogResult.No };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(pdf, cancel, [pdf, print, cancel]);
        ShowSample();
    }

    internal string Sample => sample.Text;

    /// <summary>Gets the stamp as asked for.</summary>
    public BatesStamp Stamp => new(prefix.Text.Trim(), (long)start.Value, (int)digits.Value, Positions[Math.Max(0, position.SelectedIndex)]);

    private void ShowSample() => sample.Text = pages == 1 ? "One page: " + Stamp.For(0) : Stamp.For(0) + " to " + Stamp.For(pages - 1) + " (" + pages + " pages)";
}
