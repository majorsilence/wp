using System.Drawing;
using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Controls;
using Font = Majorsilence.Forms.Drawing.Font;
using FontStyle = Majorsilence.Forms.Drawing.FontStyle;

namespace Majorsilence.WP;

/// <summary>Documents left unsaved by an earlier run: the recovery copy, what it was called and when it was written.</summary>
internal sealed record Recovery(string File, string Title, DateTime When);

/// <summary>
/// What is shown in place of a document at the start: recovery first, then new documents, recent files and the choice of keys.
/// It lies over the window below the menus. Typing starts a blank document.
/// </summary>
internal sealed class StartPage : Panel
{
    private const int Widest = 980, TwoColumns = 860, LeftColumn = 500, RightColumn = 440;

    private readonly Font heading = new("Noto Sans", 19f, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly Font normal = new("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private IReadOnlyList<RecentFile> recent = [];
    private IReadOnlyList<Recovery> recovery = [];
    private Workspace keys;
    private Palette palette = Palette.Light;
    private StartItem? first;

    public StartPage()
    {
        AutoScroll = true;
        Visible = false;
        AccessibleName = "Start page";
    }

    /// <summary>Raised for a new document: the name of a template, or null for a blank one.</summary>
    public event Action<string?>? NewChosen;

    public event Action<string>? OpenChosen;

    public event Action? BrowseChosen;

    public event Action? TemplatesChosen;

    public event Action<Workspace>? KeysChosen;

    public event Action? RestoreChosen;

    public event Action? DiscardChosen;

    /// <summary>Raised with text typed on the start page.</summary>
    public event Action<string>? Typed;

    public Palette Palette
    {
        get => palette;
        set
        {
            palette = value;
            if (Visible) Rebuild();
        }
    }

    /// <summary>Gets the things that can be chosen, from the top.</summary>
    internal IReadOnlyList<StartItem> Items => [.. Controls.OfType<StartItem>()];

    /// <summary>Fills the page.</summary>
    public void Fill(IReadOnlyList<RecentFile> files, IReadOnlyList<Recovery> unsaved, Workspace workspace)
    {
        (recent, recovery, keys) = (files, unsaved, workspace);
        Rebuild();
    }

    public void FocusFirst() => first?.Focus();

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Visible && heading is not null) Rebuild();
    }

