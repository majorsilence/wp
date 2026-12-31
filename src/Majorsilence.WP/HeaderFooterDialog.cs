using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Edits a header or footer. The page number is typed as {page}.</summary>
internal sealed class HeaderFooterDialog : DialogForm
{
    public const string PageToken = "{page}";

    private readonly TextBox text = new() { Multiline = true, AcceptsReturn = true };
    private readonly ComboBox alignment = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    private readonly PictureData? picture;
    private bool removed;

    public HeaderFooterDialog(string what, HeaderFooter? existing)
        : base(what, 360)
    {
        picture = existing?.Picture;
        alignment.Items.AddRange(["Left", "Center", "Right"]);
        alignment.SelectedIndex = existing?.Alignment switch { Justification.Left => 0, Justification.Right => 2, _ => 1 };
        text.Text = existing is null ? "" : ToEditable(existing.Text);
        AddField("Text (" + PageToken + " is the page number)", text, 90);
        var number = new Button { Text = "Page number" };
        number.Click += (_, _) => { text.Text += PageToken; text.SelectionStart = text.Text.Length; };
        AddWithButton("Alignment", alignment, number, 120);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var remove = new Button { Text = "Remove" };
        remove.Click += (_, _) => { removed = true; text.Text = ""; DialogResult = DialogResult.OK; };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel], remove);
    }

    /// <summary>Gets the header or footer typed, or null when the text is empty (which removes it).</summary>
    public HeaderFooter? Result
    {
        get
        {
            var t = text.Text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim('\n');
            // A picture read from a file stays with the header until Remove.
            if (removed || (string.IsNullOrWhiteSpace(t) && picture is null)) return null;
            return new HeaderFooter(t.Replace(PageToken, HeaderFooter.PageNumber.ToString(), StringComparison.Ordinal),
                alignment.SelectedIndex switch { 0 => Justification.Left, 2 => Justification.Right, _ => Justification.Center }) { Picture = picture };
        }
    }

    public static string ToEditable(string stored) => stored.Replace(HeaderFooter.PageNumber.ToString(), PageToken, StringComparison.Ordinal);
}
