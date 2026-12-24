using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>What the Properties pages ask of the window.</summary>
/// <param name="Run">Runs a command.</param>
/// <param name="State">Gets the formatting at the caret or of the selection.</param>
/// <param name="SetFont">Sets the font.</param>
/// <param name="SetSize">Sets the font size in points.</param>
/// <param name="Say">Does something a macro has a statement for, and writes the statement down while one is recorded.</param>
internal sealed record PropertyHost(Action<string> Run, Func<TextState> State, Action<string> SetFont, Action<double> SetSize, Action<string, object[]> Say);

/// <summary>A page of properties. Its controls show what is in the document, and a change in one is made at once.</summary>
internal abstract class PropertyPage(DocumentView view, PropertyHost host) : PanelPage(view)
{
    // What each control was last given, so that what is being typed is not written over while nothing else changed.
    private readonly Dictionary<Control, string> given = [];
    private bool showing;

    protected PropertyHost Host { get; } = host;

    /// <summary>Gets what the properties are of.</summary>
    public abstract string Title { get; }

    public sealed override void Sync()
    {
        showing = true;
        try { Load(); }
        finally { showing = false; }
    }

    public sealed override void DocumentShown()
    {
        given.Clear();
        Sync();
    }

    public sealed override void Opened(bool byCommand) => DocumentShown();

    /// <summary>Puts in what has been typed and not yet entered, before something else is done with the document.</summary>
    public void CommitTyped()
    {
        foreach (var (box, entered) in entries.ToList()) Commit(box, entered);
    }

    /// <summary>Shows what is there now.</summary>
    protected abstract void Load();

    protected void Set(TextBox box, string value)
    {
        if (given.GetValueOrDefault(box) == value) return;
        box.Text = given[box] = value;
    }

    protected static void Set(ComboBox list, int index)
    {
        if (list.SelectedIndex != index) list.SelectedIndex = index;
    }

    protected static void Set(CheckBox box, bool on)
    {
        if (box.Checked != on) box.Checked = on;
    }

    protected ComboBox Choice(string label, Action<int> chosen, params string[] items)
    {
        var list = Choice(label);
        list.Items.AddRange(items);
        list.SelectedIndexChanged += (_, _) => { if (!showing && list.SelectedIndex >= 0) Do(() => chosen(list.SelectedIndex)); };
        return list;
    }

    protected CheckBox Check(string text, Action<bool> changed)
    {
        var box = Check(text);
        box.CheckedChanged += (_, _) => { if (!showing) Do(() => changed(box.Checked)); };
        return box;
    }

    // What was typed goes in when Enter is pressed or the field is left.
    protected TextBox Typed(string label, Action<string> entered, int height = 28)
    {
        var box = Field(label, height);
        box.LostFocus += (_, _) => Commit(box, entered);
        entries[box] = entered;
        return box;
    }

    private readonly Dictionary<TextBox, Action<string>> entries = [];

    private void Commit(TextBox box, Action<string> entered)
    {
        if (showing || given.GetValueOrDefault(box) == box.Text) return;
        var typed = box.Text;
        given.Remove(box);
        Do(() => entered(typed));
    }

    private void Do(Action change)
    {
        change();
        Sync();
    }

    public override bool PressEnter(Control field, bool shift)
    {
        if (field is not TextBox box || !entries.TryGetValue(box, out var entered)) return false;
        Commit(box, entered);
        return true;
    }

