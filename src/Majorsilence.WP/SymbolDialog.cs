using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>A grid of common symbols; the chosen one is inserted at the caret. The sets are written for this program, not copied from WordPerfect's character sets.</summary>
internal sealed class SymbolDialog : Form
{
    private static readonly (string Name, string Characters)[] Sets =
    [
        ("Typographic", "‘’“”‚„–—…•·‹›«»†‡§¶©®™°′″‰¡¿"),
        ("Currency", "$¢£¤¥€₣₤₩₪₫₱₹₺₽"),
        ("Math", "±×÷≠≈≤≥∞√∑∏∫∂∆∇∈∉∩∪⊂⊃≡∝¼½¾¹²³"),
        ("Arrows", "←↑→↓↔↕⇐⇑⇒⇓⇔↩↪"),
        ("Greek", "αβγδεζηθικλμνξοπρστυφχψωΑΒΓΔΕΖΗΘΙΚΛΜΝΞΟΠΡΣΤΥΦΧΨΩ"),
        ("Latin", "ÀÁÂÃÄÅÆÇÈÉÊËÌÍÎÏÑÒÓÔÕÖØÙÚÛÜÝßàáâãäåæçèéêëìíîïñòóôõöøùúûüýÿŒœ"),
        ("Shapes", "■□▪▫▲△▶▷▼▽◀◁◆◇○●★☆✓✗♠♣♥♦♪♫☺"),
    ];

    private readonly ComboBox set = new() { Left = 12, Top = 12, Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Panel grid = new() { Left = 12, Top = 44, Width = 366, Height = 190 };
    private readonly Label preview = new() { Left = 12, Top = 242, Width = 200, Height = 24, Text = "" };

    public SymbolDialog()
    {
        Text = "Symbols";
        Width = 410;
        Height = 340;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        foreach (var (name, _) in Sets) set.Items.Add(name);
        set.SelectedIndexChanged += (_, _) => Fill();
        Controls.Add(set);
        Controls.Add(grid);
        Controls.Add(preview);
        var insert = new Button { Text = "Insert", Left = 214, Top = 262, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Close", Left = 300, Top = 262, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(insert);
        Controls.Add(cancel);
        AcceptButton = insert;
        CancelButton = cancel;
        set.SelectedIndex = 0;
    }

    /// <summary>The symbol chosen, or empty.</summary>
    public string Chosen { get; private set; } = "";

    /// <summary>The characters of a set by name (used by tests).</summary>
    public static string CharactersOf(string name) => Sets.First(s => s.Name == name).Characters;

    private void Fill()
    {
        grid.Controls.Clear();
        var text = Sets[Math.Max(0, set.SelectedIndex)].Characters;
        const int columns = 12;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i].ToString();
            var button = new Button { Text = ch, Left = i % columns * 30, Top = i / columns * 30, Width = 30, Height = 30 };
            button.Click += (_, _) =>
            {
                Chosen = ch;
                preview.Text = $"{ch}   U+{(int)ch[0]:X4}";
            };
            button.DoubleClick += (_, _) =>
            {
                Chosen = ch;
                DialogResult = DialogResult.OK;
            };
            grid.Controls.Add(button);
        }
    }
}
