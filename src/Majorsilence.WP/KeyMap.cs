using Majorsilence.Forms;

namespace Majorsilence.WP;

/// <summary>A way of working: which keys do what, and what the window looks like. The documents and the editor are the same.</summary>
internal enum Workspace
{
    /// <summary>This program's own: function keys as in later Windows versions of the word processor it follows.</summary>
    Standard,
    /// <summary>The keys people know from Word.</summary>
    WordLike,
    /// <summary>White on blue, no bars, and the DOS function keys.</summary>
    Classic,
}

/// <summary>
/// The keys of each workspace, as command names. MainForm.Menus.cs says what each command does; a command can have more than one
/// key, and the menu shows the first.
/// </summary>
internal static class KeyMap
{
    private const Keys Ctrl = Keys.Control;
    private const Keys Shift = Keys.Shift;
    private const Keys Alt = Keys.Alt;

    // The same in every workspace.
    private static readonly (Keys Key, string Command)[] Common =
    [
        (Ctrl | Keys.Z, "Edit.Undo"), (Ctrl | Keys.X, "Edit.Cut"), (Ctrl | Keys.C, "Edit.Copy"), (Ctrl | Keys.V, "Edit.Paste"), (Ctrl | Keys.A, "Edit.SelectAll"),
        (Ctrl | Keys.B, "Font.Bold"), (Ctrl | Keys.I, "Font.Italic"), (Ctrl | Keys.U, "Font.Underline"),
        (Ctrl | Shift | Keys.P, "View.SearchCommands"),
    ];

    private static readonly (Keys Key, string Command)[] Windows =
    [
        (Ctrl | Keys.N, "File.New"), (Ctrl | Keys.O, "File.Open"), (Ctrl | Keys.S, "File.Save"), (Ctrl | Keys.P, "File.Print"), (Alt | Keys.F4, "File.Exit"),
        (Ctrl | Keys.F, "Edit.Find"), (Ctrl | Keys.G, "Edit.GoTo"),
        (Ctrl | Keys.L, "Justify.Left"), (Ctrl | Keys.E, "Justify.Center"), (Ctrl | Keys.R, "Justify.Right"), (Ctrl | Keys.J, "Justify.Full"),
        (Keys.F6, "View.NextArea"), (Ctrl | Keys.Tab, "Window.Next"), (Ctrl | Shift | Keys.Tab, "Window.Previous"),
    ];

    private static readonly (Keys Key, string Command)[] StandardKeys =
    [
        (Ctrl | Shift | Keys.Z, "Edit.Redo"), (Ctrl | Keys.Y, "Edit.Redo"),
        (Ctrl | Keys.F4, "File.Close"), (Keys.F3, "File.SaveAs"),
        (Shift | Keys.F2, "Edit.FindNext"), (Alt | Keys.F2, "Edit.FindPrevious"),
        (Ctrl | Keys.F5, "View.Draft"), (Alt | Keys.F5, "View.Page"), (Alt | Keys.F3, "View.RevealCodes"), (Alt | Shift | Keys.F3, "View.Ruler"),
        (Ctrl | Keys.D, "Insert.Date"), (Ctrl | Keys.W, "Insert.Symbol"), (Ctrl | Shift | Keys.Enter, "Insert.PageBreak"),
        (Keys.F9, "Format.Font"), (Ctrl | Keys.F8, "Format.Page"), (Alt | Keys.F8, "Format.Styles"),
        (Keys.F7, "Format.Indent"), (Ctrl | Keys.F7, "Format.HangingIndent"), (Shift | Keys.F7, "Format.CenterLine"), (Alt | Keys.F7, "Format.FlushRight"),
        (Keys.F12, "Table.Create"), (Ctrl | Keys.F12, "Table.Format"), (Shift | Keys.F12, "Table.Borders"),
        (Ctrl | Keys.F1, "Tools.SpellCheck"), (Alt | Keys.F1, "Tools.Thesaurus"), (Alt | Shift | Keys.F1, "Tools.GrammarCheck"),
        (Alt | Keys.F9, "Tools.Sort"), (Shift | Keys.F9, "Tools.Merge"), (Alt | Keys.F12, "Tools.Settings"), (Alt | Keys.F10, "Macro.Play"), (Ctrl | Keys.F10, "Macro.Record"),
    ];

