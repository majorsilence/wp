using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using Majorsilence.Forms.Drawing;
using Majorsilence.Forms.Drawing.Drawing2D;
using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;

namespace Majorsilence.WP.Controls;

/// <summary>Draws equations.</summary>
public static class EquationPainter
{
    private static readonly ConditionalWeakTable<EquationData, Tuple<string, EquationPicture>> Pictures = [];

    /// <summary>Draws an equation that has been laid out.</summary>
    /// <param name="g">Where to draw.</param>
    /// <param name="box">The equation.</param>
    /// <param name="x">Its left edge.</param>
    /// <param name="baseline">Its baseline.</param>
    /// <param name="scale">Units per point.</param>
    /// <param name="color">The colour.</param>
    public static void Draw(Graphics g, EquationBox box, double x, double baseline, double scale, Color color)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(box);
        using var brush = new SolidBrush(color);
        foreach (var t in box.Texts)
            ExactText.Draw(g, t.Text, t.Font.Name, (t.Font.Bold ? FontStyle.Bold : FontStyle.Regular) | (t.Font.Italic ? FontStyle.Italic : FontStyle.Regular), t.Font.Size * scale, brush, x + t.X * scale, baseline + t.Y * scale);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (var s in box.Strokes)
        {
            using var pen = new Pen(color, (float)Math.Max(s.Thickness * scale, 0.4)) { LineJoin = LineJoin.Round };
            g.DrawLines(pen, s.Points.Select(p => new PointF((float)(x + p.X * scale), (float)(baseline + p.Y * scale))).ToArray());
        }

        g.SmoothingMode = smoothing;
    }

    /// <summary>Draws an equation as a PNG picture at 300 dots per inch on white, for formats that cannot hold the equation.</summary>
    public static EquationPicture? ToPicture(EquationData equation, TextState state)
    {
        ArgumentNullException.ThrowIfNull(equation);
        ArgumentNullException.ThrowIfNull(state);
        // Autosave asks for the same ones again and again.
        var key = string.Create(CultureInfo.InvariantCulture, $"{state.FontName}|{state.EffectiveSize}|{state.Has(Attr.Bold)}|{state.Color}");
        if (Pictures.TryGetValue(equation, out var done) && done.Item1 == key) return done.Item2;
        using var measurer = new FormsTextMeasurer();
        var box = EquationLayout.Create(equation, new FontSpec(state.FontName, state.EffectiveSize, state.Has(Attr.Bold), false), measurer);
        if (box.Width <= 0) return null;
        const double margin = 1;   // a point on every side, for ink that leans out
        var (width, height) = (box.Width + 2 * margin, box.Ascent + box.Descent + 2 * margin);
        var scale = Math.Min(300 / 72.0, 4000 / Math.Max(width, height));
        using var bitmap = new Bitmap(Math.Max(1, (int)Math.Ceiling(width * scale)), Math.Max(1, (int)Math.Ceiling(height * scale)));
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            Draw(g, box, margin * scale, (margin + box.Ascent) * scale, scale, Color.FromArgb(state.Color | unchecked((int)0xFF000000)));
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, Majorsilence.Forms.Drawing.Imaging.ImageFormat.Png);
        var picture = new EquationPicture(new PictureData(stream.ToArray(), width, height), box.Descent + margin);
        Pictures.AddOrUpdate(equation, Tuple.Create(key, picture));
        return picture;
    }
}
