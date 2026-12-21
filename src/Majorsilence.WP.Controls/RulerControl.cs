using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Color = System.Drawing.Color;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>A horizontal ruler lined up with the page of a <see cref="DocumentView"/>. Drag the margin markers to change the margins.</summary>
public class RulerControl : Control
{
    private readonly DocumentView view;
    private readonly Font font = new("DejaVu Sans", 9f, FontStyle.Regular, GraphicsUnit.Pixel);
    private int dragging;   // 0 none, 1 left margin, 2 right margin

    /// <summary>Creates a ruler for a document view.</summary>
    public RulerControl(DocumentView documentView)
    {
        view = documentView;
        Height = 24;
        BackColor = Color.FromArgb(0xEE, 0xEE, 0xF2);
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
        using var white = new SolidBrush(Color.White);
        using var grey = new SolidBrush(Color.FromArgb(0xC6, 0xC6, 0xCC));
        using var ink = new SolidBrush(Color.FromArgb(0x30, 0x30, 0x30));
        using var pen = new Pen(Color.FromArgb(0x50, 0x50, 0x50));
        using var marker = new SolidBrush(Color.FromArgb(0x2A, 0x5A, 0xA8));
        g.FillRectangle(grey, 0, 4, ClientSize.Width, 16);
        g.FillRectangle(white, (float)(pageLeft + l * ppi), 4, (float)((r - l) * ppi), 16);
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
        if (Math.Abs(e.X - InchToX(l)) <= 6) dragging = 1;
        else if (Math.Abs(e.X - InchToX(r)) <= 6) dragging = 2;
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
        dragging = 0;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) font.Dispose();
        base.Dispose(disposing);
    }
}