    private void Rebuild()
    {
        var focused = Controls.OfType<StartItem>().FirstOrDefault(i => i.Focused)?.AccessibleName;
        AutoScrollPosition = default;
        foreach (var old in Controls.Cast<Control>().ToList())
        {
            Controls.Remove(old);
            old.Dispose();
        }

        BackColor = palette.Desk;
        var two = Width >= TwoColumns;
        var width = two ? Math.Min(Widest, Width - 40) : Math.Max(280, Math.Min(LeftColumn, Width - 40));
        var left = Math.Max(12, (Width - width) / 2);
        var leftWidth = two ? Math.Min(LeftColumn, width - RightColumn - 40) : width;
        var top = 28;

        if (recovery.Count > 0)
        {
            var what = recovery.Count == 1
                ? $"A document was not saved last time: {recovery[0].Title}, {When(recovery[0].When, true)}."
                : $"{recovery.Count} documents were not saved last time.";
            var buttons = 200;
            var narrow = width < 640;
            Say("    " + what, normal, palette.Text, new Rectangle(left, top, narrow ? width : width - buttons - 16, 36), palette.AccentSoft);
            var at = narrow ? (Left: left, Top: top + 44) : (Left: left + width - buttons, Top: top + 2);
            Add(new StartItem { Kind = StartKind.Primary, Text = "Restore" }, at.Left, at.Top, 96, 32, () => RestoreChosen?.Invoke());
            Add(new StartItem { Kind = StartKind.Button, Text = "Discard" }, at.Left + 104, at.Top, 96, 32, () => DiscardChosen?.Invoke());
            top += narrow ? 96 : 60;
        }

        // ---- new documents
        var y = top;
        Say("New", heading, palette.Text, new Rectangle(left, y, leftWidth, 28));
        y += 40;
        var tile = (leftWidth - 36) / 4;
        var tiles = new[] { ("Blank document", (string?)null, "file"), ("Letter", "Letter", "left"), ("Memo", "Memo", "full"), ("Report", "Report", "styles") };
        for (var i = 0; i < tiles.Length; i++)
        {
            var (text, template, icon) = tiles[i];
            var made = Add(new StartItem { Kind = StartKind.Tile, Text = text, Icon = icon }, left + i * (tile + 12), y, tile, 150, () => NewChosen?.Invoke(template));
            if (i == 0) first = made;
        }

        y += 158;
        Add(new StartItem { Kind = StartKind.Link, Text = "All templates" }, left, y, 110, 28, () => TemplatesChosen?.Invoke());
        y += 50;

        // ---- keys
        Say("Keys", heading, palette.Text, new Rectangle(left, y, leftWidth, 28));
        y += 30;
        Say("Which keys do your hands know?", normal, palette.Muted, new Rectangle(left, y, leftWidth, 20));
        y += 26;
        var x = left;
        foreach (var (text, workspace, w) in new[] { ("Standard", Workspace.Standard, 86), ("Word-like", Workspace.WordLike, 90), ("Classic, blue screen", Workspace.Classic, 144) })
        {
            Add(new StartItem { Kind = StartKind.Button, Text = text, Chosen = keys == workspace }, x, y, w, 32, () => KeysChosen?.Invoke(workspace));
            x += w + 10;
        }

        y += 56;

        // ---- recent files
        var rightLeft = two ? left + width - RightColumn : left;
        var rightWidth = two ? RightColumn : width;
        var down = two ? top : y;
        Say("Open", heading, palette.Text, new Rectangle(rightLeft, down, rightWidth - 160, 28));
        Add(new StartItem { Kind = StartKind.Button, Text = "Browse for a file..." }, rightLeft + rightWidth - 150, down, 150, 30, () => BrowseChosen?.Invoke());
        down += 40;
        if (recent.Count == 0) Say("Files you open or save are listed here.", normal, palette.Muted, new Rectangle(rightLeft, down, rightWidth, 20));
        foreach (var file in recent)
        {
            var path = file.Path;
            Add(new StartItem
            {
                Kind = StartKind.File, Text = Path.GetFileName(path), Detail = Folder(path), Aside = When(file.Opened, false), Icon = "file",
            }, rightLeft, down, rightWidth, 58, () => OpenChosen?.Invoke(path));
            down += 62;
        }

        if (focused is not null) Items.FirstOrDefault(i => i.AccessibleName == focused)?.Focus();
    }

    // Today, yesterday or the date; with the time of day when it matters.
    private static string When(DateTime utc, bool time)
    {
        var at = utc.ToLocalTime();
        var days = (DateTime.Today - at.Date).Days;
        var day = days == 0 ? "today" : days == 1 ? "yesterday" : at.ToString(at.Year == DateTime.Today.Year ? "d MMMM" : "d MMMM yyyy", CultureInfo.CurrentCulture);
        if (time) return day + " " + at.ToString("HH:mm", CultureInfo.InvariantCulture);
        return char.ToUpper(day[0], CultureInfo.CurrentCulture) + day[1..];
    }

    // The last two folders are enough to tell files apart.
    private static string Folder(string path)
    {
        var parts = (Path.GetDirectoryName(path) ?? "").Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" / ", parts.TakeLast(2));
    }

    private void Say(string text, Font font, Color color, Rectangle place, Color? back = null)
    {
        var label = new Label { Text = text, Font = font, ForeColor = color, BackColor = back ?? palette.Desk, TextAlign = ContentAlignment.MiddleLeft };
        label.SetBounds(place.X, place.Y, place.Width, place.Height);
        Controls.Add(label);
    }

    private StartItem Add(StartItem item, int x, int y, int width, int height, Action chosen)
    {
        item.Palette = palette;
        item.AccessibleName = item.Detail is null ? item.Text : $"{item.Text}, {item.Detail}, {item.Aside}";
        item.SetBounds(x, y, width, height);
        item.Click += (_, _) => chosen();
        item.Typed += text => Typed?.Invoke(text);
        Controls.Add(item);
        return item;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        heading.Dispose();
        normal.Dispose();
    }
}

