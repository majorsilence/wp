using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Document;
using Color = System.Drawing.Color;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>
/// WordPerfect's Reveal Codes: the same document and caret as a <see cref="DocumentView"/>, with the text shown together with
/// its codes as boxes (<c>[Bold]</c>, <c>[HRt]</c>...). Drag a code out of the window to delete it; double-click one to edit it.
/// </summary>
public class RevealCodesView : Control
{
    private readonly DocumentView view;
    private readonly List<Hit> hits = [];
    private readonly Font textFont = new("DejaVu Sans Mono", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly Font codeFont = new("DejaVu Sans", 11f, FontStyle.Regular, GraphicsUnit.Pixel);
    private int scroll;
    private int dragIndex = -1;
    private Point dragStart;
    private bool dragged;
    private int contentHeight;

    private readonly record struct Hit(int Index, float X, int Row, float Width);

    private Palette palette = Palette.Light;

    /// <summary>Gets or sets the colours.</summary>
    public Palette Palette
    {
        get => palette;
        set
        {
            palette = value;
            BackColor = value.Bar;
            Invalidate();
        }
    }

    /// <summary>Raised when a code is double-clicked, with the index of the code.</summary>
    public event EventHandler<int>? CodeActivated;

    /// <summary>Creates the view for a document view.</summary>
    public RevealCodesView(DocumentView documentView)
    {
        AccessibleName = "Reveal Codes";
        view = documentView;
        BackColor = palette.Bar;
        TabStop = false;
        view.SelectionChanged += (_, _) => Invalidate();
        view.TextLayout.LayoutChanged += Invalidate;
    }

    private const int RowHeight = 24;
    private const int Pad = 6;

    /// <summary>Gets the text a code is shown with.</summary>
    public static string Label(in Element e) => e.RevealName;

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        var doc = view.Document;
        hits.Clear();
        var caret = view.CaretIndex;
        var sel = view.Selection;
        var w = ClientSize.Width - Pad;
        float x = Pad;
        var row = 0;
        using var ink = new SolidBrush(palette.Text);
        using var dots = new SolidBrush(palette.Mark);
        using var codeBg = new SolidBrush(palette.Hover);
        using var codeBgPaired = new SolidBrush(palette.AccentSoft);
        using var codeText = new SolidBrush(palette.Text);
        using var codeEdge = new Pen(palette.Mark);
        using var selBrush = new SolidBrush(palette.Selection);
        using var red = new SolidBrush(palette.Dark ? Color.FromArgb(0xFF, 0x60, 0x60) : Color.FromArgb(0xD0, 0x20, 0x20));

        // First pass: place everything, so the caret row is known and the view can follow it.
        var placed = new List<(int Index, float X, int Row, float W, bool IsCode, string Text)>();
        using var measureBitmap = new Bitmap(1, 1);
        using var m = Graphics.FromImage(measureBitmap);
        for (var i = 0; i <= doc.Count; i++)
        {
            if (i == doc.Count) { placed.Add((i, x, row, 0, false, "")); break; }
            var el = doc[i];
            bool isCode;
            string text;
            float width;
            {
                if (el.IsChar)
                {
                    isCode = false;
                    text = el.Value == ' ' ? "·" : el.RevealName;
                    width = m.MeasureRunWidth(el.Value == ' ' ? " " : text, textFont);
                    if (el.Value == ' ') text = " ";
                }
                else
                {
                    isCode = true;
                    text = Label(el);
                    width = m.MeasureRunWidth(text, codeFont) + 8;
                }
            }

            if (x + width > w && x > Pad) { x = Pad; row++; }
            placed.Add((i, x, row, width, isCode, text));
            x += width;
            if (el.Kind is CodeKind.HardReturn or CodeKind.HardPage or CodeKind.ColumnBreak) { x = Pad; row++; }
        }

        contentHeight = (row + 1) * RowHeight + Pad;
        var caretRow = placed[Math.Min(caret, placed.Count - 1)].Row;
        var top = caretRow * RowHeight - scroll;
        if (top < 0) scroll = Math.Max(0, caretRow * RowHeight - RowHeight);
        else if (top + RowHeight > ClientSize.Height) scroll = caretRow * RowHeight + RowHeight * 2 - ClientSize.Height;
        scroll = Math.Clamp(scroll, 0, Math.Max(0, contentHeight - ClientSize.Height));

        foreach (var (index, px, prow, pw, isCode, text) in placed)
        {
            var y = Pad + prow * RowHeight - scroll;
            hits.Add(new Hit(index, px, prow, pw));
            if (y + RowHeight < 0 || y > ClientSize.Height) continue;
            if (index < doc.Count)
            {
                var el = doc[index];
                var selected = index >= sel.Start && index < sel.End;
                if (isCode)
                {
                    var paired = el.Kind is CodeKind.AttrOn or CodeKind.AttrOff;
                    g.FillRectangle(paired ? codeBgPaired : codeBg, px, y + 2, pw, RowHeight - 6);
                    g.DrawRectangle(codeEdge, px, y + 2, pw - 1, RowHeight - 7);
                    g.DrawRun(text, codeFont, codeText, px + 4, y + RowHeight - 10);
                }
                else
                {
                    if (selected) g.FillRectangle(selBrush, px, y + 2, pw, RowHeight - 6);
                    if (el.Value == ' ') g.DrawRun("·", textFont, dots, px, y + RowHeight - 9);
                    else g.DrawRun(text, textFont, ink, px, y + RowHeight - 9);
                }
            }

            if (index == caret) g.FillRectangle(red, px - 1, y + 1, 3, RowHeight - 4);   // the cursor is a red bar, as in WordPerfect
        }
    }

