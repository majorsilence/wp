using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks for the text of a footnote.</summary>
internal sealed class FootnoteDialog : DialogForm
{
    private readonly TextBox text = new() { Multiline = true };

    public FootnoteDialog(bool endnote = false)
        : base(endnote ? "Create Endnote" : "Create Footnote", 360)
    {
        AddField("Text of the note", text, 90);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    public string Note => text.Text;
}
