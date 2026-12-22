using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using Majorsilence.Wpg;

namespace Majorsilence.WP.Document;

/// <summary>One step of an outline: move to, line to or cubic curve to <paramref name="End"/>, or close.</summary>
public readonly record struct PathStep(PathVerb Verb, VectorPoint End = default, VectorPoint Control1 = default, VectorPoint Control2 = default);

/// <summary>What a <see cref="PathStep"/> does.</summary>
public enum PathVerb
{
    /// <summary>Starts a figure.</summary>
    Move,
    /// <summary>A straight line.</summary>
    Line,
    /// <summary>A cubic Bezier curve.</summary>
    Cubic,
    /// <summary>Closes the figure.</summary>
    Close,
}

/// <summary>A point in a drawing, in inches from its top left corner.</summary>
public readonly record struct VectorPoint(double X, double Y);

/// <summary>Something in a drawing.</summary>
public abstract record VectorItem;

/// <summary>A filled and/or outlined shape. Colours are 0xAARRGGBB; null means none.</summary>
/// <param name="Path">The outline.</param>
/// <param name="Fill">The fill colour, or the first colour of a gradient.</param>
/// <param name="FillEnd">The second colour of a gradient, or null for a plain fill.</param>
/// <param name="GradientAngle">The direction of the gradient, in degrees.</param>
/// <param name="Stroke">The line colour.</param>
/// <param name="StrokeWidth">The line width in inches (0 for the thinnest line).</param>
/// <param name="Dashed">Whether the line is dashed.</param>
/// <param name="EvenOdd">Whether overlapping areas alternate between filled and empty.</param>
public sealed record VectorShape(IReadOnlyList<PathStep> Path, int? Fill, int? FillEnd, double GradientAngle, int? Stroke,
    double StrokeWidth, bool Dashed, bool EvenOdd) : VectorItem;

/// <summary>A bitmap or Windows metafile placed in a drawing; <paramref name="Bytes"/> is the file.</summary>
public sealed record VectorImage(byte[] Bytes, double X, double Y, double Width, double Height) : VectorItem;

/// <summary>A line of text; (X, Y) is the left end of its baseline, <paramref name="Size"/> is in points.</summary>
public sealed record VectorText(string Text, double X, double Y, double Size, int Color) : VectorItem;

/// <summary>A picture made of shapes, read from a WordPerfect Graphics (WPG) file.</summary>
/// <param name="Width">The width in inches.</param>
/// <param name="Height">The height in inches.</param>
/// <param name="Items">What to draw, back to front.</param>
public sealed record VectorDrawing(double Width, double Height, IReadOnlyList<VectorItem> Items)
{
    /// <summary>
    /// Reads a WPG image, with or without its file header (a WordPerfect 5 document embeds WPG 1 records without one).
    /// Returns null when the bytes are not a WPG image that draws anything.
    /// </summary>
    public static VectorDrawing? FromWpg(byte[] bytes)
    {
        if (bytes.Length < 26) return null;
        var signed = bytes[0] == 0xFF && bytes[1] == 'W' && bytes[2] == 'P' && bytes[3] == 'C';
        var builder = new Builder();
        WpgDocument.Parse(new RvngMemoryInputStream(bytes), builder, signed ? WpgFileFormat.AutoDetect : WpgFileFormat.Wpg1);
        return builder.Items.Count > 0 && builder.Width is > 0 and < 1000 && builder.Height is > 0 and < 1000
            ? new VectorDrawing(builder.Width, builder.Height, builder.Items)
            : null;
    }

    private sealed class Builder : IRvngDrawingInterface
    {
        public readonly List<VectorItem> Items = [];
        public double Width, Height;

        private RvngPropertyList style = new();
        private VectorPoint textAt;
        private double textSize = 12;
        private int textColor = unchecked((int)0xFF000000);

        private static double Number(RvngPropertyList p, string name) => p[name]?.DoubleValue ?? 0;

        private static VectorPoint At(RvngPropertyList p, string x = "svg:x", string y = "svg:y") => new(Number(p, x), Number(p, y));

        private static int? Colour(string? value, double opacity)
            => value is { Length: 7 } && value[0] == '#'
               && int.TryParse(value.AsSpan(1), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var rgb)
                ? (int)((uint)Math.Clamp((int)Math.Round(opacity * 255), 0, 255) << 24) | rgb
                : null;

        public void StartPage(RvngPropertyList props)
        {
            Width = Number(props, "svg:width");
            Height = Number(props, "svg:height");
        }

        public void SetStyle(RvngPropertyList props) => style = props.Clone();

