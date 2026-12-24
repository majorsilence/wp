using System.Drawing;
using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.Forms.Automation;
using Majorsilence.Forms.Drawing;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>A piece of text on a <see cref="StatusLine"/>, which can be pressed.</summary>
public sealed class StatusText
{
    /// <summary>Gets what it is, for its tip and for screen readers.</summary>
    public string Name { get; init; } = "";

    /// <summary>Gets or sets the text. Nothing is shown without it.</summary>
    public string Text { get; set; } = "";

    /// <summary>Gets what pressing it does.</summary>
    public Action? Press { get; init; }

    /// <summary>Gets where it is; empty when it is not shown.</summary>
    public Rectangle Bounds { get; internal set; }
}

/// <summary>The bottom line of the window: texts at the left, and the view and zoom at the right.</summary>
public class StatusLine : Control, IAutomationStateProvider
{
    private const int SliderWidth = 104;
    private const double LeastZoom = 0.25, MostZoom = 4;
    private static readonly (string Icon, string Name)[] Views = [("draft", "Draft"), ("page", "Page"), ("two", "Two pages")];

    private readonly Font font = new("Noto Sans", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly ToolTip tips = new();
    private readonly List<StatusText> texts = [];
    private readonly Rectangle[] viewPlaces = new Rectangle[3];
    private Rectangle less, slider, greater, percent;
    private Palette palette = Palette.Light;
    private double zoom = 1;
    private int view = 1;
    private bool controls = true;
    private bool sliding;
    private object? hover;
    private object? pressed;

    /// <summary>Creates an empty line.</summary>
    public StatusLine()
    {
        Height = 28;
        TabStop = false;
        BackColor = palette.Bar;
        AccessibleRole = AccessibleRole.StatusBar;
        AccessibleName = "Status";
    }

    /// <summary>Raised with the view to show: 0 for draft, 1 for page, 2 for two pages.</summary>
    public event Action<int>? ViewChosen;

    /// <summary>Raised with the zoom to show, 1 being 100%.</summary>
    public event Action<double>? ZoomChosen;

    /// <summary>Gets or sets the menu of the percentage.</summary>
    public Func<ContextMenuStrip>? ZoomMenu { get; set; }

    /// <summary>Gets the texts, in order.</summary>
    public IReadOnlyList<StatusText> Texts => texts;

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

    /// <summary>Gets or sets whether the view and zoom are there, if there is room.</summary>
    public bool ShowControls
    {
        get => controls;
        set
        {
            controls = value;
            Arrange();
        }
    }

    /// <summary>Gets where the slider is; empty when there is no room for it.</summary>
    public Rectangle SliderBounds => slider;

    /// <summary>Gets where the percentage is.</summary>
    public Rectangle PercentBounds => percent;

    /// <summary>Gets where the button of a view is.</summary>
    public Rectangle ViewBounds(int which) => viewPlaces[which];

    /// <inheritdoc />
    string? IAutomationStateProvider.AutomationValue => string.Join("; ", texts.Where(t => t.Text.Length > 0).Select(t => t.Text));

    /// <inheritdoc />
    IReadOnlyDictionary<string, string> IAutomationStateProvider.AutomationState
        => new Dictionary<string, string> { ["zoom"] = Percent, ["view"] = Views[view].Name };

    private string Percent => Math.Round(zoom * 100).ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>Adds a text at the end.</summary>
    public StatusText Add(StatusText text)
    {
        texts.Add(text);
        return text;
    }

    /// <summary>Shows the texts as they are now, and this view and zoom.</summary>
    public void Show(int shownView, double shownZoom)
    {
        (view, zoom) = (shownView, shownZoom);
        Arrange();
    }

    /// <inheritdoc />
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Arrange();
    }

    private void Arrange()
    {
        if (texts is null) return;   // the base class can size itself before the constructor is done
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        var widths = texts.Select(t => t.Text.Length == 0 ? 0 : (int)Math.Ceiling(g.MeasureRunWidth(t.Text, font)) + 20).ToArray();
        var needed = 4 + widths.Sum(w => w == 0 ? 0 : w + 5);

        // At the right: the slider goes first when it gets narrow, then the views, then all of it.
        less = slider = greater = percent = Rectangle.Empty;
        Array.Clear(viewPlaces);
        var right = Width - 8;
        if (controls && Width - needed > 60)
        {
            percent = new Rectangle(right -= 48, 3, 48, Height - 6);
            if (Width - needed > 250)
            {
                greater = new Rectangle(right -= 24, 3, 24, Height - 6);
                slider = new Rectangle(right -= SliderWidth + 8, 3, SliderWidth + 8, Height - 6);
                less = new Rectangle(right -= 24, 3, 24, Height - 6);
            }

            if (right - needed > 110)
            {
                right -= 12;
                for (var i = 2; i >= 0; i--) viewPlaces[i] = new Rectangle(right -= 31, 3, 28, Height - 6);
            }
        }

        var x = 4;
        for (var i = 0; i < texts.Count; i++)
        {
            texts[i].Bounds = widths[i] == 0 || x + widths[i] > right ? Rectangle.Empty : new Rectangle(x, 3, widths[i], Height - 6);
            if (widths[i] > 0) x += widths[i] + 5;
        }

        Invalidate();
    }

