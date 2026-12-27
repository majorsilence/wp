using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Document;
using Color = System.Drawing.Color;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>A horizontal ruler lined up with the page of a <see cref="DocumentView"/>. Drag the margin markers to change the margins; click to set a tab stop, right-click a stop to change its kind, drag a stop off the ruler to remove it.</summary>
public class RulerControl : Control
{
    private readonly DocumentView view;
    private readonly Font font = new("DejaVu Sans", 9f, FontStyle.Regular, GraphicsUnit.Pixel);
    private int dragging;   // 0 none, 1 left margin, 2 right margin, 3 a tab stop
    private int dragStop;   // the index in the page's tab stops of the stop being dragged

    private Palette palette = Palette.Light;

    /// <summary>Gets or sets the colours.</summary>
    public Palette Palette
    {
        get => palette;
        set
        {
            palette = value;
            BackColor = value.Window;
            Invalidate();
        }
    }

    /// <summary>Creates a ruler for a document view.</summary>
    public RulerControl(DocumentView documentView)
    {
        view = documentView;
        AccessibleName = "Ruler";
        Height = 24;
        BackColor = palette.Window;
        view.SelectionChanged += (_, _) => Invalidate();
        view.ZoomChanged += (_, _) => Invalidate();
        view.TextLayout.LayoutChanged += Invalidate;
    }

    private double InchToX(double inches)
    {
        var (left, ppi, _, _) = view.RulerMetrics();
        return left + inches * ppi;
    }

    private double XToInch(double x)
    {
        var (left, ppi, _, _) = view.RulerMetrics();
        return (x - left) / ppi;
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(BackColor);
        var (pageLeft, ppi, l, r) = view.RulerMetrics();
        var page = view.Document.Page;
        using var text = new SolidBrush(palette.Field);
        using var margins = new SolidBrush(palette.Desk);
        using var ink = new SolidBrush(palette.Text);
        using var pen = new Pen(palette.Muted);
        using var marker = new SolidBrush(palette.Accent);
        g.FillRectangle(margins, 0, 4, ClientSize.Width, 16);
        g.FillRectangle(text, (float)(pageLeft + l * ppi), 4, (float)((r - l) * ppi), 16);
        var steps = (int)Math.Ceiling(page.Width * 8);
        for (var i = 0; i <= steps; i++)
        {
            var inches = i / 8.0;
            var x = (float)(pageLeft + inches * ppi);
            var major = i % 8 == 0;
            var half = i % 4 == 0;
            g.DrawLine(pen, x, major ? 6 : half ? 10 : 13, x, 20);
            if (major && i > 0) g.DrawRun(i / 8 + "", font, ink, x + 2, 15);
        }

        foreach (var stop in page.TabStops)
        {
            var sx = (float)InchToX(l + stop.At);
            // A flag to the right of a left stop, to the left of a right one, both ways for a centre one; a decimal one has a dot.
            if (stop.Kind == TabKind.Left) g.FillPolygon(marker, [new PointF(sx, 9), new PointF(sx, 21), new PointF(sx + 5, 21)]);
            else if (stop.Kind == TabKind.Right) g.FillPolygon(marker, [new PointF(sx, 9), new PointF(sx, 21), new PointF(sx - 5, 21)]);
            else g.FillPolygon(marker, [new PointF(sx, 9), new PointF(sx + 4, 21), new PointF(sx - 4, 21)]);
            if (stop.Kind == TabKind.DecimalPoint) g.FillRectangle(marker, sx + 4, 12, 3, 3);
        }

        DrawMarker(g, marker, (float)InchToX(l), true);
        DrawMarker(g, marker, (float)InchToX(r), false);
    }

    private static void DrawMarker(Graphics g, Brush brush, float x, bool left)
    {
        var pts = new PointF[] { new(x - 4, 0), new(x + 4, 0), new(x, 7) };
        g.FillPolygon(brush, pts);
        _ = left;
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var (_, _, l, r) = view.RulerMetrics();
        var stops = view.Document.Page.TabStops;
        // A right click on a stop gives it the next kind: left, centre, right, decimal.
        if (e.Button == MouseButtons.Right)
        {
            if (stops.FindIndex(t => Math.Abs(e.X - InchToX(l + t.At)) <= 5) is var at and >= 0)
            {
                stops[at] = stops[at] with { Kind = (TabKind)(((int)stops[at].Kind + 1) % 4) };
                view.ApplyPageSetup();
                Invalidate();
            }

            return;
        }

        if (Math.Abs(e.X - InchToX(l)) <= 6) dragging = 1;
        else if (Math.Abs(e.X - InchToX(r)) <= 6) dragging = 2;
        else if (stops.FindIndex(t => Math.Abs(e.X - InchToX(l + t.At)) <= 5) is var found and >= 0) { dragging = 3; dragStop = found; }
        else if (e.Button == MouseButtons.Left && e.X > InchToX(l) && e.X < InchToX(r) && e.Y >= 8)
        {
            // A click on the ruler sets a tab stop there (to an eighth of an inch).
            var inches = Math.Round((XToInch(e.X) - l) * 8) / 8;
            if (inches > 0 && !stops.Any(t => t.At == inches))
            {
                stops.Add(inches);
                stops.Sort();
                view.ApplyPageSetup();
                Invalidate();
                dragging = 3;
                dragStop = stops.IndexOf(inches);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var page = view.Document.Page;
        if (dragging == 0)
        {
            var (_, _, l, r) = view.RulerMetrics();
            Cursor = Math.Abs(e.X - InchToX(l)) <= 6 || Math.Abs(e.X - InchToX(r)) <= 6 ? Cursors.SizeWE : Cursors.Default;
            return;
        }

        // Snap to an eighth of an inch and keep at least one inch of text width.
        if (dragging == 3)
        {
            var stops = page.TabStops;
            var (_, _, ml, _) = view.RulerMetrics();
            var at = Math.Round((XToInch(e.X) - ml) * 8) / 8;
            if (at > 0 && dragStop < stops.Count && !stops.Where((_, i) => i != dragStop).Any(t => t.At == at))
            {
                var moved = stops[dragStop] with { At = at };
                stops[dragStop] = moved;
                stops.Sort();
                dragStop = stops.IndexOf(moved);
                view.ApplyPageSetup();
                Invalidate();
            }

            return;
        }

        var inches = Math.Round(XToInch(e.X) * 8) / 8;
        if (dragging == 1) page.Left = Math.Clamp(inches, 0, page.Width - page.Right - 1);
        else page.Right = Math.Clamp(page.Width - inches, 0, page.Width - page.Left - 1);
        view.ApplyPageSetup();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (dragging == 3 && (e.Y < 0 || e.Y > Height) && dragStop < view.Document.Page.TabStops.Count)
        {
            // A stop dragged off the ruler is removed.
            view.Document.Page.TabStops.RemoveAt(dragStop);
            view.ApplyPageSetup();
            Invalidate();
        }

        dragging = 0;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) font.Dispose();
        base.Dispose(disposing);
    }
}
