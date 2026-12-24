using System.Drawing;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Layout;

namespace Majorsilence.WP.Controls;

/// <summary>Draws a text box: its border and its wrapped text.</summary>
internal static class TextBoxPainter
{
    public static void Draw(Graphics g, Atom box, double x, double y, double scale, Color ink)
    {
        using (var pen = new Pen(ink, 1)) g.DrawRectangle(pen, (float)x, (float)y, (float)(box.BoxWidth * scale), (float)(box.PictureHeight * scale));
        using var brush = new SolidBrush(ink);
        for (var k = 0; k < box.BoxLines!.Count; k++)
            ExactText.Draw(g, box.BoxLines[k], box.Font.Name, FontStyle.Regular, box.Font.Size * scale, brush, x + Atom.BoxPad * scale, y + (Atom.BoxPad + k * box.Font.Size * 1.2 + box.Font.Size) * scale);
    }
}
