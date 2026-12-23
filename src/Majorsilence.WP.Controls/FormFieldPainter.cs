using System.Drawing;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;

namespace Majorsilence.WP.Controls;

/// <summary>Where a form field is on a page, in points from the top-left corner.</summary>
/// <param name="Page">The page, from 0.</param>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Box">The field.</param>
/// <param name="Color">The colour of its text (0xRRGGBB).</param>
public sealed record PlacedFormField(int Page, double X, double Y, FormFieldBox Box, int Color);

/// <summary>Draws form fields.</summary>
public static class FormFieldPainter
{
    /// <summary>Draws a form field that has been laid out.</summary>
    /// <param name="g">Where to draw.</param>
    /// <param name="box">The field.</param>
    /// <param name="x">Its left edge.</param>
    /// <param name="baseline">The baseline of the text around it.</param>
    /// <param name="scale">Units per point.</param>
    /// <param name="color">The colour.</param>
    /// <param name="filled">Whether to draw what is in it, or only its outline.</param>
    public static void Draw(Graphics g, FormFieldBox box, double x, double baseline, double scale, Color color, bool filled = true)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(box);
        var top = baseline - box.Ascent * scale;
        using var pen = new Pen(color, (float)Math.Max(0.75 * scale, 0.75));
        g.DrawRectangle(pen, (float)x, (float)top, (float)(box.Width * scale), (float)((box.Ascent + box.Descent) * scale));
        if (!filled) return;
        if (box.Field.IsChecked)
            foreach (var (from, to) in box.CheckMark)
                g.DrawLine(pen, (float)(x + from.X * scale), (float)(top + from.Y * scale), (float)(x + to.X * scale), (float)(top + to.Y * scale));
        using var brush = new SolidBrush(color);
        for (var n = 0; n < box.Lines.Count; n++)
            ExactText.Draw(g, box.Lines[n], FormFieldBox.FontName, FontStyle.Regular, box.FontSize * scale, brush, x + FormFieldBox.Pad * scale, top + box.Baseline(n) * scale);
    }

    /// <summary>Gets where the form fields of a document are, in the order of the text.</summary>
    public static IReadOnlyList<PlacedFormField> Place(WpDocument document, DocumentLayout layout)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(layout);
        var found = new List<(int Start, PlacedFormField Field)>();
        for (var n = 0; n < layout.Pages.Count; n++)
            foreach (var line in layout.Pages[n].Lines)
                foreach (var a in line.Atoms)
                    if (a.Field is { } box)
                        found.Add((a.Start, new PlacedFormField(n, document.Page.Left * 72 + line.Left + a.X, document.Page.Top * 72 + line.Top + line.Baseline + a.BaselineShift - box.Ascent, box, a.State.Color)));
        return [.. found.OrderBy(f => f.Start).Select(f => f.Field)];
    }

    /// <summary>Draws a form field as a PNG picture at 300 dots per inch on white, for formats that cannot hold the field.</summary>
    public static EquationPicture? ToPicture(FormFieldData field, TextState state)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(state);
        using var measurer = new FormsTextMeasurer();
        var box = FormFieldBox.Create(field, state.EffectiveSize, 12 * 72, measurer);
        const double margin = 1;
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
        return new EquationPicture(new PictureData(stream.ToArray(), width, height), box.Descent + margin);
    }
}
