namespace Majorsilence.WP.Document;

/// <summary>Outline numbering: I. A. 1. a. (1) for levels 1 to 5, counted per level and restarting under a higher level.</summary>
public sealed class Outline
{
    /// <summary>The deepest level.</summary>
    public const int MaxLevel = 5;

    private readonly int[] counters = new int[MaxLevel + 1];

    /// <summary>Counts a paragraph at the level and returns its label (the level is limited to 1 to 5).</summary>
    public string Next(int level)
    {
        level = Math.Clamp(level, 1, MaxLevel);
        counters[level]++;
        for (var deeper = level + 1; deeper <= MaxLevel; deeper++) counters[deeper] = 0;
        return Label(level, counters[level]);
    }

    /// <summary>Gets the label of the nth item at a level.</summary>
    public static string Label(int level, int n) => Math.Clamp(level, 1, MaxLevel) switch
    {
        1 => Roman(n).ToUpperInvariant() + ".",
        2 => Letters(n).ToUpperInvariant() + ".",
        3 => n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".",
        4 => Letters(n) + ".",
        _ => "(" + n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")",
    };

    private static string Letters(int n)
    {
        var sb = new System.Text.StringBuilder();
        while (n > 0) { n--; sb.Insert(0, (char)('a' + n % 26)); n /= 26; }
        return sb.ToString();
    }

    private static string Roman(int n)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (value, symbol) in new[] { (1000, "m"), (900, "cm"), (500, "d"), (400, "cd"), (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i") })
            while (n >= value) { sb.Append(symbol); n -= value; }
        return sb.ToString();
    }
}
