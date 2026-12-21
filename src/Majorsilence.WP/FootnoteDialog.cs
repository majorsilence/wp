using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Asks for the text of a footnote.</summary>
internal sealed class FootnoteDialog : Form
{
    private readonly TextBox text = new() { Left = 12, Top = 12, Width = 340, Height = 90, Multiline = true };

    public FootnoteDialog(bool endnote = false)
    {
        Text = endnote ? "Create Endnote" : "Create Footnote";
        Width = 380;
        Height = 190;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Controls.Add(text);
        var ok = new Button { Text = "OK", Left = 200, Top = 112, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 278, Top = 112, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public string Note => text.Text;
}
