using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Lists the keys of the current workspace.</summary>
internal sealed class KeysDialog : DialogForm
{
    private readonly ListBox list = new() { };

    public KeysDialog(IEnumerable<string> lines)
        : base("Keys", 380)
    {
        foreach (var line in lines) list.Items.Add(line);
        list.AccessibleName = "Keys";
        AddWide(list, 380);
        var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel };
        SetButtons(close, close, [close]);
    }

    internal ListBox List => list;
}
