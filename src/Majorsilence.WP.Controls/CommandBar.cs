using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Automation;
using Majorsilence.Forms.Drawing;
using Color = System.Drawing.Color;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>Something on a <see cref="CommandBar"/>.</summary>
public sealed class CommandBarItem
{
    /// <summary>Gets the icon (see <see cref="Icons"/>), if it has one.</summary>
    public string? Icon { get; init; }

    /// <summary>Gets what the item is called, for its tip and for screen readers.</summary>
    public string Name { get; init; } = "";

    /// <summary>Gets the text beside the icon, if it is shown.</summary>
    public string? Label { get; init; }

    /// <summary>Gets whether the text is left out when the bar is too narrow for everything.</summary>
    public bool LabelIfRoom { get; init; }

    /// <summary>Gets what pressing it does.</summary>
    public Action? Press { get; init; }

    /// <summary>Gets the menu it opens instead.</summary>
    public Func<ContextMenuStrip>? Menu { get; init; }

    /// <summary>Gets the control shown in its place, such as a list of fonts.</summary>
    public Control? Host { get; init; }

    /// <summary>Gets what has to be worked on for it to be there (see <see cref="CommandBar.Context"/>), or null for always.</summary>
    public string? Context { get; init; }

    /// <summary>Gets whether it goes at the right end.</summary>
    public bool AtRight { get; init; }

    /// <summary>Gets or sets the tip, which can say more than the name.</summary>
    public string Tip { get; set; } = "";

    /// <summary>Gets or sets whether it is on.</summary>
    public bool Checked { get; set; }

    /// <summary>Gets or sets whether it can be pressed.</summary>
    public bool Enabled { get; set; } = true;

    internal string? ShownLabel { get; set; }
    internal bool IsButton => Press is not null || Menu is not null;
    internal bool IsTitle => !IsButton && Host is null && Label is not null;
    internal bool IsLine => !IsButton && Host is null && Label is null;

    /// <summary>Gets where it is on the bar; empty when there is no room for it.</summary>
    public Rectangle Bounds { get; internal set; }
}