    protected static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    protected static bool TryNumber(string text, out double value)
        => double.TryParse(text.Trim().TrimEnd('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
}

/// <summary>Font, attributes, justification, spacing and indents.</summary>
internal sealed class TextPropertiesPage : PropertyPage
{
    private static readonly double[] Sizes = [8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72];
    private static readonly (string Text, string Command, int Attribute)[] Attributes =
    [
        ("Bold", "Font.Bold", Attr.Bold), ("Italic", "Font.Italic", Attr.Italic), ("Underline", "Font.Underline", Attr.Underline),
        ("Double underline", "Font.DoubleUnderline", Attr.DoubleUnderline), ("Strikeout", "Font.Strikeout", Attr.Strikeout),
        ("Superscript", "Font.Superscript", Attr.Superscript), ("Subscript", "Font.Subscript", Attr.Subscript),
        ("Small caps", "Font.SmallCaps", Attr.SmallCaps), ("Redline", "Font.Redline", Attr.Redline),
    ];

    private static readonly string[] Spacings = ["Spacing.Single", "Spacing.OneAndHalf", "Spacing.Double"];
    private static readonly string[] Justifications = ["Justify.Left", "Justify.Center", "Justify.Right", "Justify.Full", "Justify.All"];

    private static readonly Justification[] Order = [Justification.Left, Justification.Center, Justification.Right, Justification.Full, Justification.FullAllLines];

    private readonly TextBox font;
    private readonly ComboBox size;
    private readonly ComboBox align;
    private readonly ComboBox spacing;
    private readonly List<CheckBox> attributes = [];

    public TextPropertiesPage(DocumentView view, PropertyHost host) : base(view, host)
    {
        font = Typed("Font", name => { if (name.Trim().Length > 0) Host.SetFont(name.Trim()); });
        size = Choice("Size", i => Host.SetSize(Sizes[i]), [.. Sizes.Select(Number)]);
        align = Choice("Justification", i => Host.Run(Justifications[i]), "Left", "Center", "Right", "Full", "All lines");
        spacing = Choice("Line spacing", i => Host.Run(Spacings[i]), "Single", "1.5 lines", "Double");
        foreach (var (text, command, _) in Attributes) attributes.Add(Check(text, _ => Host.Run(command)));
        Gap(8);
        Buttons(false, ("Indent", () => Host.Run("Format.Indent")), ("Double indent", () => Host.Run("Format.DoubleIndent")));
        Buttons(false, ("Hanging indent", () => Host.Run("Format.HangingIndent")), ("Center line", () => Host.Run("Format.CenterLine")));
        Buttons(false, ("Flush right", () => Host.Run("Format.FlushRight")));
    }

    public override string Title => "Text";

    public override Control First => font;

    internal TextBox FontBox => font;

    internal ComboBox SizeBox => size;

    internal ComboBox AlignBox => align;

    internal ComboBox SpacingBox => spacing;

    internal CheckBox AttributeBox(string name) => attributes[Array.FindIndex(Attributes, a => a.Text == name)];

    protected override void Load()
    {
        var state = Host.State();
        Set(font, state.FontName);
        Set(size, Array.FindIndex(Sizes, s => Math.Abs(s - state.FontSize) < 0.05));
        Set(align, Array.IndexOf(Order, state.Justification));
        Set(spacing, Array.FindIndex([1.0, 1.5, 2.0], s => Math.Abs(s - state.LineSpacing) < 0.005));
        for (var i = 0; i < Attributes.Length; i++) Set(attributes[i], state.Has(Attributes[i].Attribute));
    }
}

/// <summary>Column widths, borders, fill and header rows of the table at the caret.</summary>
internal sealed class TablePropertiesPage : PropertyPage
{
    private static readonly (string Name, int Color)[] Fills = [("Blue", 0xD6EAF0), ("Sand", 0xF5E6C4), ("Grey", 0xE0E4E4), ("Rose", 0xF5D5D0)];

    private readonly TextBox widths;
    private readonly ComboBox borders;
    private readonly ComboBox scope;
    private readonly TextBox color;
    private readonly ComboBox header;
    private readonly Label status;

    public TablePropertiesPage(DocumentView view, PropertyHost host) : base(view, host)
    {
        widths = Typed("Column widths in inches, separated by commas", SetWidths);
        borders = Choice("Borders", i => Host.Say("TableBorders", [((TableBorders)i).ToString()]), "Every cell", "Outside only", "None");
        scope = Choice("Fill applies to");
        scope.Items.AddRange(["Cell", "Row", "Column", "Table"]);
        scope.SelectedIndex = 0;
        var pair = Buttons(false, (Fills[0].Name, () => Fill(Fills[0].Color)), (Fills[1].Name, () => Fill(Fills[1].Color)));
        var more = Buttons(false, (Fills[2].Name, () => Fill(Fills[2].Color)), (Fills[3].Name, () => Fill(Fills[3].Color)));
        foreach (var (button, i) in pair.Concat(more).Select((b, i) => (b, i)))
        {
            button.Style.BackgroundColor = System.Drawing.Color.FromArgb(Fills[i].Color | unchecked((int)0xFF000000));
            button.Style.ForegroundColor = System.Drawing.Color.Black;
        }

        Buttons(false, ("No fill", () => Fill(-1)));
        color = Typed("Or a colour as RRGGBB", text => { if (ParseColor(text) is { } rgb) Fill(rgb); else status!.Text = "Give the colour as six hex digits, RRGGBB."; });
        header = Choice("Header rows, repeated on each page", i => Host.Say("HeaderRows", [(double)i]), "0", "1", "2", "3", "4", "5");
        status = Note("", 36);
    }

    public override string Title => "Table";

    public override Control First => widths;

    internal TextBox WidthsBox => widths;

    internal ComboBox BordersBox => borders;

    internal ComboBox ScopeBox => scope;

    internal TextBox ColorBox => color;

    internal ComboBox HeaderBox => header;

    internal string Status => status.Text;

    internal static int? ParseColor(string text)
        => text.Trim().TrimStart('#') is { Length: 6 } t && int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb) ? rgb : null;

    /// <summary>Reads comma-separated widths in inches; null unless there are exactly <paramref name="count"/> usable numbers.</summary>
    internal static double[]? ParseWidths(string text, int count)
    {
        var parts = text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != count) return null;
        var result = new double[count];
        for (var i = 0; i < count; i++)
            if (!TryNumber(parts[i], out result[i]) || result[i] < 0.2 || result[i] > 20) return null;
        return result;
    }

