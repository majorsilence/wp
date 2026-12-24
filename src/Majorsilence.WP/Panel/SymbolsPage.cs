using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP;

/// <summary>Sets of symbols; a click on one puts it in at the caret. The sets are written for this program, not copied from WordPerfect's character sets.</summary>
internal sealed class SymbolsPage : PanelPage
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

    private const int Across = 8, Cell = Inside / Across;
    private readonly ComboBox set;
    private readonly List<Button> buttons = [];
    private readonly Font large = new("Noto Sans", 16f, Majorsilence.Forms.Drawing.FontStyle.Regular, Majorsilence.Forms.Drawing.GraphicsUnit.Pixel);
    private readonly Action<string> insert;
    private int top;

    public SymbolsPage(DocumentView view, Action<string> insert) : base(view)
    {
        this.insert = insert;
        set = Choice("Set");
        set.Items.AddRange(Sets.Select(s => (object)s.Name).ToArray());
        top = set.Bottom + 10;
        set.SelectedIndexChanged += (_, _) => Fill();
        set.SelectedIndex = 0;
    }

    public override Control First => set;

    internal ComboBox SetBox => set;

    internal IReadOnlyList<Button> SymbolButtons => buttons;

    /// <summary>Gets the characters of a set by name.</summary>
    internal static string CharactersOf(string name) => Sets.First(s => s.Name == name).Characters;

    private void Fill()
    {
        AutoScrollPosition = default;
        foreach (var old in buttons)
        {
            Controls.Remove(old);
            old.Dispose();
        }

        buttons.Clear();
        var characters = Sets[Math.Max(0, set.SelectedIndex)].Characters;
        for (var i = 0; i < characters.Length; i++)
        {
            var character = characters[i].ToString();
            var button = new Button { Text = character, Font = large, AccessibleName = $"{character}, U+{(int)characters[i]:X4}" };
            button.SetBounds(Edge + i % Across * Cell, top + i / Across * Cell, Cell, Cell);
            button.Click += (_, _) => insert(character);
            buttons.Add(button);
            Controls.Add(button);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) large.Dispose();
    }
}
