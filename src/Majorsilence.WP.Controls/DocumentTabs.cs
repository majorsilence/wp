using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Automation;
using Majorsilence.Forms.Drawing;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>A tab of <see cref="DocumentTabs"/>.</summary>
/// <param name="Title">What the document is called.</param>
/// <param name="Unsaved">Whether it has changes that are not saved, which is shown as a dot.</param>
/// <param name="Tip">Where it is, for the tip.</param>
public sealed record DocumentTab(string Title, bool Unsaved, string Tip);

/// <summary>One tab for each open document, with a button to close it, and a button for a new one.</summary>
public class DocumentTabs : Control, IAutomationStateProvider
{
    private const int First = 8, Least = 132, Most = 260, NewWidth = 34, ListWidth = 30;
    private readonly Font font = new("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly ToolTip tips = new();
    private readonly List<Rectangle> places = [];   // empty for a tab there is no room for
    private IReadOnlyList<DocumentTab> tabs = [];
    private Palette palette = Palette.Light;
    private int selected;
    private int start;
    private Rectangle newPlace;
    private Rectangle listPlace;
    private (Part Part, int Tab) hover;
    private (Part Part, int Tab) pressed;

    private enum Part { None, Tab, Close, New, List }

    /// <summary>Creates tabs for no documents.</summary>
    public DocumentTabs()
    {
        Height = 32;
        TabStop = false;
        BackColor = palette.Window;
        AccessibleRole = AccessibleRole.PageTabList;
        AccessibleName = "Open documents";
    }

    /// <summary>Raised with the tab to show.</summary>
    public event Action<int>? TabChosen;

    /// <summary>Raised with the tab to close.</summary>
    public event Action<int>? CloseChosen;

    /// <summary>Raised for a new document.</summary>
    public event Action? NewChosen;

    /// <summary>Gets the tabs.</summary>
    public IReadOnlyList<DocumentTab> Tabs => tabs;

    /// <summary>Gets which tab is the document shown.</summary>
    public int SelectedTab => selected;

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

    /// <summary>Shows these tabs.</summary>
    public void Show(IReadOnlyList<DocumentTab> documents, int shown)
    {
        if (shown == selected && documents.SequenceEqual(tabs)) return;
        (tabs, selected) = (documents, shown);
        Arrange();
    }

    /// <summary>Gets where a tab is; empty when there is no room for it.</summary>
    public Rectangle TabBounds(int tab) => places[tab];

    /// <summary>Gets where the button that closes a tab is.</summary>
    public Rectangle CloseBounds(int tab) => places[tab] is { IsEmpty: false } r ? new Rectangle(r.Right - 27, r.Y + 5, 20, 20) : Rectangle.Empty;

    /// <summary>Gets where the button for a new document is.</summary>
    public Rectangle NewBounds => newPlace;

    /// <inheritdoc />
    string? IAutomationStateProvider.AutomationValue => selected < tabs.Count ? tabs[selected].Title : null;

    /// <inheritdoc />
    IReadOnlyDictionary<string, string> IAutomationStateProvider.AutomationState
        => new Dictionary<string, string> { ["count"] = tabs.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), ["unsaved"] = selected < tabs.Count && tabs[selected].Unsaved ? "true" : "false" };

