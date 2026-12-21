using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Chooses where the page number goes: in the header or the footer, and left, centred or right.</summary>
internal sealed class PageNumberDialog : Form
{
    private readonly ComboBox place = new() { Left = 90, Top = 12, Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox align = new() { Left = 90, Top = 44, Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };

    public PageNumberDialog()
    {
        Text = "Page Numbering";
        Width = 270;
        Height = 160;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        place.Items.AddRange(["Bottom of page", "Top of page", "None (remove)"]);
        place.SelectedIndex = 0;
        align.Items.AddRange(["Left", "Center", "Right"]);
        align.SelectedIndex = 1;
        Controls.Add(new Label { Text = "Position:", Left = 12, Top = 15, Width = 75 });
        Controls.Add(place);
        Controls.Add(new Label { Text = "Alignment:", Left = 12, Top = 47, Width = 75 });
        Controls.Add(align);
        var ok = new Button { Text = "OK", Left = 90, Top = 80, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 168, Top = 80, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    /// <summary>
    /// Puts the page number in the header or footer. Any text already there stays, with the number added on its own line;
    /// choosing "None" takes the number out again (and the header or footer with it if nothing else is left).
    /// </summary>
    public void Apply(PageSetup page)
    {
        var token = HeaderFooter.PageNumber.ToString();
        page.Header = Strip(page.Header, token);
        page.Footer = Strip(page.Footer, token);
        page.HeaderFooterEdited = true;
        if (place.SelectedIndex == 2) return;
        var alignment = align.SelectedIndex switch { 0 => Justification.Left, 2 => Justification.Right, _ => Justification.Center };
        var header = place.SelectedIndex == 1;
        var existing = header ? page.Header : page.Footer;
        var result = existing is null ? new HeaderFooter(token, alignment) : existing with { Text = existing.Text + "\n" + token };
        if (existing is not null && existing.Alignment != alignment) result = new HeaderFooter(result.Text, existing.Alignment);
        if (header) page.Header = result;
        else page.Footer = result;
    }

    private static HeaderFooter? Strip(HeaderFooter? hf, string token)
    {
        if (hf is null) return null;
        var lines = hf.Text.Split('\n').Where(l => l != token).Select(l => l.Replace(token, "", StringComparison.Ordinal)).ToArray();
        var text = string.Join("\n", lines).Trim('\n');
        return text.Length == 0 ? null : hf with { Text = text };
    }
}
