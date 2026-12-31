using Majorsilence.Forms.Drawing;

namespace Majorsilence.WP.Controls;

/// <summary>
/// The font to show for a font name that this machine does not have. WordPerfect files name printer and Windows fonts
/// such as "CG Times", "Courier 10cpi" or "Arial  (TT)"; showing them in an unrelated font moves line and page breaks.
/// The document keeps its own names.
/// </summary>
public static class FontSubstitutes
{
    private static readonly Lazy<HashSet<string>> Installed = new(() => new(FontFamily.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase));

    // The start of a name, and the families that have its widths or look, the best first.
    private static readonly (string Start, string[] Families)[] Known =
    [
        ("times", ["Times New Roman", "Liberation Serif", "Nimbus Roman"]),
        ("cg times", ["Times New Roman", "Liberation Serif", "Nimbus Roman"]),
        ("tmsrmn", ["Times New Roman", "Liberation Serif", "Nimbus Roman"]),
        ("dutch", ["Times New Roman", "Liberation Serif", "Nimbus Roman"]),
        ("roman", ["Times New Roman", "Liberation Serif", "Nimbus Roman"]),
        ("helvetica narrow", ["Arial Narrow", "Liberation Sans Narrow", "Nimbus Sans Narrow", "Arial"]),
        ("arial", ["Arial", "Liberation Sans", "Nimbus Sans"]),
        ("helv", ["Arial", "Liberation Sans", "Nimbus Sans"]),
        ("univers", ["Arial", "Liberation Sans", "Nimbus Sans"]),
        ("cg omega", ["Arial", "Liberation Sans", "Nimbus Sans"]),
        ("swiss", ["Arial", "Liberation Sans", "Nimbus Sans"]),
        ("courier", ["Courier New", "Liberation Mono", "Nimbus Mono PS"]),
        ("prestige", ["Courier New", "Liberation Mono", "Nimbus Mono PS"]),
        ("lineprinter", ["Courier New", "Liberation Mono", "Nimbus Mono PS"]),
        ("line printer", ["Courier New", "Liberation Mono", "Nimbus Mono PS"]),
        ("letter gothic", ["Courier New", "Liberation Mono", "Nimbus Mono PS"]),
        ("new century schoolbook", ["Century Schoolbook", "C059", "TeX Gyre Schola", "Times New Roman"]),
        ("palatino", ["Palatino Linotype", "P052", "TeX Gyre Pagella", "Times New Roman"]),
        ("book antiqua", ["Book Antiqua", "P052", "TeX Gyre Pagella", "Times New Roman"]),
    ];

    /// <summary>Gets the family and style to make a font with.</summary>
    public static (string Name, bool Bold, bool Italic) Resolve(string name, bool bold, bool italic) => Resolve(name, bold, italic, Installed.Value.Contains);

    internal static (string Name, bool Bold, bool Italic) Resolve(string name, bool bold, bool italic, Func<string, bool> installed)
    {
        if (installed(name)) return (name, bold, italic);

        // What printers added to names: "(TT)", "(W1)", "10cpi", "12pt"; and the style, which is often part of the name.
        var words = new List<string>();
        var depth = 0;
        foreach (var word in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (word.StartsWith('(')) depth++;
            var bare = word.Trim('(', ')');
            if (bare.Equals("Bold", StringComparison.OrdinalIgnoreCase)) bold = true;
            else if (bare.Equals("Italic", StringComparison.OrdinalIgnoreCase) || bare.Equals("Oblique", StringComparison.OrdinalIgnoreCase)) italic = true;
            else if (depth == 0 && !IsPitch(word)) words.Add(word);
            if (word.EndsWith(')') && depth > 0) depth--;
        }

        var family = string.Join(' ', words);
        if (installed(family)) return (family, bold, italic);
        foreach (var (start, families) in Known)
        {
            if (!family.StartsWith(start, StringComparison.OrdinalIgnoreCase)) continue;
            return (families.FirstOrDefault(installed) ?? name, bold, italic);
        }

        return (name, bold, italic);
    }

    private static bool IsPitch(string word) =>
        word.Length > 2 && char.IsAsciiDigit(word[0]) && (word.EndsWith("cpi", StringComparison.OrdinalIgnoreCase) || word.EndsWith("pt", StringComparison.OrdinalIgnoreCase));
}