internal enum StartKind { Primary, Button, Link, Tile, File }

/// <summary>One thing to choose on the start page: a button that draws itself.</summary>
internal sealed class StartItem : Button
{
    private readonly Font font = new("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly Font name = new("Noto Sans", 14f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly Font small = new("Noto Sans", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private bool over;

    public StartKind Kind { get; init; }

    public string Icon { get; init; } = "";

    public string? Detail { get; init; }

    public string? Aside { get; init; }

    /// <summary>Gets whether it is the choice in force.</summary>
    public bool Chosen { get; init; }

    public Palette Palette { get; set; } = Palette.Light;

    public event Action<string>? Typed;

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        var text = string.IsNullOrEmpty(e.Text) ? e.KeyChar.ToString() : e.Text;
        // Space presses the button, as everywhere.
        if (e.Handled || text.Length == 0 || text == " " || char.IsControl(text[0])) return;
        e.Handled = true;
        Typed?.Invoke(text);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        over = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        over = false;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Palette;
        var g = e.Graphics;
        g.Clear(p.Desk);
        var fill = Kind switch
        {
            StartKind.Primary => p.Accent,
            StartKind.Link => over ? p.Hover : p.Desk,
            _ => Chosen ? p.AccentSoft : over ? p.Hover : p.Bar,
        };
        var card = new Rectangle(0, 0, Width - 1, Kind == StartKind.Tile ? Height - 26 : Height - 1);
        using (var back = new SolidBrush(fill)) g.FillRoundedRectangle(back, card.X, card.Y, card.Width, card.Height, 5);
        if (Kind != StartKind.Link && Kind != StartKind.Primary)
        {
            using var edge = new Pen(Chosen ? p.Accent : p.Line, 1);
            g.DrawRoundedRectangle(edge, card.X + 0.5f, card.Y + 0.5f, card.Width - 1, card.Height - 1, 5);
        }

        using var text = new SolidBrush(Kind == StartKind.Primary ? p.OnAccent : Kind == StartKind.Link ? p.Accent : p.Text);
        using var muted = new SolidBrush(p.Muted);
        switch (Kind)
        {
            case StartKind.Tile:
                Icons.Draw(g, Icon, (Width - 30) / 2f, (card.Height - 30) / 2f, 30, p.Accent);
                g.DrawRun(Text, font, text, 2, Height - 7);
                break;
            case StartKind.File:
                Icons.Draw(g, Icon, 16, (Height - 20) / 2f, 20, p.Accent);
                var aside = g.MeasureRunWidth(Aside ?? "", small);
                g.SetClip(new Rectangle(0, 0, Width - (int)aside - 24, Height));
                g.DrawRun(Text, name, text, 52, 25);
                g.DrawRun(Detail ?? "", small, muted, 52, 44);
                g.ResetClip();
                g.DrawRun(Aside ?? "", small, muted, Width - aside - 16, 34);
                break;
            case StartKind.Link:
                g.DrawRun(Text, font, text, 2, Height / 2f + 4.7f);
                break;
            default:
                g.DrawRun(Text, font, text, (Width - g.MeasureRunWidth(Text, font)) / 2, Height / 2f + 4.7f);
                break;
        }

        if (!Focused) return;
        using var ring = new Pen(Kind == StartKind.Primary ? p.Text : p.Accent, 2);
        g.DrawRoundedRectangle(ring, card.X + 1, card.Y + 1, card.Width - 2, card.Height - 2, 5);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            font.Dispose();
            name.Dispose();
            small.Dispose();
        }

        base.Dispose(disposing);
    }
}
