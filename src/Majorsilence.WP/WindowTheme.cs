using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

/// <summary>Whether the window is light or dark.</summary>
internal enum ThemeChoice
{
    /// <summary>As the system is.</summary>
    System,
    /// <summary>Always light.</summary>
    Light,
    /// <summary>Always dark.</summary>
    Dark,
}

/// <summary>Gives the menus, dialogs and other controls of the framework the colours of a <see cref="Palette"/>.</summary>
internal static class WindowTheme
{
    /// <summary>Gets the colours for a choice.</summary>
    public static Palette For(ThemeChoice choice)
        => choice == ThemeChoice.Dark || (choice == ThemeChoice.System && SystemInformation.PrefersDarkColorScheme) ? Palette.Night : Palette.Light;

    private static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>Gets the colours in effect.</summary>
    public static Palette Current { get; private set; } = Palette.Light;

    /// <summary>Puts the colours into effect, for every window of the program.</summary>
    public static void Apply(Palette p)
    {
        Current = p;
        Theme.LoadFromCss(Css(p));
    }

    /// <summary>Makes a theme of the colours for one part of a window.</summary>
    public static ThemeScope Scope(Palette p)
    {
        var scope = new ThemeScope();
        scope.LoadFromCss(Css(p));
        return scope;
    }

    private static string Css(Palette p)
        // The buttons in the title bar take the colour of text on the accent, so that is the colour of plain text here, and
        // whatever really is on the accent says its own.
        => $$"""
            :root {
              --accent-color: {{Hex(p.Accent)}}; --accent-color-2: {{Hex(p.Mark)}};
              --background-color: {{Hex(p.Bar)}}; --foreground-color: {{Hex(p.Text)}}; --foreground-color-on-accent: {{Hex(p.Text)}}; --foreground-disabled-color: {{Hex(p.Mark)}};
              --control-low-color: {{Hex(p.Field)}}; --control-mid-color: {{Hex(p.Bar)}}; --control-mid-high-color: {{Hex(p.Window)}};
              --control-highlight-low-color: {{Hex(p.Hover)}}; --control-highlight-mid-color: {{Hex(p.Mark)}};
              --border-low-color: {{Hex(p.Line)}}; --border-mid-color: {{Hex(p.Mark)}}; --border-high-color: {{Hex(p.Edge)}};
              --text-selection-background-color: {{Hex(p.Selection)}}; --font-size: 13px;
            }
            FormTitleBar { background-color: {{Hex(p.Window)}}; color: {{Hex(p.Text)}}; }
            Button { background-color: {{Hex(p.Field)}}; color: {{Hex(p.Text)}}; border-color: {{Hex(p.Edge)}}; border-radius: 5px; }
            Button:hover { background-color: {{Hex(p.AccentSoft)}}; color: {{Hex(p.Text)}}; border-color: {{Hex(p.Accent)}}; }
            Button:disabled { color: {{Hex(p.Mark)}}; }
            TextBox, ComboBox, NumericUpDown { background-color: {{Hex(p.Field)}}; border-color: {{Hex(p.Edge)}}; }
            ListBox::selection { background-color: {{Hex(p.AccentSoft)}}; color: {{Hex(p.Text)}}; }
            ScrollBar { background-color: {{Hex(p.Desk)}}; }
            ScrollBar::thumb { background-color: {{Hex(p.Mark)}}; border-radius: 5px; }
            """;
}