/// <summary>
/// One row of icon buttons, menus and lists. What does not fit goes into a menu at the end. With the focus, Left and Right
/// move, Enter and Space press, and Esc leaves.
/// </summary>
public class CommandBar : Control, IAutomationStateProvider
{
    private const int Edge = 8, ButtonHeight = 30, IconSize = 18;
    private readonly List<CommandBarItem> items = [];
    private readonly Font font = new("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly ToolTip tips = new();
    private readonly CommandBarItem more;
    private readonly Font bold = new("Noto Sans", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
    private Palette palette = Palette.Light;
    private string context = "";
    private CommandBarItem? hover;
    private CommandBarItem? current;
    private CommandBarItem? tipped;
    private CommandBarItem? pressed;

    /// <summary>Creates an empty bar.</summary>
    public CommandBar()
    {
        Height = 42;
        TabStop = false;
        BackColor = palette.Bar;
        AccessibleRole = AccessibleRole.ToolBar;
        AccessibleName = "Command bar";
        more = new CommandBarItem { Icon = "more", Name = "More commands", Tip = "More commands", Menu = HiddenItems };
    }

    /// <summary>Raised when Esc is pressed on the bar, or a button was pressed: the focus belongs elsewhere.</summary>
    public event EventHandler? LeaveRequested;

    /// <summary>Gets the items, in order.</summary>
    public IReadOnlyList<CommandBarItem> Items => [.. items.Where(Belongs)];

    /// <summary>Gets or sets what is being worked on; only the items for that and those for everything are shown.</summary>
    public string Context
    {
        get => context;
        set
        {
            if (context == value) return;
            context = value;
            hover = pressed = current = null;
            Arrange();
        }
    }

    private bool Belongs(CommandBarItem item) => item.Context is null || item.Context == context;

    /// <summary>Gets the items there was no room for.</summary>
    public IReadOnlyList<CommandBarItem> Hidden => [.. items.Where(i => Belongs(i) && !i.IsLine && !i.IsTitle && i.Bounds.IsEmpty)];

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

    /// <summary>Adds an item.</summary>
    public CommandBarItem Add(CommandBarItem item)
    {
        items.Add(item);
        if (item.Host is { } host)
        {
            host.AccessibleName = item.Name;
            Controls.Add(host);
        }

        return item;
    }

    /// <summary>Adds a dividing line.</summary>
    public void AddLine() => items.Add(new CommandBarItem());

    /// <inheritdoc />
    string? IAutomationStateProvider.AutomationValue => current?.Name;

    /// <inheritdoc />
    IReadOnlyDictionary<string, string> IAutomationStateProvider.AutomationState
        => current is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["checked"] = current.Checked ? "true" : "false", ["enabled"] = current.Enabled ? "true" : "false" };

    // ---- places ----------------------------------------------------------------------------------------------------

    private int WidthOf(CommandBarItem item)
    {
        if (item.Host is { } host) return host.Width + 4;
        if (item.IsLine) return 13;
        if (item.IsTitle)
        {
            using var picture = new Bitmap(1, 1);
            using var measure = Graphics.FromImage(picture);
            return (int)Math.Ceiling(measure.MeasureRunWidth(item.Label!, bold)) + 14;
        }

        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        var text = item.ShownLabel is { } label ? (int)Math.Ceiling(g.MeasureRunWidth(label, font)) + 4 : 0;
        return (item.Icon is null ? 8 : 32) + text + (item.Menu is not null && item != more ? 18 : item.ShownLabel is null ? 0 : 4) + 2;
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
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
        if (more is null) return;   // the base class can lay out before the constructor is done
        var here = items.Where(Belongs).ToList();
        foreach (var item in items.Where(i => !Belongs(i)))
        {
            item.Bounds = Rectangle.Empty;
            item.Host?.Visible = false;
        }

        foreach (var item in here) item.ShownLabel = item.Label;
        if (here.Sum(WidthOf) > Width - 2 * Edge)
            foreach (var item in here.Where(i => i.LabelIfRoom)) item.ShownLabel = null;
        var right = Width - Edge;
        foreach (var item in here.Where(i => i.AtRight).Reverse())
        {
            var w = WidthOf(item);
            right -= w;
            Place(item, right, w);
        }

        var left = here.Where(i => !i.AtRight).ToList();
        var fits = left.Sum(WidthOf) <= right - Edge;
        var room = fits ? right : right - WidthOf(more);
        var x = Edge;
        var full = false;
        foreach (var item in left)
        {
            var w = WidthOf(item);
            full |= x + w > room;
            Place(item, full ? -1 : x, w);
            if (!full) x += w;
        }

        // A line with nothing after it divides nothing.
        if (full && left.LastOrDefault(i => !i.Bounds.IsEmpty) is { IsLine: true } last) last.Bounds = Rectangle.Empty;
        more.Bounds = Rectangle.Empty;
        if (!fits) Place(more, x, WidthOf(more));
        Invalidate();
    }

    private void Place(CommandBarItem item, int x, int width)
    {
        item.Bounds = x < 0 ? Rectangle.Empty : new Rectangle(x, (Height - ButtonHeight) / 2, width - 2, ButtonHeight);
        if (item.Host is not { } host) return;
        host.Visible = x >= 0;
        if (x >= 0) host.Location = new Point(x, (Height - host.Height) / 2);
    }

    private IEnumerable<CommandBarItem> Buttons => items.Append(more).Where(i => i.IsButton && !i.Bounds.IsEmpty).OrderBy(i => i.Bounds.X);

    // The items without room, as a menu. A list cannot go in a menu; its settings are in the menu bar too.
    private ContextMenuStrip HiddenItems()
    {
        var menu = new ContextMenuStrip();
        foreach (var item in Hidden.Where(i => i.IsButton))
        {
            var entry = new ToolStripMenuItem(item.Label ?? item.Name) { Checked = item.Checked, Enabled = item.Enabled };
            if (item.Menu is { } sub)
            {
                foreach (var inner in sub().Items.OfType<ToolStripItem>().ToList()) entry.DropDownItems.Add(inner);
            }
            else entry.Click += (_, _) => item.Press!();

            menu.Items.Add(entry);
        }

        return menu;
    }

    // ---- painting --------------------------------------------------------------------------------------------------

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var line = new Pen(palette.Line, 1);
        foreach (var item in items.Append(more).Where(i => !i.Bounds.IsEmpty && i.Host is null))
        {
            var b = item.Bounds;
            if (item.IsLine)
            {
                g.DrawLine(line, b.X + 5.5f, b.Y + 4, b.X + 5.5f, b.Bottom - 4);
                continue;
            }

            if (item.Checked || (item == hover && item.Enabled))
            {
                using var fill = new SolidBrush(item.Checked ? palette.AccentSoft : palette.Hover);
                g.FillRoundedRectangle(fill, b.X, b.Y, b.Width, b.Height, 5);
            }

            if (Focused && item == current)
            {
                using var ring = new Pen(palette.Accent, 2);
                g.DrawRoundedRectangle(ring, b.X + 1, b.Y + 1, b.Width - 2, b.Height - 2, 4);
            }

            if (item.IsTitle)
            {
                using var accent = new SolidBrush(palette.Accent);
                g.DrawRun(item.Label!, bold, accent, b.X + 4, b.Y + b.Height / 2f + 4.7f);
                continue;
            }

            var color = !item.Enabled ? palette.Mark : item.Checked ? palette.Accent : palette.Text;
            var x = b.X + 7f;
            if (item.Icon is { } icon)
            {
                Icons.Draw(g, icon, x, b.Y + (b.Height - IconSize) / 2f, IconSize, color);
                x += IconSize + 7;
            }

            using var brush = new SolidBrush(color);
            if (item.ShownLabel is { } label) g.DrawRun(label, font, brush, x, b.Y + b.Height / 2f + 4.7f);
            if (item.Menu is not null && item != more)
            {
                using var arrow = new SolidBrush(palette.Muted);
                float ax = b.Right - 14, ay = b.Y + b.Height / 2f;
                g.FillPolygon(arrow, [new PointF(ax, ay - 2), new PointF(ax + 8, ay - 2), new PointF(ax + 4, ay + 2.5f)]);
            }
        }

        g.DrawLine(line, 0, Height - 0.5f, Width, Height - 0.5f);
    }

