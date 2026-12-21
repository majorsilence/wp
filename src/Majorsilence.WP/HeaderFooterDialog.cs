using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Edits a header or footer. The page number is typed as {page}.</summary>
internal sealed class HeaderFooterDialog : Form
{
    public const string PageToken = "{page}";

    private readonly TextBox text = new() { Left = 12, Top = 36, Width = 360, Height = 90, Multiline = true, AcceptsReturn = true };
    private readonly ComboBox alignment = new() { Left = 90, Top = 136, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };

    public HeaderFooterDialog(string what, HeaderFooter? existing)
    {
        Text = what;
        Width = 400;
        Height = 230;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        alignment.Items.AddRange(["Left", "Center", "Right"]);
        alignment.SelectedIndex = existing?.Alignment switch { Justification.Left => 0, Justification.Right => 2, _ => 1 };
        text.Text = existing is null ? "" : ToEditable(existing.Text);
        Controls.Add(new Label { Text = "Text (" + PageToken + " is the page number):", Left = 12, Top = 12, Width = 260 });
        Controls.Add(text);
        Controls.Add(new Label { Text = "Alignment:", Left = 12, Top = 139, Width = 75 });
        Controls.Add(alignment);
        var number = new Button { Text = "Page number", Left = 230, Top = 134, Width = 100 };
        number.Click += (_, _) => { text.Text += PageToken; text.SelectionStart = text.Text.Length; };
        Controls.Add(number);
        var ok = new Button { Text = "OK", Left = 222, Top = 166, Width = 70, DialogResult = DialogResult.OK };
        var remove = new Button { Text = "Remove", Left = 50, Top = 166, Width = 70 };
        remove.Click += (_, _) => { text.Text = ""; DialogResult = DialogResult.OK; };
        var cancel = new Button { Text = "Cancel", Left = 300, Top = 166, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(remove);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    /// <summary>Gets the header or footer typed, or null when the text is empty (which removes it).</summary>
    public HeaderFooter? Result
    {
        get
        {
            var t = text.Text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim('\n');
            if (string.IsNullOrWhiteSpace(t)) return null;
            return new HeaderFooter(t.Replace(PageToken, HeaderFooter.PageNumber.ToString(), StringComparison.Ordinal),
                alignment.SelectedIndex switch { 0 => Justification.Left, 2 => Justification.Right, _ => Justification.Center });
        }
    }

    public static string ToEditable(string stored) => stored.Replace(HeaderFooter.PageNumber.ToString(), PageToken, StringComparison.Ordinal);
}