    private static readonly (Keys Key, string Command)[] WordKeys =
    [
        (Ctrl | Keys.Y, "Edit.Redo"), (Ctrl | Shift | Keys.Z, "Edit.Redo"),
        (Ctrl | Keys.W, "File.Close"), (Ctrl | Keys.F4, "File.Close"), (Keys.F12, "File.SaveAs"), (Ctrl | Keys.F2, "File.PrintPreview"),
        (Ctrl | Keys.H, "Edit.Replace"), (Keys.F5, "Edit.GoTo"), (Shift | Keys.F4, "Edit.FindNext"),
        (Ctrl | Alt | Keys.N, "View.Draft"), (Ctrl | Alt | Keys.P, "View.Page"), (Shift | Keys.F1, "View.RevealCodes"), (Ctrl | Keys.F6, "Window.Next"),
        (Alt | Shift | Keys.D, "Insert.Date"), (Ctrl | Keys.Enter, "Insert.PageBreak"), (Ctrl | Shift | Keys.Enter, "Insert.ColumnBreak"),
        (Ctrl | Alt | Keys.F, "Insert.Footnote"), (Ctrl | Alt | Keys.D, "Insert.Endnote"), (Ctrl | Shift | Keys.L, "Insert.Bullets"), (Alt | Shift | Keys.O, "Mark.Contents1"), (Alt | Shift | Keys.I, "Mark.Citation"), (Alt | Keys.Oemplus, "Insert.Equation"),
        (Ctrl | Keys.D, "Format.Font"), (Ctrl | Shift | Keys.S, "Format.Styles"), (Ctrl | Shift | Keys.C, "Format.CopyFormat"), (Ctrl | Shift | Keys.V, "Format.ApplyFormat"),
        (Ctrl | Keys.M, "Format.Indent"), (Ctrl | Keys.T, "Format.HangingIndent"),
        (Ctrl | Keys.D1, "Spacing.Single"), (Ctrl | Keys.D5, "Spacing.OneAndHalf"), (Ctrl | Keys.D2, "Spacing.Double"),
        (Ctrl | Shift | Keys.D, "Font.DoubleUnderline"), (Ctrl | Shift | Keys.K, "Font.SmallCaps"), (Ctrl | Keys.Oemplus, "Font.Subscript"), (Ctrl | Shift | Keys.Oemplus, "Font.Superscript"),
        (Keys.F7, "Tools.SpellCheck"), (Shift | Keys.F7, "Tools.Thesaurus"), (Ctrl | Shift | Keys.G, "Tools.WordCount"), (Alt | Keys.F8, "Macro.Play"),
    ];

    // The function keys as WordPerfect Corporation's own key files name them (the Kermit file wp30.ini, 1990, and the 5.1 manuals).
    // Keys that opened a menu go to the nearest dialog here. Left out for want of anything to do: Shell, Screen, Move,
    // Tab Align, Merge Codes and End Field.
    private static readonly (Keys Key, string Command)[] ClassicKeys =
    [
        (Keys.F1, "Edit.Cancel"), (Keys.F2, "Edit.Find"), (Keys.F3, "Help.Keys"), (Keys.F4, "Format.Indent"), (Keys.F5, "File.Open"),
        (Keys.F6, "Font.Bold"), (Keys.F7, "File.Close"), (Keys.F8, "Font.Underline"), (Keys.F10, "File.Save"), (Keys.F11, "View.RevealCodes"), (Keys.F12, "Edit.Block"),
        (Shift | Keys.F1, "Tools.Settings"), (Shift | Keys.F2, "Edit.FindPrevious"), (Shift | Keys.F3, "Window.Next"), (Shift | Keys.F4, "Format.DoubleIndent"), (Shift | Keys.F5, "Insert.Date"),
        (Shift | Keys.F6, "Format.CenterLine"), (Shift | Keys.F7, "File.Print"), (Shift | Keys.F8, "Format.Page"), (Shift | Keys.F10, "File.Open"),
        (Alt | Keys.F1, "Tools.Thesaurus"), (Alt | Keys.F2, "Edit.Replace"), (Alt | Keys.F3, "View.RevealCodes"), (Alt | Keys.F4, "Edit.Block"), (Alt | Keys.F5, "Mark.Citation"),
        (Alt | Keys.F6, "Format.FlushRight"), (Alt | Keys.F7, "Format.Columns"), (Alt | Keys.F8, "Format.Styles"), (Alt | Keys.F9, "Insert.Image"),
        (Ctrl | Keys.F2, "Tools.SpellCheck"), (Ctrl | Keys.F5, "File.Export"), (Ctrl | Keys.F7, "Insert.Footnote"), (Ctrl | Keys.F8, "Format.Font"), (Ctrl | Keys.F9, "Tools.Merge"), (Alt | Keys.F10, "Macro.Play"), (Ctrl | Keys.F10, "Macro.Record"),
        (Ctrl | Keys.Enter, "Insert.PageBreak"), (Alt | Keys.Oemplus, "View.MenuBar"),
    ];

    /// <summary>Gets the keys of a workspace, in the order menus prefer them.</summary>
    public static IEnumerable<(Keys Key, string Command)> For(Workspace workspace) => workspace switch
    {
        Workspace.WordLike => [.. Windows, .. WordKeys, .. Common],
        Workspace.Classic => [.. ClassicKeys, .. Common],
        _ => [.. Windows, .. StandardKeys, .. Common],
    };

    /// <summary>Gets how a key is written in menus, such as Ctrl+F4.</summary>
    public static string Describe(Keys key)
    {
        var code = key & Keys.KeyCode;
        var name = code switch
        {
            Keys.Enter => "Enter",
            Keys.Oemplus => "=",
            >= Keys.D0 and <= Keys.D9 => ((char)code).ToString(),
            _ => code.ToString(),
        };
        return ((key & Ctrl) != 0 ? "Ctrl+" : "") + ((key & Alt) != 0 ? "Alt+" : "") + ((key & Shift) != 0 ? "Shift+" : "") + name;
    }
}