    private int IndexAt(int px, int py)
    {
        var row = (py + scroll - Pad) / RowHeight;
        Hit? best = null;
        var bestDist = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.Row != row) continue;
            var d = px < h.X ? h.X - px : px > h.X + h.Width ? px - h.X - h.Width : 0;
            if (d < bestDist) { bestDist = d; best = h; }
        }

        if (best is null) return row < 0 ? 0 : view.Document.Count;
        var hit = best.Value;
        return px > hit.X + hit.Width / 2 && hit.Index < view.Document.Count && view.Document[hit.Index].IsChar ? hit.Index + 1 : hit.Index;
    }

    /// <summary>Gets the index of the code under a point, or -1 when the point is over text or nothing.</summary>
    public int CodeAt(int px, int py)
    {
        var row = (py + scroll - Pad) / RowHeight;
        foreach (var h in hits)
            if (h.Row == row && px >= h.X && px < h.X + h.Width && h.Index < view.Document.Count && !view.Document[h.Index].IsChar)
                return h.Index;
        return -1;
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        view.Focus();
        if (view.KeyboardOnly) return;
        dragIndex = CodeAt(e.X, e.Y);
        dragStart = e.Location;
        dragged = false;
        if (e.Clicks >= 2 && dragIndex >= 0) { CodeActivated?.Invoke(this, dragIndex); dragIndex = -1; return; }
        if (dragIndex < 0) view.CaretIndex = IndexAt(e.X, e.Y);
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragIndex >= 0 && (Math.Abs(e.X - dragStart.X) > 4 || Math.Abs(e.Y - dragStart.Y) > 4)) dragged = true;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (dragIndex >= 0 && dragged && !ClientRectangle.Contains(e.Location))
            view.Document.DeleteCode(dragIndex);   // dragged out of Reveal Codes: delete it (and its partner)
        else if (dragIndex >= 0 && !dragged)
            view.CaretIndex = dragIndex;
        dragIndex = -1;
        dragged = false;
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        scroll = Math.Clamp(scroll - e.Delta / 3, 0, Math.Max(0, contentHeight - ClientSize.Height));
        Invalidate();
    }

    /// <summary>Deletes a code (and the partner of an attribute code) as dragging it out would.</summary>
    public void DeleteCode(int index) => view.Document.DeleteCode(index);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            textFont.Dispose();
            codeFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
