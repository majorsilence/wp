using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>A one-line question.</summary>
internal static class Prompt
{
    /// <summary>Asks for a line of text. Returns null when cancelled.</summary>
    public static string? Ask(IWin32Window owner, string title, string question, string initial = "", bool secret = false)
    {
        using var form = Create(title, question, initial, secret, out var box);
        return form.ShowDialog(owner) == DialogResult.OK ? box.Text : null;
    }

    /// <summary>Makes the window that asks.</summary>
    internal static DialogForm Create(string title, string question, string initial, bool secret, out TextBox answer)
    {
        var form = new DialogForm(title);
        var box = new TextBox { Text = initial };
        if (secret) box.PasswordCharacter = '*';
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        form.AddField(question, box);
        form.SetButtons(ok, cancel, [ok, cancel]);
        answer = box;
        return form;
    }
}
