using System.Drawing;

namespace Majorsilence.WP.Controls;

/// <summary>The colours of the window: one set for light, one for dark and one for the blue screen. Everything the program draws itself takes its colours from here.</summary>
public sealed record Palette
{
    /// <summary>Gets whether text is light on dark.</summary>
    public bool Dark { get; private init; }

    /// <summary>Gets the colour behind the title and between the bars.</summary>
    public Color Window { get; private init; }

    /// <summary>Gets the colour of bars and panels.</summary>
    public Color Bar { get; private init; }

    /// <summary>Gets the colour around the pages.</summary>
    public Color Desk { get; private init; }

    /// <summary>Gets the page of the dark page option, and the page itself in the other sets.</summary>
    public Color Page { get; private init; }

    /// <summary>Gets the colour of text on <see cref="Page"/>.</summary>
    public Color Ink { get; private init; }

    /// <summary>Gets the colour of text and icons.</summary>
    public Color Text { get; private init; }

    /// <summary>Gets the colour of less important text.</summary>
    public Color Muted { get; private init; }

    /// <summary>Gets the colour of dividing lines.</summary>
    public Color Line { get; private init; }

    /// <summary>Gets the colour of the grip of a scroll bar and other marks that must be seen.</summary>
    public Color Mark { get; private init; }

    /// <summary>Gets the colour of the edges of fields and buttons.</summary>
    public Color Edge { get; private init; }

    /// <summary>Gets the colour behind what the pointer is on.</summary>
    public Color Hover { get; private init; }

    /// <summary>Gets the colour inside fields.</summary>
    public Color Field { get; private init; }

    /// <summary>Gets the accent.</summary>
    public Color Accent { get; private init; }

    /// <summary>Gets the colour behind what is switched on or chosen.</summary>
    public Color AccentSoft { get; private init; }

    /// <summary>Gets the colour of text on <see cref="Accent"/>.</summary>
    public Color OnAccent { get; private init; }

    /// <summary>Gets the colour behind selected text on <see cref="Page"/>.</summary>
    public Color Selection { get; private init; }

    private static Color Hex(int rgb) => Color.FromArgb(rgb | unchecked((int)0xFF000000));

    /// <summary>Gets the light colours.</summary>
    public static Palette Light { get; } = new()
    {
        Window = Hex(0xEEF1F1), Bar = Hex(0xF9FAFA), Desk = Hex(0xDFE4E5), Page = Hex(0xFFFFFF), Ink = Hex(0x000000), Text = Hex(0x1D2427), Muted = Hex(0x56646A),
        Line = Hex(0xD0D7D9), Mark = Hex(0x9AA6AA), Edge = Hex(0x7F8B90), Hover = Hex(0xE3E8E9), Field = Hex(0xFFFFFF),
        Accent = Hex(0x0B6674), AccentSoft = Hex(0xCFE6E9), OnAccent = Hex(0xFFFFFF), Selection = Hex(0xB9DDE2),
    };

    /// <summary>Gets the dark colours.</summary>
    public static Palette Night { get; } = new()
    {
        Dark = true,
        Window = Hex(0x171B1D), Bar = Hex(0x202528), Desk = Hex(0x121516), Page = Hex(0x262C2F), Ink = Hex(0xE4E9EA), Text = Hex(0xE4E9EA), Muted = Hex(0x9DABB0),
        Line = Hex(0x394246), Mark = Hex(0x5D6A6F), Edge = Hex(0x76848A), Hover = Hex(0x343C40), Field = Hex(0x181C1E),
        Accent = Hex(0x62C6D3), AccentSoft = Hex(0x1F4950), OnAccent = Hex(0x0B2529), Selection = Hex(0x2C6570),
    };

    /// <summary>Gets the colours of the parts of the blue screen around the page.</summary>
    public static Palette Blue { get; } = new()
    {
        Dark = true,
        Window = Hex(0x0000A8), Bar = Hex(0x0000A8), Desk = Hex(0x0000A8), Page = Hex(0x0000A8), Ink = Hex(0xFFFFFF), Text = Hex(0xFFFFFF), Muted = Hex(0xB8C4FF),
        Line = Hex(0x5C6CE0), Mark = Hex(0x8C98F0), Edge = Hex(0x8C98F0), Hover = Hex(0x1C28C0), Field = Hex(0x000080),
        Accent = Hex(0x7FE8F0), AccentSoft = Hex(0x005C78), OnAccent = Hex(0x000060), Selection = Hex(0x008090),
    };

    /// <summary>Gets the colours a document is shown in.</summary>
    /// <param name="darkPage">Whether the page takes the dark colours too. Otherwise it stays paper: black on white.</param>
    public ViewColors View(bool darkPage)
        => Dark && !darkPage
            ? ViewColors.Paper with { Desk = Desk, Frame = Light.Accent }
            : new ViewColors(Page, Ink, Selection, Desk) { Frame = Accent };
}
