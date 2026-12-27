using System.Globalization;

namespace Majorsilence.WP.Document;

/// <summary>How the text after a tab stands to its stop. The values are WordPerfect's.</summary>
public enum TabKind
{
    /// <summary>The text starts at the stop.</summary>
    Left = 0,

    /// <summary>The text is centred on the stop.</summary>
    Center = 1,

    /// <summary>The text ends at the stop.</summary>
    Right = 2,

    /// <summary>The first full stop of the text is at the stop; text without one ends there.</summary>
    DecimalPoint = 3,
}

/// <summary>A tab stop: where it is, in inches from the left margin, and its kind. A number is a left stop.</summary>
public readonly record struct TabStop(double At, TabKind Kind = TabKind.Left) : IComparable<TabStop>
{
    /// <summary>A left stop at a number of inches.</summary>
    public static implicit operator TabStop(double at) => new(at);

    /// <summary>Orders stops by their position.</summary>
    public int CompareTo(TabStop other) => At.CompareTo(other.At);

    /// <summary>The position followed by C, R or D for a stop that is not a left one.</summary>
    public override string ToString() => ToString("0.###");

    /// <summary>As <see cref="ToString()"/> with a number format of the caller's.</summary>
    public string ToString(string format) => At.ToString(format, CultureInfo.InvariantCulture) + Kind switch
    {
        TabKind.Center => "C",
        TabKind.Right => "R",
        TabKind.DecimalPoint => "D",
        _ => "",
    };

    /// <summary>Reads a stop written as <see cref="ToString()"/> writes it.</summary>
    public static bool TryParse(string text, out TabStop stop)
    {
        stop = default;
        if (string.IsNullOrEmpty(text)) return false;
        var kind = char.ToUpperInvariant(text[^1]) switch { 'C' => TabKind.Center, 'R' => TabKind.Right, 'D' => TabKind.DecimalPoint, 'L' => TabKind.Left, _ => (TabKind?)null };
        var number = kind is null ? text : text[..^1];
        if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var at) || !double.IsFinite(at)) return false;
        stop = new TabStop(at, kind ?? TabKind.Left);
        return true;
    }

    /// <summary>Less than, by position.</summary>
    public static bool operator <(TabStop a, TabStop b) => a.At < b.At;

    /// <summary>More than, by position.</summary>
    public static bool operator >(TabStop a, TabStop b) => a.At > b.At;

    /// <summary>No further than, by position.</summary>
    public static bool operator <=(TabStop a, TabStop b) => a.At <= b.At;

    /// <summary>No nearer than, by position.</summary>
    public static bool operator >=(TabStop a, TabStop b) => a.At >= b.At;
}
