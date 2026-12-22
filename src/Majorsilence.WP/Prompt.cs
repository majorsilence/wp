using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>A one-line question.</summary>
internal static class Prompt
{
    /// <summary>Asks for a line of text. Returns null when cancelled.</summary>
    public static string? Ask(IWin32Window owner, string title, string question, string initial = "", bool secret = false)
    {
        using var form = new Form { Text = title, Width = 340, Height = 150, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var box = new TextBox { Left = 12, Top = 38, Width = 300, Text = initial };
        if (secret) box.PasswordCharacter = '*';
        var ok = new Button { Text = "OK", Left = 156, Top = 72, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 232, Top = 72, Width = 70, DialogResult = DialogResult.Cancel };
        form.Controls.Add(new Label { Text = question, Left = 12, Top = 12, Width = 300 });
        form.Controls.Add(box);
        form.Controls.Add(ok);
        form.Controls.Add(cancel);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        return form.ShowDialog(owner) == DialogResult.OK ? box.Text : null;
    }
}
