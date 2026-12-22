namespace Majorsilence.WP.Layout;

/// <summary>A font as layout sees it. Sizes are in points.</summary>
public readonly record struct FontSpec(string Name, double Size, bool Bold, bool Italic);

/// <summary>Measures text. Layout works in points (1/72 inch), so a measurer must answer in points for the font size given.</summary>
public interface ITextMeasurer
{
    /// <summary>Gets the advance width of the text in points.</summary>
    double Width(string text, in FontSpec font);

    /// <summary>Gets the distance from the baseline up to the top of a line, and down to its bottom, in points.</summary>
    (double Ascent, double Descent) Metrics(in FontSpec font);
}

/// <summary>A measurer with fixed-width characters, for tests: every character is 0.5 em wide, ascent 0.845 em and descent 0.305 em (a line of 1.15 em).</summary>
public sealed class FixedWidthMeasurer : ITextMeasurer
{
    /// <inheritdoc />
    public double Width(string text, in FontSpec font) => text.Length * font.Size * 0.5;

    /// <inheritdoc />
    public (double Ascent, double Descent) Metrics(in FontSpec font) => (font.Size * 0.845, font.Size * 0.305);
}
