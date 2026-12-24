using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Controls;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP;

/// <summary>A command as the search shows it.</summary>
/// <param name="Name">The name macros use.</param>
/// <param name="Label">What the menu calls it.</param>
/// <param name="Path">The menu it is in.</param>
/// <param name="Key">Its key in the current workspace, or nothing.</param>
internal sealed record FoundCommand(string Name, string Label, string Path, string Key);

/// <summary>The box at the right of the menus that finds a command by typing part of its name, and the list under it.</summary>
internal sealed class CommandSearch : Control
{
    private const int Head = 40, Row = 30, Most = 9;
    private readonly TextBox box = new() { Left = 38, Top = 6, Height = 28, Font = new Font("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel) };
    private readonly Font font = new("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly Font small = new("Noto Sans", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly Func<IEnumerable<FoundCommand>> all;
    private Palette palette = Palette.Light;
    private List<FoundCommand> found = [];
    private int first;
    private int chosen;

    public CommandSearch(Func<IEnumerable<FoundCommand>> all)
    {
        this.all = all;
        Visible = false;
        TabStop = false;
        AccessibleName = "Search commands";
        box.AccessibleName = "Search commands";
        Controls.Add(box);
        box.TextChanged += (_, _) => Search();
        box.KeyDown += OnBoxKeyDown;
        box.LostFocus += (_, _) => { if (!Focused) Close(false); };
    }

    /// <summary>Raised with the command that was chosen.</summary>
    public event Action<string>? Chosen;

    /// <summary>Raised with the text to look for in the document instead.</summary>
    public event Action<string>? FindInDocument;

    /// <summary>Raised when the search is done with, before anything is run. Tells whether the focus should go back to the page.</summary>
    public event Action<bool>? Closed;

    /// <summary>Gets what was found, best first.</summary>
    public IReadOnlyList<FoundCommand> Found => found;

    /// <summary>Gets or sets what is looked for.</summary>
    public string Query { get => box.Text; set => box.Text = value; }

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

    // One more line than the commands, when there is text: to look for it in the document.
    private int Lines => found.Count + (box.Text.Trim().Length > 0 ? 1 : 0);

    public void Open()
    {
        box.Text = "";
        Search();
        Visible = true;
        BringToFront();
        box.Focus();
    }

    private void Close(bool backToPage)
    {
        if (!Visible) return;
        Visible = false;
        Closed?.Invoke(backToPage);
    }

    /// <summary>Finds the commands with every word of the text in their name, menu or macro name: first those whose name starts with it.</summary>
    public static List<FoundCommand> Match(IEnumerable<FoundCommand> commands, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [.. commands];   // as the menus have them
        var words = text.Split([' ', '>'], StringSplitOptions.RemoveEmptyEntries);
        const StringComparison Same = StringComparison.CurrentCultureIgnoreCase;
        int Rank(FoundCommand c)
        {
            if (!words.All(w => c.Label.Contains(w, Same) || c.Path.Contains(w, Same) || c.Name.Contains(w, Same))) return -1;
            if (c.Label.StartsWith(text.Trim(), Same)) return 0;
            if (words.All(w => c.Label.Split(' ').Any(l => l.StartsWith(w, Same)))) return 1;
            return words.All(w => c.Label.Contains(w, Same)) ? 2 : 3;
        }

        return [.. commands.Select(c => (Command: c, Rank: Rank(c))).Where(c => c.Rank >= 0).OrderBy(c => c.Rank).ThenBy(c => c.Command.Label, StringComparer.CurrentCultureIgnoreCase).Select(c => c.Command)];
    }

    private void Search()
    {
        found = Match(all(), box.Text);
        first = chosen = 0;
        Height = Head + Math.Clamp(Lines, 1, Most) * Row + 7;
        Invalidate();
    }

    private void Step(int by)
    {
        if (Lines == 0) return;
        chosen = Math.Clamp(chosen + by, 0, Lines - 1);
        first = Math.Clamp(first, Math.Max(0, chosen - Most + 1), chosen);
        Invalidate();
    }

    private void Choose()
    {
        if (chosen >= Lines) return;
        var (command, text) = (chosen < found.Count ? found[chosen] : null, box.Text.Trim());
        Close(true);
        if (command is not null) Chosen?.Invoke(command.Name);
        else FindInDocument?.Invoke(text);
    }

    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down: Step(1); break;
            case Keys.Up: Step(-1); break;
            case Keys.PageDown: Step(Most); break;
            case Keys.PageUp: Step(-Most); break;
            case Keys.Enter: Choose(); break;
            case Keys.Escape: Close(true); break;
            default: return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        box.Width = Math.Max(40, Width - 48);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Y < Head || first + (e.Y - Head) / Row is var at && (at >= Lines || at == chosen)) return;
        chosen = at;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Y < Head || first + (e.Y - Head) / Row is var at && at >= Lines) return;
        chosen = at;
        Choose();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        first = Math.Clamp(first - Math.Sign(e.Delta) * 3, 0, Math.Max(0, Lines - Most));
        chosen = Math.Clamp(chosen, first, first + Most - 1);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var line = new Pen(palette.Line, 1);
        using var edge = new Pen(palette.Edge, 1);
        using var text = new SolidBrush(palette.Text);
        using var muted = new SolidBrush(palette.Muted);
        using var soft = new SolidBrush(palette.AccentSoft);
        Icons.Draw(g, "find", 13, 12, 16, palette.Accent);
        if (Lines == 0) g.DrawRun("Type part of a command's name", font, muted, 14, Head + 20);
        for (var i = first; i < Math.Min(Lines, first + Most); i++)
        {
            float y = Head + (i - first) * Row, middle = y + Row / 2f;
            if (i == chosen) g.FillRoundedRectangle(soft, 5, y, Width - 10, Row - 1, 5);
            if (i == found.Count)
            {
                g.DrawLine(line, 8, y - 0.5f, Width - 8, y - 0.5f);
                g.DrawRun("Find \"" + box.Text.Trim() + "\" in the document", font, text, 14, middle + 4.7f);
                continue;
            }

            var c = found[i];
            g.DrawRun(c.Label, font, text, 14, middle + 4.7f);
            var keyWidth = g.MeasureRunWidth(c.Key, small);
            g.DrawRun(c.Key, small, muted, Width - 14 - keyWidth, middle + 4.3f);
            var pathAt = 14 + g.MeasureRunWidth(c.Label, font) + 14;
            if (pathAt + g.MeasureRunWidth(c.Path, small) < Width - 28 - keyWidth) g.DrawRun(c.Path, small, muted, pathAt, middle + 4.3f);
        }

        g.DrawRectangle(edge, 0.5f, 0.5f, Width - 1, Height - 1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            font.Dispose();
            small.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>What is at the right of the menus while the search is closed: a click opens it.</summary>
internal sealed class CommandSearchButton : Control
{
    private readonly Font font = new("Noto Sans", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private Palette palette = Palette.Light;

    public CommandSearchButton()
    {
        TabStop = false;
        Height = 27;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = "Search commands";
    }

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

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var field = new SolidBrush(palette.Field);
        using var edge = new Pen(palette.Edge, 1);
        using var muted = new SolidBrush(palette.Muted);
        g.FillRoundedRectangle(field, 0, 0, Width, Height, 5);
        g.DrawRoundedRectangle(edge, 0.5f, 0.5f, Width - 1, Height - 1, 5);
        Icons.Draw(g, "find", 9, 6, 14, palette.Muted);
        g.DrawRun("Search commands", font, muted, 31, 17.8f);
        const string Key = "Ctrl+Shift+P";
        var w = g.MeasureRunWidth(Key, font);
        if (Width > 230) g.DrawRun(Key, font, muted, Width - 12 - w, 17.8f);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) font.Dispose();
        base.Dispose(disposing);
    }
}