    private void SetWidths(string text)
    {
        if (View.TableFormat() is not { } now) return;
        if (ParseWidths(text, now.Widths.Length) is null) { status.Text = $"Give {now.Widths.Length} widths, each from 0.2 to 20 inches."; return; }
        status.Text = "";
        Host.Say("TableColumnWidths", [text.Trim()]);
    }

    private void Fill(int rgb)
    {
        status.Text = "";
        Host.Say("TableFill", [((TableScope)Math.Max(0, scope.SelectedIndex)).ToString(), rgb < 0 ? "none" : rgb.ToString("X6", CultureInfo.InvariantCulture)]);
    }

    protected override void Load()
    {
        if (View.TableFormat() is not { } now) return;
        Set(widths, string.Join(", ", now.Widths.Select(Number)));
        Set(borders, (int)now.Borders);
        Set(header, Math.Min(View.TableHeaderRows, 5));
    }
}

/// <summary>Where the selected picture or text box sits, how wide it is, and a box's text.</summary>
internal sealed class ObjectPropertiesPage : PropertyPage
{
    private readonly bool box;
    private readonly ComboBox side;
    private readonly CheckBox beside;
    private readonly TextBox width;
    private readonly TextBox? text;

    public ObjectPropertiesPage(DocumentView view, PropertyHost host, bool box) : base(view, host)
    {
        this.box = box;
        side = Choice("Position", i => Host.Run(i switch { 1 => "Object.Center", 2 => "Object.Right", _ => "Object.Left" }), "Left", "Center", "Right");
        beside = Check("Text runs beside it", on => Host.Run(on ? "Object.Beside" : "Object.OwnLine"));
        Gap(8);
        width = Typed("Width in inches", entered => { if (TryNumber(entered, out var inches) && inches > 0) Host.Say("ObjectWidth", [inches]); });
        if (box) text = Typed("Text", entered => Host.Say("ObjectText", [entered.Replace("\r", "", StringComparison.Ordinal)]), 140);
        Gap(8);
        Buttons(false, ("Delete", () => Host.Run("Object.Delete")));
    }

    public override string Title => box ? "Text box" : "Picture";

    public override Control First => text ?? (Control)width;

    internal ComboBox SideBox => side;

    internal CheckBox BesideBox => beside;

    internal TextBox WidthBox => width;

    internal TextBox? TextField => text;

    protected override void Load()
    {
        if (View.SelectedObject is not (>= 0 and var at)) return;
        if (box != (View.Document[at].Kind == CodeKind.TextBox)) return;
        Set(side, View.ObjectSide switch { Justification.Center => 1, Justification.Right => 2, _ => 0 });
        Set(beside, View.ObjectBeside);
        Set(width, Number(View.ObjectWidth));
        if (text is not null && View.Document[at].Data is TextBoxData data) Set(text, data.Text);
    }
}

/// <summary>An equation or form field: it is changed in its own window.</summary>
internal sealed class OtherPropertiesPage : PropertyPage
{
    private readonly Button edit;

    public OtherPropertiesPage(DocumentView view, PropertyHost host) : base(view, host)
    {
        edit = Buttons(true, ("Edit...", () => Host.Run("Object.Edit")))[0];
        Buttons(false, ("Delete", () => Host.Run("Object.Delete")));
    }

    public override string Title => View.SelectedEquation is not null ? "Equation" : "Form field";

    public override Control First => edit;

    protected override void Load() { }
}
