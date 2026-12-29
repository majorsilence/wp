using System.Diagnostics;
using System.Globalization;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP.Macros;

/// <summary>
/// Carries out macros in the window: commands by the names the menus and keys use, and the functions listed here. Nothing here
/// reads or writes a file or starts a program; commands that do ask the user first, as they do from the menus.
/// </summary>
internal sealed class MacroPlayer : IMacroHost
{
    /// <param name="Name">The name.</param>
    /// <param name="Shape">How it is written, for the list in the editor.</param>
    /// <param name="Least">The fewest values.</param>
    /// <param name="Most">The most values.</param>
    /// <param name="Run">Does it.</param>
    private sealed record Function(string Name, string Shape, int Least, int Most, Func<object[], object> Run);

    private const int MostTimes = 10_000;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);
    private static readonly object Done = true;

    private readonly MainForm form;
    private readonly Dictionary<string, Function> functions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> commands;
    private readonly Stopwatch clock = new();
    private WpDocument? grouped;

    public MacroPlayer(MainForm form)
    {
        this.form = form;
        ShowMessage = text => Majorsilence.Forms.MessageBox.Show(form, text, "Macro", Majorsilence.Forms.MessageBoxButtons.OK, Majorsilence.Forms.MessageBoxIcon.Information);
        AskText = (question, first) => Prompt.Ask(form, "Macro", question, first);
        AskYesNo = question => Majorsilence.Forms.MessageBox.Show(form, question, "Macro", Majorsilence.Forms.MessageBoxButtons.YesNo, Majorsilence.Forms.MessageBoxIcon.Question) == Majorsilence.Forms.DialogResult.Yes;
        commands = form.CommandNames.Where(n => !n.StartsWith("Macro.", StringComparison.Ordinal)).ToDictionary(n => n, n => n, StringComparer.OrdinalIgnoreCase);
        void Add(string shape, int least, int most, Func<object[], object> run)
        {
            var name = shape.Split('(')[0];
            functions.Add(name, new Function(name, shape, least, most, run));
        }

        void Do(string shape, int least, int most, Action<object[]> run) => Add(shape, least, most, v => { run(v); return Done; });

        // ---- typing and moving
        Do("Type(\"text\")", 1, 1, v => TypeAsKeys(Text(v[0])));
        foreach (var a in KeyActions.All)
            Do(a.Name + "(1)", 0, 1, v => Times(v, () => View.HandleKey(a.Key, a.Ctrl, a.Shift, false)));
        Do("GoToPage(1)", 1, 1, v => form.GoToPage(Whole(v[0], 1, int.MaxValue)));

        // ---- finding
        Add("Find(\"text\")", 1, 2, v => View.Find(Text(v[0]), false, v.Length > 1 && Truth(v[1])));
        Add("FindNext(\"text\")", 1, 2, v => FindOnward(Text(v[0]), v.Length > 1 && Truth(v[1])));
        Add("FindPrevious(\"text\")", 1, 2, v => View.Find(Text(v[0]), true, v.Length > 1 && Truth(v[1])));
        Add("ReplaceAll(\"find\", \"replace\")", 2, 3, v => (double)View.ReplaceAll(Text(v[0]), Text(v[1]), v.Length > 2 && Truth(v[2])));

        // ---- formatting
        Do("Font(\"Arial\")", 1, 1, v => form.SetFont(Text(v[0])));
        Do("FontSize(12)", 1, 1, v => form.SetFontSize(Between(v[0], 1, 400)));
        Do("LineSpacing(1.5)", 1, 1, v => form.SetSpacing(Between(v[0], 0.5, 10)));
        Do("AttributeOn(\"Bold\")", 1, 1, v => Attribute(Text(v[0]), true));
        Do("AttributeOff(\"Bold\")", 1, 1, v => Attribute(Text(v[0]), false));
        Do("Style(\"Heading 1\")", 1, 1, v =>
        {
            if (!View.ApplyStyle(Text(v[0]))) throw new MacroException(0, "There is no style named \"" + Text(v[0]) + "\".");
        });

        // ---- inserting
        Do("ParagraphIndent(1, 0.5)", 2, 2, v => View.SetParagraphIndent(Between(v[0], 0, 20), Between(v[1], 0, 20)));
        Do("InsertTable(3, 2)", 2, 2, v => View.InsertTable(Whole(v[0], 1, 200), Whole(v[1], 1, 12)));
        Do("InsertFootnote(\"text\")", 1, 1, v => View.InsertFootnote(Text(v[0])));
        Do("InsertEndnote(\"text\")", 1, 1, v => View.InsertFootnote(Text(v[0]), true));

        // ---- tables, pictures and text boxes
        Do("TableColumnWidths(\"2, 1.5\")", 1, 1, v => form.Say("TableColumnWidths", [Text(v[0])]));
        Do("TableBorders(\"Grid\")", 1, 1, v => form.Say("TableBorders", [Named<TableBorders>(v[0])]));
        Do("TableFill(\"Cell\", \"FFEE99\")", 2, 2, v => form.Say("TableFill", [Named<TableScope>(v[0]), Text(v[1])]));
        Do("HeaderRows(1)", 1, 1, v => form.Say("HeaderRows", [(double)Whole(v[0], 0, 50)]));
        Do("ObjectWidth(2.5)", 1, 1, v => form.Say("ObjectWidth", [Between(v[0], 0.1, 20)]));
        Do("ObjectText(\"text\")", 1, 1, v => form.Say("ObjectText", [Text(v[0])]));

        // ---- the page and styles
        Do("PaperSize(\"Letter\")", 1, 1, v => form.Say("PaperSize", [Paper(Text(v[0]))]));
        Do("Margins(1, 1, 1, 1)", 4, 4, v =>
        {
            var (l, r, t, b) = (Between(v[0], 0, 10), Between(v[1], 0, 10), Between(v[2], 0, 10), Between(v[3], 0, 10));
            if (!PagePropertiesPage.Fits(View.Document.Page.Width, View.Document.Page.Height, l, r, t, b)) throw new MacroException(0, "The margins leave no room for text.");
            form.Say("Margins", [l, r, t, b]);
        });
        Do("Columns(2, 0.5)", 1, 2, v => form.Say("Columns", [(double)Whole(v[0], 1, 6), v.Length > 1 ? Between(v[1], 0, 2) : View.Document.Page.ColumnGap]));
        Do("TabStops(0.5, \"1, 2.5\")", 1, 2, v => form.Say("TabStops", [Between(v[0], 0.1, 4), v.Length > 1 ? Text(v[1]) : ""]));
        Do("PleadingPaper(28)", 1, 1, v => form.Say("PleadingPaper", [(double)Whole(v[0], 0, 60)]));
        Do("SpaceToPleading()", 0, 0, _ => form.Say("SpaceToPleading", []));
        Do("SaveStyle(\"name\")", 1, 1, v => form.Say("SaveStyle", [Text(v[0])]));
        Do("DeleteStyle(\"name\")", 1, 1, v => form.Say("DeleteStyle", [Text(v[0])]));

        // ---- asking and telling
        Do("Message(\"text\")", 1, 1, v => Dialog(() => { ShowMessage(MacroProgram.Text(v[0])); return true; }));
        Add("Ask(\"question\", \"first answer\")", 1, 2, v => Dialog(() => AskText(Text(v[0]), v.Length > 1 ? MacroProgram.Text(v[1]) : "")) ?? throw new MacroStopped());
        Add("Confirm(\"question\")", 1, 1, v => Dialog(() => AskYesNo(Text(v[0]))));

        // ---- the document
        Add("SelectedText()", 0, 0, _ => View.SelectedText);
        Add("AtStart()", 0, 0, _ => View.CaretIndex == 0);
        Add("AtEnd()", 0, 0, _ => View.CaretIndex >= View.Document.Count);
        Add("PageNumber()", 0, 0, _ => View.TextLayout.Locate(View.CaretIndex).Page + 1.0);
        Add("PageCount()", 0, 0, _ => (double)View.TextLayout.Pages.Count);
        Add("WordCount()", 0, 0, _ => (double)View.Document.GetText().Split([' ', '\n', '\t', '\f'], StringSplitOptions.RemoveEmptyEntries).Length);

        // ---- texts and numbers
        Add("Date(\"yyyy-MM-dd\")", 0, 1, v => Formatted(v.Length > 0 ? Text(v[0]) : "D"));
        Add("Length(\"text\")", 1, 1, v => (double)Text(v[0]).Length);
        Add("Upper(\"text\")", 1, 1, v => Text(v[0]).ToUpper(CultureInfo.CurrentCulture));
        Add("Lower(\"text\")", 1, 1, v => Text(v[0]).ToLower(CultureInfo.CurrentCulture));
        Add("Trim(\"text\")", 1, 1, v => Text(v[0]).Trim());
        Add("Part(\"text\", 1, 3)", 2, 3, v =>
        {
            var text = Text(v[0]);
            var from = Math.Min(Whole(v[1], 1, int.MaxValue) - 1, text.Length);
            return text.Substring(from, v.Length > 2 ? Math.Min(Whole(v[2], 0, int.MaxValue), text.Length - from) : text.Length - from);
        });
        Add("Position(\"text\", \"find\")", 2, 2, v => Text(v[0]).IndexOf(Text(v[1]), StringComparison.Ordinal) + 1.0);
        Add("Text(1)", 1, 1, v => MacroProgram.Text(v[0]));
        Add("Number(\"1\")", 1, 1, v => v[0] is double d ? d
            : double.TryParse(MacroProgram.Text(v[0]).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) ? n : throw new MacroException(0, "\"" + MacroProgram.Text(v[0]) + "\" is not a number."));
        Add("Round(1.234, 2)", 1, 2, v => Math.Round(Between(v[0], -1e300, 1e300), v.Length > 1 ? Whole(v[1], 0, 10) : 0, MidpointRounding.AwayFromZero));
    }

    private DocumentView View => form.View;

    /// <summary>Gets or sets how a message is shown. Tests answer for the user.</summary>
    internal Action<string> ShowMessage { get; set; }

    /// <summary>Gets or sets how a question for text is asked; null means Cancel.</summary>
    internal Func<string, string, string?> AskText { get; set; }

    /// <summary>Gets or sets how a yes or no question is asked.</summary>
    internal Func<string, bool> AskYesNo { get; set; }

    /// <summary>Gets or sets how long a macro runs before the user is asked whether to stop it.</summary>
    internal TimeSpan AskAfter { get; set; } = Patience;

    /// <summary>Gets examples of everything a macro can say, for the editor.</summary>
    public IEnumerable<string> Shapes => ["If condition", "While condition", "Repeat 3", "name := \"value\"", "Quit", .. functions.Values.Select(f => f.Shape), .. commands.Values.Order(StringComparer.Ordinal)];

    /// <summary>Plays a macro. All it does to a document is one step to undo. Throws <see cref="MacroException"/>.</summary>
    public void Play(string text)
    {
        var program = MacroProgram.Parse(text, this);
        clock.Restart();
        try
        {
            Group();
            program.Play();
        }
        finally { Ungroup(); }
    }

    MacroSignature? IMacroHost.Find(string name)
        => functions.TryGetValue(name, out var f) ? new MacroSignature(f.Name, f.Least, f.Most) : commands.TryGetValue(name, out var command) ? new MacroSignature(command, 0, 0) : null;

    object IMacroHost.Call(string name, object[] values)
    {
        if (functions.TryGetValue(name, out var f)) return f.Run(values);
        // Undo and Redo work on finished steps, so the macro's own is finished first.
        var steps = name is "Edit.Undo" or "Edit.Redo";
        if (steps) Ungroup();
        Dialog(() => form.RunCommand(name));
        if (form.IsDisposed || !form.Visible) throw new MacroStopped();   // it closed the program
        if (steps || grouped != View.Document) Group();
        return Done;
    }

    void IMacroHost.Step() => Tick();

    private void Tick()
    {
        if (clock.Elapsed < AskAfter) return;
        if (Dialog(() => AskYesNo("The macro is still running. Stop it?"))) throw new MacroStopped();
    }

    // The time the user takes to answer does not count.
    private T Dialog<T>(Func<T> show)
    {
        try { return show(); }
        finally { clock.Restart(); }
    }

    private void Group()
    {
        Ungroup();
        grouped = View.Document;
        grouped.BeginGroup("Macro");
    }

    private void Ungroup()
    {
        grouped?.EndGroup();
        grouped = null;
    }

    // ---- values --------------------------------------------------------------------------------------------------------

    private static string Text(object value) => value as string ?? throw new MacroException(0, "A text is needed here, in quotation marks, not " + MacroProgram.Text(value) + ".");

    private static string Paper(string name)
        => PagePropertiesPage.Papers.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Name
           ?? throw new MacroException(0, "The paper is one of " + string.Join(", ", PagePropertiesPage.Papers.Select(p => p.Name)) + ".");

    private static string Named<T>(object value) where T : struct, Enum
        => Enum.TryParse<T>(Text(value), true, out var found) && Enum.IsDefined(found) ? found.ToString()
            : throw new MacroException(0, "One of " + string.Join(", ", Enum.GetNames<T>()) + " is needed here.");

    private static bool Truth(object value) => value is bool b ? b : throw new MacroException(0, "True or False is needed here.");

    private static double Between(object value, double least, double most)
        => value is not double d ? throw new MacroException(0, "A number is needed here, not \"" + MacroProgram.Text(value) + "\".")
            : d >= least && d <= most ? d : throw new MacroException(0, MacroProgram.Text(d) + " is out of range.");

    private static int Whole(object value, int least, int most) => Between(value, least, most) is var d && d == Math.Floor(d) ? (int)d : throw new MacroException(0, "A whole number is needed here.");

    // ---- doing ---------------------------------------------------------------------------------------------------------

    private void Times(object[] values, Action action)
    {
        for (var n = values.Length == 0 ? 1 : Whole(values[0], 0, MostTimes); n > 0; n--)
        {
            Tick();
            action();
        }
    }

    // Find goes round to the top; this one ends at the end, so that a loop over all matches does.
    private bool FindOnward(string text, bool matchCase)
    {
        var (start, end) = View.Selection;
        if (!View.Find(text, false, matchCase)) return false;
        if (View.Selection.Start >= end) return true;
        View.Select(start, end);
        return false;
    }

    // As if typed: lists go on, cells are left and QuickCorrect works as it does at the keyboard.
    private void TypeAsKeys(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            Tick();
            if (text[i] == '\n') View.HandleKey(Majorsilence.Forms.Keys.Enter, false, false, false);
            else if (text[i] == '\t') View.HandleKey(Majorsilence.Forms.Keys.Tab, false, false, false);
            else if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length) View.TypeText(text.Substring(i++, 2));
            else View.TypeText(text[i].ToString());
        }
    }

    private static readonly Dictionary<string, int> Attributes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Bold"] = Attr.Bold, ["Italic"] = Attr.Italic, ["Underline"] = Attr.Underline, ["DoubleUnderline"] = Attr.DoubleUnderline, ["Strikeout"] = Attr.Strikeout,
        ["Superscript"] = Attr.Superscript, ["Subscript"] = Attr.Subscript, ["SmallCaps"] = Attr.SmallCaps, ["Redline"] = Attr.Redline,
    };

    private void Attribute(string name, bool on)
    {
        if (!Attributes.TryGetValue(name, out var attribute)) throw new MacroException(0, "There is no attribute named \"" + name + "\". Use one of " + string.Join(", ", Attributes.Keys) + ".");
        var (s, e) = View.Selection;
        var has = e > s ? Enumerable.Range(s, e - s).Where(i => View.Document[i].IsChar).All(i => View.Document.StateAt(i).Has(attribute)) : View.StateAtCaret.Has(attribute);
        if (has != on) View.ToggleAttribute(attribute);
    }

    private static string Formatted(string format)
    {
        try { return DateTime.Now.ToString(format, CultureInfo.CurrentCulture); }
        catch (FormatException) { throw new MacroException(0, "\"" + format + "\" is not a way to write a date."); }
    }
}
