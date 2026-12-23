using Majorsilence.Forms;

namespace Majorsilence.WP.Controls;

/// <summary>What the caret and editing keys do, by name, for macros.</summary>
public static class KeyActions
{
    private static readonly (string Name, Keys Key, bool Ctrl)[] Moves =
    [
        ("CharPrevious", Keys.Left, false), ("CharNext", Keys.Right, false), ("WordPrevious", Keys.Left, true), ("WordNext", Keys.Right, true),
        ("LineUp", Keys.Up, false), ("LineDown", Keys.Down, false), ("LineBeg", Keys.Home, false), ("LineEnd", Keys.End, false),
        ("ParagraphPrevious", Keys.Up, true), ("ParagraphNext", Keys.Down, true), ("ScreenUp", Keys.PageUp, false), ("ScreenDown", Keys.PageDown, false),
        ("DocTop", Keys.Home, true), ("DocBottom", Keys.End, true),
    ];

    /// <summary>Gets every action with its key: <c>Pos...</c> moves the caret, <c>Select...</c> takes the selection along.</summary>
    public static IReadOnlyList<(string Name, Keys Key, bool Ctrl, bool Shift)> All { get; } =
    [
        .. Moves.Select(m => ("Pos" + m.Name, m.Key, m.Ctrl, false)), .. Moves.Select(m => ("Select" + m.Name, m.Key, m.Ctrl, true)),
        ("DeleteCharPrevious", Keys.Back, false, false), ("DeleteCharNext", Keys.Delete, false, false),
        ("HardReturn", Keys.Enter, false, false), ("Tab", Keys.Tab, false, false), ("TabPrevious", Keys.Tab, false, true), ("ToggleTypeover", Keys.Insert, false, false),
    ];

    /// <summary>Gets the name of what a key does, or null.</summary>
    public static string? NameOf(Keys key, bool ctrl, bool shift)
    {
        foreach (var a in All)
            if (a.Key == key && (a.Ctrl == ctrl || !All.Any(o => o.Key == key && o.Ctrl)) && (a.Shift == shift || !All.Any(o => o.Key == key && o.Shift != a.Shift))) return a.Name;
        return null;
    }
}