    /// <inheritdoc />
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Arrange();
    }

    // Tabs are as wide as their titles while there is room, then narrower, and when that is not enough the ones around the
    // document shown are there and the others are in a list at the end.
    private void Arrange()
    {
        if (font is null) return;   // the base class can size itself before the constructor is done
        places.Clear();
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        var widths = tabs.Select(t => Math.Clamp((int)Math.Ceiling(g.MeasureRunWidth(t.Title, font)) + 54, Least, Most)).ToArray();
        var room = Width - 2 * First - NewWidth;
        if (widths.Sum(w => w + 4) > room && widths.Length > 0)
        {
            var each = Math.Max(Least, room / widths.Length - 4);
            // Short titles leave their room to the long ones.
            while (each < Most && widths.Sum(w => Math.Min(w, each + 1) + 4) <= room) each++;
            widths = [.. widths.Select(w => Math.Min(w, each))];
        }

        var all = widths.Sum(w => w + 4) <= room;
        if (all) start = 0;
        else
        {
            room -= ListWidth;
            start = Math.Clamp(start, 0, selected);
            while (start < selected && widths[start..(selected + 1)].Sum(w => w + 4) > room) start++;
        }

        var x = First;
        for (var i = 0; i < widths.Length; i++)
        {
            var fits = i >= start && x + widths[i] <= First + room && (i == start || !places[i - 1].IsEmpty);
            places.Add(fits ? new Rectangle(x, 4, widths[i], Height - 4) : Rectangle.Empty);
            if (fits) x += widths[i] + 4;
        }

        newPlace = new Rectangle(x, 4, NewWidth - 6, Height - 6);
        listPlace = all ? Rectangle.Empty : new Rectangle(Width - First - ListWidth, 4, ListWidth, Height - 6);
        Invalidate();
    }

    private string Fit(Graphics g, string text, float width)
    {
        if (g.MeasureRunWidth(text, font) <= width) return text;
        while (text.Length > 1 && g.MeasureRunWidth(text + "…", font) > width) text = text[..^(char.IsLowSurrogate(text[^1]) ? 2 : 1)];
        return text + "…";
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Window);
        using var line = new Pen(palette.Line, 1);
        using var bar = new SolidBrush(palette.Bar);
        using var over = new SolidBrush(palette.Hover);
        using var accent = new SolidBrush(palette.Accent);
        using var text = new SolidBrush(palette.Text);
        using var muted = new SolidBrush(palette.Muted);
        g.DrawLine(line, 0, Height - 0.5f, Width, Height - 0.5f);
        for (var i = 0; i < places.Count; i++)
        {
            var r = places[i];
            if (r.IsEmpty) continue;
            var shown = i == selected;
            if (shown)
            {
                // Open at the bottom: the tab and the page under it are one.
                g.FillRoundedRectangle(bar, r.X, r.Y, r.Width, r.Height + 6, 6);
                g.DrawRoundedRectangle(line, r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height + 6, 6);
                g.FillRectangle(accent, r.X + 8, r.Y, r.Width - 16, 2);
            }
            else if (hover.Part is Part.Tab or Part.Close && hover.Tab == i) g.FillRoundedRectangle(over, r.X, r.Y + 2, r.Width, r.Height - 5, 5);

            var x = r.X + 14f;
            if (tabs[i].Unsaved)
            {
                g.FillEllipse(shown ? accent : muted, x - 5, r.Y + 11.5f, 6, 6);
                x += 6;
            }

            g.DrawRun(Fit(g, tabs[i].Title, r.Right - 30 - x), font, shown ? text : muted, x, r.Y + 18.7f);
            var close = CloseBounds(i);
            if (hover == (Part.Close, i)) g.FillRoundedRectangle(shown ? over : bar, close.X, close.Y, close.Width, close.Height, 4);
            Icons.Draw(g, "close", close.X + 4, close.Y + 4, 12, shown || hover == (Part.Close, i) ? palette.Text : palette.Muted);
        }

        if (hover.Part == Part.New) g.FillRoundedRectangle(over, newPlace.X, newPlace.Y, newPlace.Width, newPlace.Height - 2, 5);
        Icons.Draw(g, "plus", newPlace.X + 7, newPlace.Y + 6, 13, palette.Text);
        if (listPlace.IsEmpty) return;
        if (hover.Part == Part.List) g.FillRoundedRectangle(over, listPlace.X, listPlace.Y, listPlace.Width, listPlace.Height - 2, 5);
        Icons.Draw(g, "more", listPlace.X + 7, listPlace.Y + 5, 16, palette.Text);
    }

    private (Part Part, int Tab) At(Point p)
    {
        if (newPlace.Contains(p)) return (Part.New, 0);
        if (listPlace.Contains(p)) return (Part.List, 0);
        var tab = places.FindIndex(r => r.Contains(p));
        return tab < 0 ? (Part.None, 0) : (CloseBounds(tab).Contains(p) ? Part.Close : Part.Tab, tab);
    }

    /// <summary>Gets a menu with every document.</summary>
    public ContextMenuStrip DocumentList()
    {
        var menu = new ContextMenuStrip();
        for (var i = 0; i < tabs.Count; i++)
        {
            var tab = i;
            var item = new ToolStripMenuItem(tabs[i].Title.Replace("&", "&&", StringComparison.Ordinal)) { Checked = i == selected };
            item.Click += (_, _) => TabChosen?.Invoke(tab);
            menu.Items.Add(item);
        }

        return menu;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var at = At(e.Location);
        if (at == hover) return;
        hover = at;
        tips.SetToolTip(this, at.Part switch { Part.Tab => tabs[at.Tab].Tip, Part.Close => "Close " + tabs[at.Tab].Title, Part.New => "New document", Part.List => "All open documents", _ => "" });
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        pressed = At(e.Location);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var (was, at) = (pressed, At(e.Location));
        pressed = default;
        if (was != at) return;
        if (e.Button == MouseButtons.Middle && at.Part is Part.Tab or Part.Close) CloseChosen?.Invoke(at.Tab);
        else if (e.Button == MouseButtons.Left)
        {
            if (at.Part == Part.Tab) TabChosen?.Invoke(at.Tab);
            else if (at.Part == Part.Close) CloseChosen?.Invoke(at.Tab);
            else if (at.Part == Part.New) NewChosen?.Invoke();
            else if (at.Part == Part.List) DocumentList().Show(this, new Point(Math.Max(0, listPlace.Right - 220), Height));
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
