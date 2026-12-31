using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Layout;

namespace Majorsilence.WP.Controls;

/// <summary>
/// Measures text with Majorsilence.Forms. Layout works in points and must not change with zoom, so text is measured at a
/// large reference size and scaled down: the font engine keeps whole pixel sizes, which would make widths jump at small sizes.
/// </summary>
public sealed class FormsTextMeasurer : ITextMeasurer, IDisposable
{
    private const float Reference = 200f;   // pixels per em used for measuring
    private readonly Bitmap bitmap = new(1, 1);
    private readonly Graphics graphics;
    private readonly Dictionary<(string, bool, bool), Majorsilence.Forms.Drawing.Font> fonts = [];
    private readonly Dictionary<(string, bool, bool, string), double> widths = [];

    /// <summary>Creates a measurer.</summary>
    public FormsTextMeasurer() => graphics = Graphics.FromImage(bitmap);

    private Majorsilence.Forms.Drawing.Font FontFor(in FontSpec spec)
    {
        var key = (spec.Name, spec.Bold, spec.Italic);
        if (!fonts.TryGetValue(key, out var f))
        {
            var (name, bold, italic) = FontSubstitutes.Resolve(spec.Name, spec.Bold, spec.Italic);
            var style = (bold ? FontStyle.Bold : FontStyle.Regular) | (italic ? FontStyle.Italic : FontStyle.Regular);
            fonts[key] = f = new Majorsilence.Forms.Drawing.Font(name, Reference, style, GraphicsUnit.Pixel);
        }

        return f;
    }

    /// <inheritdoc />
    public double Width(string text, in FontSpec font)
    {
        if (text.Length == 0) return 0;
        var key = (font.Name, font.Bold, font.Italic, text);
        if (!widths.TryGetValue(key, out var w))
        {
            if (widths.Count > 50_000) widths.Clear();
            widths[key] = w = graphics.MeasureRunWidth(text, FontFor(font)) / Reference;   // in ems
        }

        return w * font.Size;
    }

    /// <inheritdoc />
    public (double Ascent, double Descent) Metrics(in FontSpec font)
    {
        var f = FontFor(font);
        var (a, d) = graphics.MeasureRunMetrics(f);
        d = Math.Max(d, f.GetHeight() - a);   // the line gap goes below
        return (a / Reference * font.Size, d / Reference * font.Size);
    }

    /// <summary>Releases the measuring surface.</summary>
    public void Dispose()
    {
        graphics.Dispose();
        bitmap.Dispose();
        foreach (var f in fonts.Values) f.Dispose();
    }
}