        private void Add(List<PathStep> path, bool closed)
        {
            if (path.Count < 2) return;
            var fillKind = style["draw:fill"]?.Str;
            int? fill = null, fillEnd = null;
            if (closed && fillKind == "gradient" && style.Child("svg:linearGradient") is { Count: >= 2 } stops)
            {
                fill = Colour(stops[0]["svg:stop-color"]?.Str, 1);
                fillEnd = Colour(stops[1]["svg:stop-color"]?.Str, 1);
            }
            else if (closed && fillKind is "solid" or "gradient")
                fill = Colour(style["draw:fill-color"]?.Str, style["draw:opacity"]?.DoubleValue ?? 1);

            var stroke = style["draw:stroke"]?.Str == "none" ? null
                : Colour(style["svg:stroke-color"]?.Str, style["svg:stroke-opacity"]?.DoubleValue ?? 1);
            if (fill is null && stroke is null) return;
            Items.Add(new VectorShape(path, fill, fillEnd, Number(style, "draw:angle"), stroke, Number(style, "svg:stroke-width"),
                style["draw:stroke"]?.Str == "dash", style["svg:fill-rule"]?.Str != "nonzero"));
        }

        private void Poly(RvngPropertyList props, bool closed)
        {
            if (props.Child("svg:points") is not { } points) return;
            var path = new List<PathStep>();
            for (var i = 0; i < points.Count; i++) path.Add(new PathStep(i == 0 ? PathVerb.Move : PathVerb.Line, At(points[i])));
            if (closed) path.Add(new PathStep(PathVerb.Close));
            Add(path, closed);
        }

        public void DrawPolyline(RvngPropertyList props) => Poly(props, false);

        public void DrawPolygon(RvngPropertyList props) => Poly(props, true);

        public void DrawRectangle(RvngPropertyList props)
        {
            var (x, y) = At(props);
            double w = Number(props, "svg:width"), h = Number(props, "svg:height");
            var rx = Math.Clamp(Number(props, "svg:rx"), 0, Math.Abs(w) / 2);
            var ry = Math.Clamp(Number(props, "svg:ry"), 0, Math.Abs(h) / 2);
            var path = new List<PathStep>();
            if (rx == 0 || ry == 0)
            {
                path.Add(new(PathVerb.Move, new(x, y)));
                path.Add(new(PathVerb.Line, new(x + w, y)));
                path.Add(new(PathVerb.Line, new(x + w, y + h)));
                path.Add(new(PathVerb.Line, new(x, y + h)));
            }
            else
            {
                // Each corner is a quarter of an ellipse.
                path.Add(new(PathVerb.Move, new(x + rx, y)));
                path.Add(new(PathVerb.Line, new(x + w - rx, y)));
                Arc(path, x + w - rx, y + ry, rx, ry, 0, -Math.PI / 2, Math.PI / 2);
                path.Add(new(PathVerb.Line, new(x + w, y + h - ry)));
                Arc(path, x + w - rx, y + h - ry, rx, ry, 0, 0, Math.PI / 2);
                path.Add(new(PathVerb.Line, new(x + rx, y + h)));
                Arc(path, x + rx, y + h - ry, rx, ry, 0, Math.PI / 2, Math.PI / 2);
                path.Add(new(PathVerb.Line, new(x, y + ry)));
                Arc(path, x + rx, y + ry, rx, ry, 0, Math.PI, Math.PI / 2);
            }

            path.Add(new PathStep(PathVerb.Close));
            Add(path, true);
        }

        public void DrawEllipse(RvngPropertyList props)
        {
            var (cx, cy) = At(props, "svg:cx", "svg:cy");
            double rx = Math.Abs(Number(props, "svg:rx")), ry = Math.Abs(Number(props, "svg:ry"));
            // librevenge's SVG output turns ellipses by minus the given angle.
            var turn = -Number(props, "librevenge:rotate") * Math.PI / 180;
            var path = new List<PathStep> { new(PathVerb.Move, new(cx + rx * Math.Cos(turn), cy + rx * Math.Sin(turn))) };
            Arc(path, cx, cy, rx, ry, turn, 0, 2 * Math.PI);
            path.Add(new PathStep(PathVerb.Close));
            Add(path, true);
        }

