using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks for the text of a footnote or endnote: a new one, or one to change.</summary>
internal sealed class FootnoteDialog : DialogForm
{
    private readonly TextBox text = new() { Multiline = true };

    public FootnoteDialog(bool endnote = false, string? existing = null)
        : base((existing is null ? "Create " : "Edit ") + (endnote ? "Endnote" : "Footnote"), 360)
    {
        text.Text = existing?.ReplaceLineEndings(Environment.NewLine) ?? "";
        AddField("Text of the note", text, 90);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    public string Note => text.Text.ReplaceLineEndings("\n");
}
