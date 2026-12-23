using System.Drawing;
using System.Runtime.CompilerServices;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.Forms.Drawing.Drawing2D;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;

namespace Majorsilence.WP.Controls;

/// <summary>Draws a <see cref="VectorDrawing"/> stretched over a rectangle, for the screen, printing and export.</summary>
public static class DrawingRenderer
{
    /// <summary>Draws the drawing into <paramref name="target"/>.</summary>
    public static void Draw(Graphics g, VectorDrawing drawing, RectangleF target)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(drawing);
        var sx = target.Width / (float)drawing.Width;
        var sy = target.Height / (float)drawing.Height;
        PointF Map(VectorPoint p) => new(target.X + (float)p.X * sx, target.Y + (float)p.Y * sy);

        var state = g.Save();
        try
        {
            g.SetClip(target, CombineMode.Intersect);
            foreach (var item in drawing.Items)
            {
                switch (item)
                {
                    case VectorShape shape:
                        DrawShape(g, shape, Map, sx);
                        break;
                    case VectorImage image:
                        var at = Map(new VectorPoint(image.X, image.Y));
                        using (var bitmap = Load(image.Bytes))
                            if (bitmap is not null) g.DrawImage(bitmap, new RectangleF(at.X, at.Y, (float)image.Width * sx, (float)image.Height * sy));
                        break;
                    case VectorText text:
                        var size = Math.Max(1f, (float)(text.Size / 72) * sy);
                        using (var font = new Font("Arial", size, FontStyle.Regular, GraphicsUnit.Pixel))
                        using (var brush = new SolidBrush(Color.FromArgb(text.Color)))
                        {
                            var origin = Map(new VectorPoint(text.X, text.Y));
                            g.DrawRun(text.Text, font, brush, origin.X, origin.Y);
                        }

                        break;
                }
            }
        }
        finally { g.Restore(state); }
    }

    /// <summary>
    /// Renders a picture that is a drawing as a PNG file at 200 dots per inch of its size on the page, for formats that
    /// cannot hold the drawing itself. Returns null for any other picture.
    /// </summary>
    public static byte[]? ToPng(PictureData picture)
    {
        ArgumentNullException.ThrowIfNull(picture);
        if (picture.Drawing is not { } drawing) return null;
        var width = Math.Clamp((int)(picture.Width / 72 * 200), 1, 4000);
        var height = Math.Clamp((int)(picture.Height / 72 * 200), 1, 4000);
        using var bitmap = new Bitmap(width, height);
        using (var g = Graphics.FromImage(bitmap)) Draw(g, drawing, new RectangleF(0, 0, width, height));
        using var stream = new MemoryStream();
        bitmap.Save(stream, Majorsilence.Forms.Drawing.Imaging.ImageFormat.Png);
        return stream.ToArray();
    }

    /// <summary>
    /// Draws any picture afresh as a PNG file, which holds its pixels and nothing else of the original file (no comments,
    /// thumbnail or drawing text). Returns null when it cannot be decoded.
    /// </summary>
    public static byte[]? ToPlainPng(PictureData picture)
    {
        ArgumentNullException.ThrowIfNull(picture);
        if (picture.Drawing is not null) return ToPng(picture);
        using var source = Load(picture.Bytes);
        if (source is null) return null;
        using var bitmap = new Bitmap(source.Width, source.Height);
        using (var g = Graphics.FromImage(bitmap)) g.DrawImage(source, new RectangleF(0, 0, source.Width, source.Height));
        using var stream = new MemoryStream();
        bitmap.Save(stream, Majorsilence.Forms.Drawing.Imaging.ImageFormat.Png);
        return stream.ToArray();
    }

    // Larger pictures are scaled down: the .wpd writer stores pixels uncompressed.
    private const int LargestRaster = 1600;

    // Autosave writes the whole document again and again; a picture's pixels are worked out once.
    private static readonly ConditionalWeakTable<byte[], RasterImage> Rasters = [];

    /// <summary>
    /// Decodes a PNG, JPEG, GIF or BMP picture to pixels for the WordPerfect writer, over white where it is transparent.
    /// Returns null when it cannot be decoded.
    /// </summary>
    public static RasterImage? ToRaster(PictureData picture)
    {
        ArgumentNullException.ThrowIfNull(picture);
        if (Rasters.TryGetValue(picture.Bytes, out var done)) return done;
        using var source = Load(picture.Bytes);
        if (source is null || PictureData.FromBytes(picture.Bytes, double.MaxValue) is null) return null;
        var scale = Math.Min(1.0, (double)LargestRaster / Math.Max(source.Width, source.Height));
        var width = Math.Max(1, (int)(source.Width * scale));
        var height = Math.Max(1, (int)(source.Height * scale));
        using var bitmap = new Bitmap(width, height);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            g.DrawImage(source, new RectangleF(0, 0, width, height));
        }

        var rgb = new byte[width * height * 3];
        var at = 0;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                rgb[at++] = pixel.R;
                rgb[at++] = pixel.G;
                rgb[at++] = pixel.B;
            }

        var raster = new RasterImage(width, height, rgb);
        Rasters.AddOrUpdate(picture.Bytes, raster);
        return raster;
    }

    private static Image? Load(byte[] bytes)
    {
        try
        {
            // Image.FromStream only decodes bitmaps; a Windows metafile (with the "placeable" header WPG keeps) is its own class.
            return bytes is [0xD7, 0xCD, 0xC6, 0x9A, ..]
                ? new Majorsilence.Forms.Drawing.Imaging.Metafile(new MemoryStream(bytes))
                : Image.FromStream(new MemoryStream(bytes));
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or NotSupportedException or IOException) { return null; }
    }

    private static void DrawShape(Graphics g, VectorShape shape, Func<VectorPoint, PointF> map, float scale)
    {
        using var path = new GraphicsPath(shape.EvenOdd ? FillMode.Alternate : FillMode.Winding);
        var at = new PointF();
        foreach (var step in shape.Path)
        {
            switch (step.Verb)
            {
                case PathVerb.Move:
                    path.StartFigure();
                    at = map(step.End);
                    break;
                case PathVerb.Line:
                    path.AddLine(at, at = map(step.End));
                    break;
                case PathVerb.Cubic:
                    path.AddBezier(at, map(step.Control1), map(step.Control2), at = map(step.End));
                    break;
                case PathVerb.Close:
                    path.CloseFigure();
                    break;
            }
        }

        if (shape.Fill is { } fill)
        {
            var bounds = path.GetBounds();
            if (shape.FillEnd is { } end && bounds is { Width: > 0, Height: > 0 })
            {
                using var gradient = new LinearGradientBrush(bounds, Color.FromArgb(fill), Color.FromArgb(end), (float)shape.GradientAngle + 90);
                g.FillPath(gradient, path);
            }
            else
            {
                using var solid = new SolidBrush(Color.FromArgb(fill));
                g.FillPath(solid, path);
            }
        }

        if (shape.Stroke is { } stroke)
        {
            using var pen = new Pen(Color.FromArgb(stroke), Math.Max(1f, (float)shape.StrokeWidth * scale));
            if (shape.Dashed) pen.DashStyle = DashStyle.Dash;
            g.DrawPath(pen, path);
        }
    }
}
