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

    public static void Draw(Graphics g, string text, string family, FontStyle style, double size, Brush brush, double x, double baseline)
    {
        Font? font;
        lock (Fonts)
        {
            if (!Fonts.TryGetValue((family, style), out font))
                Fonts[(family, style)] = font = new Font(family, Reference, style, GraphicsUnit.Pixel);
        }

        var saved = g.Save();
        g.TranslateTransform((float)x, (float)baseline);
        g.ScaleTransform((float)(size / Reference), (float)(size / Reference));
        g.DrawRun(text, font, brush, 0, 0);
        g.Restore(saved);
    }
}