        // Part of an ellipse, from angle "start" through "sweep" radians, as cubic curves of at most a quarter turn.
        private static void Arc(List<PathStep> path, double cx, double cy, double rx, double ry, double turn, double start, double sweep)
        {
            var parts = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 2) - 1e-9));
            var step = sweep / parts;
            var k = 4.0 / 3.0 * Math.Tan(step / 4);
            VectorPoint Map(double u, double v) => new(
                cx + u * rx * Math.Cos(turn) - v * ry * Math.Sin(turn),
                cy + u * rx * Math.Sin(turn) + v * ry * Math.Cos(turn));
            for (var i = 0; i < parts; i++)
            {
                double a = start + i * step, b = a + step;
                path.Add(new PathStep(PathVerb.Cubic, Map(Math.Cos(b), Math.Sin(b)),
                    Map(Math.Cos(a) - k * Math.Sin(a), Math.Sin(a) + k * Math.Cos(a)),
                    Map(Math.Cos(b) + k * Math.Sin(b), Math.Sin(b) - k * Math.Cos(b))));
            }
        }

        // The SVG "A" command: an arc given by its end point (SVG 1.1, appendix F.6).
        private static void ArcTo(List<PathStep> path, VectorPoint from, RvngPropertyList e)
        {
            var to = At(e);
            double rx = Math.Abs(Number(e, "svg:rx")), ry = Math.Abs(Number(e, "svg:ry"));
            var turn = Number(e, "librevenge:rotate") * Math.PI / 180;
            var large = (e["librevenge:large-arc"]?.IntValue ?? 1) != 0;
            var positive = (e["librevenge:sweep"]?.IntValue ?? 1) != 0;
            if (rx == 0 || ry == 0 || from == to)
            {
                path.Add(new PathStep(PathVerb.Line, to));
                return;
            }

            double cos = Math.Cos(turn), sin = Math.Sin(turn);
            double dx = (from.X - to.X) / 2, dy = (from.Y - to.Y) / 2;
            double x = cos * dx + sin * dy, y = -sin * dx + cos * dy;
            var scale = x * x / (rx * rx) + y * y / (ry * ry);
            if (scale > 1) { rx *= Math.Sqrt(scale); ry *= Math.Sqrt(scale); }
            var den = rx * rx * y * y + ry * ry * x * x;
            var factor = Math.Sqrt(Math.Max(0, (rx * rx * ry * ry - den) / den)) * (large == positive ? -1 : 1);
            double cxr = factor * rx * y / ry, cyr = -factor * ry * x / rx;
            var cx = cos * cxr - sin * cyr + (from.X + to.X) / 2;
            var cy = sin * cxr + cos * cyr + (from.Y + to.Y) / 2;
            var start = Math.Atan2((y - cyr) / ry, (x - cxr) / rx);
            var sweep = Math.Atan2((-y - cyr) / ry, (-x - cxr) / rx) - start;
            if (positive && sweep < 0) sweep += 2 * Math.PI;
            if (!positive && sweep > 0) sweep -= 2 * Math.PI;
            Arc(path, cx, cy, rx, ry, turn, start, sweep);
        }

        public void DrawPath(RvngPropertyList props)
        {
            if (props.Child("svg:d") is not { } steps) return;
            var path = new List<PathStep>();
            var at = new VectorPoint();
            var closed = false;
            for (var i = 0; i < steps.Count; i++)
            {
                var e = steps[i];
                switch (e["librevenge:path-action"]?.Str)
                {
                    case "M": path.Add(new(PathVerb.Move, at = At(e))); break;
                    case "L": path.Add(new(PathVerb.Line, at = At(e))); break;
                    case "C": path.Add(new(PathVerb.Cubic, at = At(e), At(e, "svg:x1", "svg:y1"), At(e, "svg:x2", "svg:y2"))); break;
                    case "A": ArcTo(path, at, e); at = At(e); break;
                    case "Z": path.Add(new(PathVerb.Close)); closed = true; break;
                }
            }

            // WordPerfect fills open paths too when the style says so.
            Add(path, closed || style["draw:fill"]?.Str is "solid" or "gradient");
        }

        public void DrawGraphicObject(RvngPropertyList props)
        {
            if (props["librevenge:mime-type"]?.Str is not ("image/bmp" or "image/png" or "image/gif" or "image/jpeg" or "image/wmf")) return;
            if (props["office:binary-data"]?.Str is not { Length: > 0 } data) return;
            var (x, y) = At(props);
            double w = Number(props, "svg:width"), h = Number(props, "svg:height");
            if (w > 0 && h > 0) Items.Add(new VectorImage(Convert.FromBase64String(data), x, y, w, h));
        }

        public void StartTextObject(RvngPropertyList props) => textAt = At(props);

        public void OpenSpan(RvngPropertyList props)
        {
            textSize = Number(props, "fo:font-size") is > 0 and var size ? size : 12;
            textColor = Colour(props["fo:color"]?.Str, 1) ?? unchecked((int)0xFF000000);
        }

        public void InsertText(string text)
        {
            if (text.Length == 0) return;
            Items.Add(new VectorText(text, textAt.X, textAt.Y + textSize / 72, textSize, textColor));
            textAt = textAt with { X = textAt.X + text.Length * textSize * 0.5 / 72 };
        }

        public void CloseParagraph() => textAt = textAt with { Y = textAt.Y + textSize * 1.2 / 72 };

        public void StartDocument(RvngPropertyList props) { }
        public void EndDocument() { }
        public void EndPage() { }
        public void StartLayer(RvngPropertyList props) { }
        public void EndLayer() { }
        public void OpenGroup(RvngPropertyList props) { }
        public void CloseGroup() { }
        public void EndTextObject() { }
        public void OpenParagraph(RvngPropertyList props) { }
        public void CloseSpan() { }
        public void InsertTab() { }
        public void InsertSpace() { }
        public void InsertLineBreak() { }
        public void OpenListElement(RvngPropertyList props) { }
        public void CloseListElement() { }
    }
}
