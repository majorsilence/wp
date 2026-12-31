using System.Runtime.CompilerServices;
using Majorsilence.Forms.Drawing;

namespace Majorsilence.WP.Controls;

/// <summary>
/// Draws words exactly as wide as layout measured them. At small sizes the font engine rounds each letter to whole pixels,
/// so a word drawn directly can run into the next; drawing at the measuring size and scaling down keeps the widths.
/// </summary>
internal static class ExactText
{
    private const float Reference = 200f;   // the size FormsTextMeasurer measures at
    private static readonly Dictionary<(string, FontStyle), Font> Fonts = [];

    private const string Sample = "HHHHHHHH";
    private static readonly ConditionalWeakTable<Graphics, StrongBox<float>> Ratios = [];
    private static readonly Lazy<float> SampleWidth = new(() =>
    {
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        using var font = new Font("Arial", Reference, FontStyle.Regular, GraphicsUnit.Pixel);
        return g.MeasureRunWidth(Sample, font);
    });

    /// <summary>
    /// Gets how much larger a surface makes a font sized in pixels than the size asked for. A printed page has 100 units to the
    /// inch, and the framework makes such a font 100/96 larger there, while everything else is placed at its true size.
    /// </summary>
    public static float Ratio(Graphics g) => Ratios.GetValue(g, static surface =>
    {
        using var font = new Font("Arial", Reference, FontStyle.Regular, GraphicsUnit.Pixel);
        var width = surface.MeasureRunWidth(Sample, font);
        return new StrongBox<float>(width > 0 && SampleWidth.Value > 0 ? width / SampleWidth.Value : 1);
    }).Value;

    /// <summary>Makes a font that comes out at a size in the units of a surface.</summary>
    public static Font FontFor(Graphics g, string family, double size) => new(FontSubstitutes.Resolve(family, false, false).Name, (float)(size / Ratio(g)), FontStyle.Regular, GraphicsUnit.Pixel);

    public static void Draw(Graphics g, string text, string family, FontStyle style, double size, Brush brush, double x, double baseline)
    {
        Font? font;
        lock (Fonts)
        {
            if (!Fonts.TryGetValue((family, style), out font))
            {
                var (name, bold, italic) = FontSubstitutes.Resolve(family, (style & FontStyle.Bold) != 0, (style & FontStyle.Italic) != 0);
                var resolved = style | (bold ? FontStyle.Bold : FontStyle.Regular) | (italic ? FontStyle.Italic : FontStyle.Regular);
                Fonts[(family, style)] = font = new Font(name, Reference, resolved, GraphicsUnit.Pixel);
            }
        }

        var saved = g.Save();
        g.TranslateTransform((float)x, (float)baseline);
        var ratio = Reference * Ratio(g);
        g.ScaleTransform((float)(size / ratio), (float)(size / ratio));
        g.DrawRun(text, font, brush, 0, 0);
        g.Restore(saved);
    }
}
