using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Font = Majorsilence.Forms.Drawing.Font;
using FontStyle = Majorsilence.Forms.Drawing.FontStyle;
using Graphics = Majorsilence.Forms.Drawing.Graphics;
using Bitmap = Majorsilence.Forms.Drawing.Bitmap;
using GraphicsUnit = Majorsilence.Forms.Drawing.GraphicsUnit;

namespace Majorsilence.WP;

/// <summary>
/// The layout every dialog of the program shares: from the top down, labels above their fields, 16 pixels at the edges,
/// buttons at the lower right, and a window as large as what is in it.
/// </summary>
internal class DialogForm : Form
{
    /// <summary>The space at the edges.</summary>
    public const int Edge = 16;

    private const int LabelHeight = 18, LabelGap = 2, Between = 12, Column = 12, ButtonHeight = 30;

    private sealed record Part(Label? Label, Control Control, int Height, int Width);

    private readonly List<Part[]> rows = [];
    private readonly HashSet<Control> hidden = [];
    private readonly List<Button> right = [];
    private readonly Font small = new("Noto Sans", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly int inside;
    private Button? left;

    /// <param name="title">The title of the window.</param>
    /// <param name="inside">How wide the contents are.</param>
    public DialogForm(string title, int inside = 328)
    {
        this.inside = inside;
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
    }

    /// <summary>Gets how wide the contents are.</summary>
    protected int Inside => inside;

    /// <summary>A field with its name above it. A width of 0 is all there is.</summary>
    protected internal void AddField(string label, Control control, int height = 30, int width = 0)
        => rows.Add([Named(label, control, height, width)]);

    /// <summary>Two or more fields side by side, sharing the width.</summary>
    protected internal void AddFields(params (string Label, Control Control)[] fields)
        => rows.Add([.. fields.Select(f => Named(f.Label, f.Control, 30, 0))]);

    /// <summary>A control without a name above it: a check box, a list, a note.</summary>
    protected internal void AddWide(Control control, int height = 24, int width = 0)
    {
        Controls.Add(control);
        rows.Add([new Part(null, control, height, width)]);
    }

    /// <summary>A control with one button beside it, under one name.</summary>
    protected internal void AddWithButton(string label, Control control, Button button, int buttonWidth = 100)
    {
        var field = Named(label, control, 30, inside - buttonWidth - Column);
        Controls.Add(button);
        rows.Add([field, new Part(null, button, 30, buttonWidth)]);
    }

    /// <summary>Lines of explanation.</summary>
    protected internal Label AddNote(string text, int height = LabelHeight)
    {
        var label = new Label { Text = text, Font = small };
        AddWide(label, height);
        return label;
    }

    private Part Named(string text, Control control, int height, int width)
    {
        var label = new Label { Text = text, Font = small };
        control.AccessibleName = text;
        Controls.Add(label);
        Controls.Add(control);
        return new Part(label, control, height, width);
    }

    /// <summary>Hides or shows a field or control; the window takes up the room.</summary>
    protected internal void ShowPart(Control control, bool show)
    {
        if (show) hidden.Remove(control);
        else hidden.Add(control);
        foreach (var part in rows.SelectMany(r => r).Where(p => p.Control == control))
        {
            part.Control.Visible = show;
            part.Label?.Visible = show;
        }
    }

    /// <summary>Gets the name above a field.</summary>
    protected internal Label LabelOf(Control control) => rows.SelectMany(r => r).First(p => p.Control == control).Label!;

    /// <summary>
    /// The buttons at the lower right, in the order given; the first that is the accept button stands out. One more can go at
    /// the lower left. Lays the window out.
    /// </summary>
    protected internal void SetButtons(Button? accept, Button cancel, Button[] all, Button? atLeft = null)
    {
        right.AddRange(all);
        left = atLeft;
        if (atLeft is not null) Controls.Add(atLeft);
        foreach (var button in all) Controls.Add(button);
        AcceptButton = accept;
        CancelButton = cancel;
        if (accept is not null && accept != cancel)
        {
            var p = WindowTheme.Current;
            foreach (var style in new[] { accept.Style, accept.StyleHover })
            {
                style.BackgroundColor = p.Accent;
                style.ForegroundColor = p.OnAccent;
            }
        }

        Arrange();
    }

    /// <summary>Puts everything in its place and makes the window fit.</summary>
    protected internal void Arrange()
    {
        var y = Edge;
        foreach (var row in rows)
        {
            var shown = row.Where(p => !hidden.Contains(p.Control)).ToList();
            if (shown.Count == 0) continue;
            var named = shown.Any(p => p.Label is not null);
            var share = (inside - Column * (shown.Count - 1) - shown.Sum(p => p.Width)) / Math.Max(1, shown.Count(p => p.Width == 0));
            var x = Edge;
            foreach (var part in shown)
            {
                var width = part.Width == 0 ? share : part.Width;
                // A name may be longer than a narrow field.
                part.Label?.SetBounds(x, y, shown.Count == 1 ? inside : width, LabelHeight);
                part.Control.SetBounds(x, y + (named ? LabelHeight + LabelGap : 0), width, part.Height);
                x += width + Column;
            }

            y += shown.Max(p => p.Height) + (named ? LabelHeight + LabelGap : 0) + Between;
        }

        y += 4;
        var at = Edge + inside;
        for (var i = right.Count - 1; i >= 0; i--)
        {
            var width = ButtonWidth(right[i]);
            at -= width;
            right[i].SetBounds(at, y, width, ButtonHeight);
            at -= 8;
        }

        left?.SetBounds(Edge, y, ButtonWidth(left), ButtonHeight);
        ClientSize = new Size(inside + 2 * Edge, y + ButtonHeight + Edge);
    }

    private static int ButtonWidth(Button button)
    {
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        using var font = new Font("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
        return Math.Max(80, (int)Math.Ceiling(g.MeasureRunWidth(button.Text, font)) + 28);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) small.Dispose();
    }
}
