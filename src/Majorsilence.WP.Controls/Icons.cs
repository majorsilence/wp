using System.Drawing;
using System.Globalization;
using Majorsilence.Forms.Drawing;
using Majorsilence.Forms.Drawing.Drawing2D;
using Color = System.Drawing.Color;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>The program's own line icons, drawn as paths so that they are sharp at any size and take the colour they are given.</summary>
public static class Icons
{
    // Shapes on a grid of 20 by 20, separated by semicolons: l is a line through points, r a rectangle, e an ellipse (x, y,
    // width, height), f a filled rectangle, and t a letter in a style.
    private static readonly Dictionary<string, string> Shapes = new(StringComparer.Ordinal)
    {
        ["save"] = "l 3 3 14 3 17 6 17 17 3 17 3 3;l 6 3 6 8 13 8 13 3;r 6 11 8 6",
        ["undo"] = "l 7 4 3 8 7 12;l 3 8 12 8 15 9 17 12 16 15 13 17 9 17",
        ["redo"] = "l 13 4 17 8 13 12;l 17 8 8 8 5 9 3 12 4 15 7 17 11 17",
        ["bold"] = "t Bold B",
        ["italic"] = "t Italic I",
        ["underline"] = "t Underline U",
        ["left"] = "l 3 4 17 4;l 3 8 11 8;l 3 12 17 12;l 3 16 11 16",
        ["center"] = "l 3 4 17 4;l 6 8 14 8;l 3 12 17 12;l 6 16 14 16",
        ["right"] = "l 3 4 17 4;l 9 8 17 8;l 3 12 17 12;l 9 16 17 16",
        ["full"] = "l 3 4 17 4;l 3 8 17 8;l 3 12 17 12;l 3 16 17 16",
        ["bullets"] = "f 2 3 3 3;f 2 8.5 3 3;f 2 14 3 3;l 8 4.5 17 4.5;l 8 10 17 10;l 8 15.5 17 15.5",
        ["numbers"] = "l 2 3 3.5 2 3.5 7;l 2 12 5 12 2 17 5 17;l 8 4.5 17 4.5;l 8 10 17 10;l 8 15.5 17 15.5",
        ["spacing"] = "l 8 4 17 4;l 8 10 17 10;l 8 16 17 16;l 2 6 4 3 6 6;l 4 3 4 17;l 2 14 4 17 6 14",
        ["codes"] = "l 7 5 2.5 10 7 15;l 13 5 17.5 10 13 15;l 11.5 3.5 8.5 16.5",
        ["find"] = "e 3 3 10 10;l 11.5 11.5 17 17",
        ["file"] = "l 5 3 12 3 15 6 15 17 5 17 5 3;l 12 3 12 6 15 6",
        ["styles"] = "l 3 16 7 4 11 16;l 4.5 12 9.5 12;l 13 10 17 10;l 13 13 17 13;l 13 16 17 16",
        ["symbols"] = "l 5 16 8 16 6 12 5 9 6 5 10 3.5 14 5 15 9 14 12 12 16 15 16",
        ["props"] = "l 3 5 17 5;l 3 10 17 10;l 3 15 17 15;f 6 3 4 4;f 11 8 4 4;f 5 13 4 4",
        ["rowadd"] = "r 3 3 14 7;l 10 3 10 10;l 10 13 10 19;l 7 16 13 16",
        ["join"] = "r 3 5 14 10;l 6 10 9 10;l 14 10 11 10;l 8 8.5 9.5 10 8 11.5;l 12 8.5 10.5 10 12 11.5",
        ["split"] = "r 3 5 14 10;l 10 5 10 15",
        ["table"] = "r 3 4 14 13;l 3 8.5 17 8.5;l 3 12.5 17 12.5;l 10 4 10 17",
        ["fill"] = "l 10 3 16 10 10 17 4 10 10 3",
        ["sum"] = "l 15 4 5 4 11 10 5 16 15 16",
        ["trash"] = "l 4 6 16 6;l 8 6 8 3 12 3 12 6;l 5.5 6 6.5 17 13.5 17 14.5 6",
        ["edit"] = "l 4 16 5 12 13 4 16 7 8 15 4 16",
        ["alone"] = "r 6 6 8 6;l 3 3 17 3;l 3 16 17 16",
        ["wrap"] = "r 3 5 7 7;l 12 5 17 5;l 12 8.5 17 8.5;l 12 12 17 12;l 3 16 17 16",
        ["bleft"] = "r 3 6 7 7;l 3 3 17 3;l 3 16 17 16",
        ["bcenter"] = "r 6.5 6 7 7;l 3 3 17 3;l 3 16 17 16",
        ["bright"] = "r 10 6 7 7;l 3 3 17 3;l 3 16 17 16",
        ["review"] = "l 2 13 5 4 6 4 9 13;l 3.2 10 7.8 10;l 9 14 12 17 18 8",
        ["more"] = "f 3 8.5 3 3;f 8.5 8.5 3 3;f 14 8.5 3 3",
        ["minus"] = "l 3 10 17 10",
        ["close"] = "l 4 4 16 16;l 16 4 4 16",
        ["draft"] = "l 4 4 16 4;l 4 8 16 8;l 4 12 16 12;l 4 16 11 16",
        ["page"] = "r 5 3 10 14",
        ["two"] = "r 2 5 7 10;r 11 5 7 10",
        ["plus"] = "l 10 3 10 17;l 3 10 17 10",
    };

    /// <summary>Gets the names of the icons.</summary>
    public static IReadOnlyCollection<string> Names => Shapes.Keys;

    /// <summary>Draws an icon in a square with its top left corner at a point.</summary>
    public static void Draw(Graphics g, string name, float x, float y, float size, Color color)
    {
        var scale = size / 20;
        using var pen = new Pen(color, 1.5f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(color);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (var shape in Shapes[name].Split(';'))
        {
            var words = shape.Split(' ');
            if (words[0] == "t")
            {
                using var font = new Font("Noto Sans", size * 0.86f, Enum.Parse<FontStyle>(words[1]), GraphicsUnit.Pixel);
                g.DrawRun(words[2], font, brush, x + (size - g.MeasureRunWidth(words[2], font)) / 2, y + size * 0.82f);
                continue;
            }

            var v = words.Skip(1).Select(w => float.Parse(w, CultureInfo.InvariantCulture) * scale).ToArray();
            switch (words[0])
            {
                case "l":
                    using (var path = new GraphicsPath())
                    {
                        path.AddLines([.. Enumerable.Range(0, v.Length / 2).Select(i => new PointF(x + v[2 * i], y + v[2 * i + 1]))]);
                        g.DrawPath(pen, path);
                    }

                    break;
                case "r": g.DrawRoundedRectangle(pen, x + v[0], y + v[1], v[2], v[3], scale); break;
                case "e": g.DrawEllipse(pen, x + v[0], y + v[1], v[2], v[3]); break;
                default: g.FillRoundedRectangle(brush, x + v[0], y + v[1], v[2], v[3], scale); break;
            }
        }
    }
}