    // ---- mouse and keys --------------------------------------------------------------------------------------------

    private CommandBarItem? At(Point p) => Buttons.FirstOrDefault(i => i.Bounds.Contains(p));

    private void Run(CommandBarItem item)
    {
        if (!item.Enabled) return;
        if (item.Menu is { } menu) menu().Show(this, new Point(item.Bounds.X, item.Bounds.Bottom + 2));
        else
        {
            item.Press!();
            LeaveRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var at = At(e.Location);
        if (at == hover) return;
        hover = at;
        if (at != tipped)
        {
            tipped = at;
            tips.SetToolTip(this, at?.Tip ?? "");
        }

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
        pressed = e.Button == MouseButtons.Left ? At(e.Location) : null;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        // Released somewhere else is a change of mind.
        var item = pressed;
        pressed = null;
        if (item is not null && At(e.Location) == item) Run(item);
    }

    /// <summary>Gives the bar the focus, on its first button or where it was last.</summary>
    public void EnterBar()
    {
        if (current is null || !Buttons.Contains(current)) current = Buttons.FirstOrDefault();
        Focus();
        Invalidate();
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.Down or Keys.Enter or Keys.Escape || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var buttons = Buttons.ToList();
        if (buttons.Count == 0) return;
        var at = Math.Max(0, buttons.FindIndex(b => b == current));
        switch (e.KeyCode)
        {
            case Keys.Left: at = (at + buttons.Count - 1) % buttons.Count; break;
            case Keys.Right: at = (at + 1) % buttons.Count; break;
            case Keys.Home: at = 0; break;
            case Keys.End: at = buttons.Count - 1; break;
            case Keys.Enter or Keys.Space: Run(buttons[at]); break;
            case Keys.Down when buttons[at].Menu is not null: Run(buttons[at]); break;
            case Keys.Escape: LeaveRequested?.Invoke(this, EventArgs.Empty); break;
            default: return;
        }

        current = buttons[at];
        e.Handled = true;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            font.Dispose();
            bold.Dispose();
            tips.Dispose();
        }

        base.Dispose(disposing);
    }
}
