using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Chooses where the page number goes: in the header or the footer, and left, centred or right.</summary>
internal sealed class PageNumberDialog : DialogForm
{
    private readonly ComboBox place = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox align = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    public PageNumberDialog()
        : base("Page Numbering", 260)
    {
        place.Items.AddRange(["Bottom of page", "Top of page", "None (remove)"]);
        place.SelectedIndex = 0;
        align.Items.AddRange(["Left", "Center", "Right"]);
        align.SelectedIndex = 1;
        AddField("Position", place);
        AddField("Alignment", align);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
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
        if (existing is not null && existing.Alignment != alignment) result = result with { Alignment = existing.Alignment };
        if (header) page.Header = result;
        else page.Footer = result;
    }

    private static HeaderFooter? Strip(HeaderFooter? hf, string token)
    {
        if (hf is null) return null;
        var lines = hf.Text.Split('\n').Where(l => l != token).Select(l => l.Replace(token, "", StringComparison.Ordinal)).ToArray();
        var text = string.Join("\n", lines).Trim('\n');
        return text.Length == 0 && hf.Picture is null ? null : hf with { Text = text };
    }
}