    // The middle of the slider is 100%, and equal steps along it make the page equally many times larger.
    private double ZoomAt(int x)
    {
        var part = Math.Clamp((x - slider.X - 4) / (double)SliderWidth, 0, 1);
        if (Math.Abs(part - 0.5) < 0.04) return 1;
        return Math.Round(LeastZoom * Math.Pow(MostZoom / LeastZoom, part) * 20) / 20;
    }

    private static double PartOf(double value) => Math.Clamp(Math.Log(value / LeastZoom) / Math.Log(MostZoom / LeastZoom), 0, 1);

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var line = new Pen(palette.Line, 1);
        using var over = new SolidBrush(palette.Hover);
        using var soft = new SolidBrush(palette.AccentSoft);
        using var ink = new SolidBrush(palette.Text);
        using var accent = new SolidBrush(palette.Accent);
        using var track = new SolidBrush(palette.Mark);
        var middle = Height / 2f;
        void Behind(Rectangle r, Brush brush) => g.FillRoundedRectangle(brush, r.X, r.Y, r.Width, r.Height, 4);

        g.DrawLine(line, 0, 0.5f, Width, 0.5f);
        foreach (var t in texts.Where(t => !t.Bounds.IsEmpty))
        {
            if (hover == t && t.Press is not null) Behind(t.Bounds, over);
            g.DrawRun(t.Text, font, ink, t.Bounds.X + 10, middle + 4.3f);
            g.DrawLine(line, t.Bounds.Right + 2.5f, 8, t.Bounds.Right + 2.5f, Height - 8);
        }

        for (var i = 0; i < 3; i++)
        {
            var r = viewPlaces[i];
            if (r.IsEmpty) continue;
            if (i == view) Behind(r, soft);
            else if (hover is int h && h == i) Behind(r, over);
            Icons.Draw(g, Views[i].Icon, r.X + 6, r.Y + (r.Height - 16) / 2f, 16, i == view ? palette.Accent : palette.Text);
        }

        if (!slider.IsEmpty)
        {
            if (hover is "less") Behind(less, over);
            if (hover is "greater") Behind(greater, over);
            Icons.Draw(g, "minus", less.X + 6, middle - 6, 12, palette.Text);
            Icons.Draw(g, "plus", greater.X + 6, middle - 6, 12, palette.Text);
            g.FillRoundedRectangle(track, slider.X + 4, middle - 1.5f, SliderWidth, 3, 1.5f);
            g.FillEllipse(accent, slider.X + 4 + (float)PartOf(zoom) * SliderWidth - 6, middle - 6, 12, 12);
        }

        if (percent.IsEmpty) return;
        if (hover is "percent") Behind(percent, over);
        g.DrawRun(Percent, font, ink, percent.X + (percent.Width - g.MeasureRunWidth(Percent, font)) / 2, middle + 4.3f);
    }

    // What is under a point: a text, the number of a view, or the name of a part of the zoom.
    private object? At(Point p)
    {
        if (texts.FirstOrDefault(t => t.Bounds.Contains(p)) is { } text) return text;
        for (var i = 0; i < 3; i++)
            if (viewPlaces[i].Contains(p)) return i;
        return less.Contains(p) ? "less" : slider.Contains(p) ? "slider" : greater.Contains(p) ? "greater" : percent.Contains(p) ? "percent" : null;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (sliding) { ZoomChosen?.Invoke(ZoomAt(e.X)); return; }
        var at = At(e.Location);
        if (Equals(at, hover)) return;
        hover = at;
        tips.SetToolTip(this, at switch { StatusText t => t.Name, int v => Views[v].Name, "less" => "Smaller", "greater" => "Larger", "slider" or "percent" => "Zoom", _ => "" });
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = null;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        pressed = At(e.Location);
        sliding = pressed is "slider";
        if (sliding) ZoomChosen?.Invoke(ZoomAt(e.X));
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var (was, at) = (pressed, At(e.Location));
        pressed = null;
        if (sliding) { sliding = false; return; }
        if (was is null || !Equals(was, at)) return;
        switch (at)
        {
            case StatusText t: t.Press?.Invoke(); break;
            case int v: ViewChosen?.Invoke(v); break;
            // To the next whole tenth.
            case "less": ZoomChosen?.Invoke(Math.Max(LeastZoom, (Math.Ceiling(Math.Round(zoom * 10, 3)) - 1) / 10)); break;
            case "greater": ZoomChosen?.Invoke(Math.Min(MostZoom, (Math.Floor(Math.Round(zoom * 10, 3)) + 1) / 10)); break;
            case "percent" when ZoomMenu is { } menu: menu().Show(this, new Point(Math.Max(0, percent.Right - 170), 0)); break;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            font.Dispose();
            tips.Dispose();
        }

        base.Dispose(disposing);
    }
}
