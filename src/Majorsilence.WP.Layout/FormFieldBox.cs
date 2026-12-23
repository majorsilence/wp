using Majorsilence.WP.Document;

namespace Majorsilence.WP.Layout;

/// <summary>A form field laid out: a box in the line of text. Sizes are in points.</summary>
/// <param name="Field">The field.</param>
/// <param name="Width">The width.</param>
/// <param name="Ascent">How far it reaches above the baseline.</param>
/// <param name="Descent">How far it reaches below the baseline.</param>
/// <param name="FontSize">The size of the text in it.</param>
/// <param name="Lines">The text in it that fits, in lines.</param>
public sealed record FormFieldBox(FormFieldData Field, double Width, double Ascent, double Descent, double FontSize, IReadOnlyList<string> Lines)
{
    /// <summary>The space between the edge and the text.</summary>
    public const double Pad = 2;

    /// <summary>The font of the text in a field, which has the measures of the one every PDF program has.</summary>
    public const string FontName = "Arial";

    /// <summary>Gets the distance between lines.</summary>
    public double LineHeight => FontSize * 1.2;

    /// <summary>Gets how far the baseline of a line of the text is below the top.</summary>
    public double Baseline(int line) => Pad + line * LineHeight + 0.95 * FontSize;

    /// <summary>Gets the ends of the two strokes of a check mark, from the top-left corner.</summary>
    public ((double X, double Y) From, (double X, double Y) To)[] CheckMark
    {
        get
        {
            var (near, far) = (0.22 * Width, 0.78 * Width);
            return [((near, near), (far, far)), ((near, far), (far, near))];
        }
    }

    /// <summary>Lays out a field.</summary>
    /// <param name="field">The field.</param>
    /// <param name="fontSize">The size of the text around it.</param>
    /// <param name="room">The most width it can have.</param>
    /// <param name="measurer">Measures its text.</param>
    public static FormFieldBox Create(FormFieldData field, double fontSize, double room, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(measurer);
        if (field.Kind == FormFieldKind.CheckBox) return new FormFieldBox(field, fontSize, 0.85 * fontSize, 0.15 * fontSize, fontSize, []);
        var width = Math.Clamp(field.Width * 72, 18, Math.Max(18, room));
        var count = Math.Max(1, field.Lines);
        var height = count * fontSize * 1.2 + 2 * Pad;
        var descent = 0.25 * fontSize + Pad;
        var font = new FontSpec(FontName, fontSize, false, false);
        return new FormFieldBox(field, width, height - descent, descent, fontSize, Fit(field.Value, width - 2 * Pad, count, text => measurer.Width(text, font)));
    }

    private static List<string> Fit(string text, double width, int count, Func<string, double> measure)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Split('\n'))
        {
            var rest = paragraph;
            do
            {
                if (lines.Count == count) return lines;
                // The most characters that fit.
                var (low, high) = (0, rest.Length);
                while (low < high)
                {
                    var middle = (low + high + 1) / 2;
                    if (measure(rest[..middle]) <= width) low = middle;
                    else high = middle - 1;
                }

                if (low < rest.Length)
                {
                    var space = count > 1 && low > 0 ? rest.LastIndexOf(' ', low) : -1;
                    if (space > 0) low = space;
                    if (low > 0 && char.IsHighSurrogate(rest[low - 1])) low--;
                }

                if (low == 0 && rest.Length > 0) return lines;
                lines.Add(rest[..low]);
                rest = rest[low..].TrimStart(' ');
            }
            while (rest.Length > 0);
        }

        return lines;
    }
}
