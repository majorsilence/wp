using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>Lists the keys of the current workspace.</summary>
internal sealed class KeysDialog : Form
{
    private readonly ListBox list = new() { Left = 12, Top = 12, Width = 380, Height = 380 };

    public KeysDialog(IEnumerable<string> lines)
    {
        Text = "Keys";
        Width = 418;
        Height = 480;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        foreach (var line in lines) list.Items.Add(line);
        Controls.Add(list);
        var close = new Button { Text = "Close", Left = 312, Top = 404, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(close);
        AcceptButton = close;
        CancelButton = close;
    }

    internal ListBox List => list;
}
