using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Automation;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Font = Majorsilence.Forms.Drawing.Font;
using FontStyle = Majorsilence.Forms.Drawing.FontStyle;

namespace Majorsilence.WP;

/// <summary>The named styles, each shown in its own look: apply one, save the formatting at the caret as one, or delete one.</summary>
internal sealed class StylesPage : PanelPage
{
    private readonly Action<string, object[]> say;
    private readonly TextBox name;
    private readonly StyleList list = new();

    public StylesPage(DocumentView view, Action<string, object[]> say) : base(view)
    {
        this.say = say;
        name = Field("Name");
        Buttons(true, ("Apply", Apply), ("Save", Save));
        Buttons(false, ("Delete", Delete));
        Add(list, 10);
        list.Chosen += () => name.Text = list.SelectedName ?? "";
        list.Activated += Apply;
    }

    public override Control First => list;

    internal StyleList StyleNames => list;

    internal TextBox NameBox => name;

    public void Apply()
    {
        if (name.Text.Trim() is { Length: > 0 } style && View.Document.Styles.ContainsKey(style)) View.ApplyStyle(style);
        Sync();
    }

    private void Save()
    {
        if (name.Text.Trim() is { Length: > 0 } style) say("SaveStyle", [style]);
        Sync();
        list.Select(name.Text.Trim());
    }

    private void Delete()
    {
        if (name.Text.Trim() is { Length: > 0 } style && View.Document.Styles.ContainsKey(style)) say("DeleteStyle", [style]);
        Sync();
    }

    public override void DocumentShown() => Sync();

    public override bool PressEnter(Control field, bool shift)
    {
        if (field == list) Apply();
        else if (field == name) Save();
        else return false;
        return true;
    }

    public override void Sync()
    {
        list.Show(View.Document.Styles);
        list.Height = list.FullHeight;
        if (list.SelectedName is null && name.Text.Length == 0 && View.Document.Styles.Count > 0) list.Select(View.Document.Styles.Keys.First());
    }
}

/// <summary>The names of the styles, each drawn as its text would look.</summary>
internal sealed class StyleList : Control, IAutomationStateProvider
{
    private const int Row = 34;
    private readonly List<(string Name, TextState Look, Font Font)> rows = [];
    private Palette palette = Palette.Light;
    private int selected = -1;

    public StyleList()
    {
        TabStop = true;
        AccessibleName = "Styles";
        AccessibleRole = AccessibleRole.List;
    }

    public event Action? Chosen;

    public event Action? Activated;

    public IReadOnlyList<string> Names => [.. rows.Select(r => r.Name)];

    public string? SelectedName => selected >= 0 && selected < rows.Count ? rows[selected].Name : null;

    public int FullHeight => Math.Max(Row, rows.Count * Row);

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

    string? IAutomationStateProvider.AutomationValue => SelectedName;

    IReadOnlyDictionary<string, string> IAutomationStateProvider.AutomationState
        => new Dictionary<string, string> { ["styles"] = string.Join(", ", Names) };

    public void Show(IDictionary<string, TextState> styles)
    {
        var was = SelectedName;
        Clear();
        foreach (var (name, look) in styles)
        {
            var style = (look.Has(Attr.Bold) ? FontStyle.Bold : FontStyle.Regular) | (look.Has(Attr.Italic) ? FontStyle.Italic : FontStyle.Regular)
                        | (look.Has(Attr.Underline) ? FontStyle.Underline : FontStyle.Regular);
            rows.Add((name, look, new Font(look.FontName, (float)Math.Clamp(look.FontSize * 4 / 3, 11, 24), style, GraphicsUnit.Pixel)));
        }

        selected = rows.FindIndex(r => r.Name == was);
        Invalidate();
    }

    public void Select(string name)
    {
        var at = rows.FindIndex(r => r.Name == name);
        if (at < 0) return;
        selected = at;
        Invalidate();
        Chosen?.Invoke();
    }

    public void Step(int by)
    {
        if (rows.Count > 0) Select(rows[Math.Clamp(selected + by, 0, rows.Count - 1)].Name);
    }

    public Rectangle RowBounds(int row) => new(0, row * Row, Width, Row);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(palette.Bar);
        using var text = new SolidBrush(palette.Text);
        using var chosen = new SolidBrush(palette.Hover);
        for (var i = 0; i < rows.Count; i++)
        {
            var r = RowBounds(i);
            if (i == selected) g.FillRoundedRectangle(chosen, r.X, r.Y + 1, r.Width - 1, r.Height - 2, 4);
            g.DrawRun(rows[i].Name, rows[i].Font, text, 8, r.Y + Row / 2f + rows[i].Font.Size / 3);
        }

        if (!Focused || selected < 0) return;
        using var ring = new Pen(palette.Accent, 1);
        g.DrawRoundedRectangle(ring, 0.5f, selected * Row + 1.5f, Width - 2, Row - 4, 4);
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

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || e.Y < 0 || e.Y / Row >= rows.Count) return;
        Focus();
        Select(rows[e.Y / Row].Name);
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        if (SelectedName is not null) Activated?.Invoke();
    }

    private void Clear()
    {
        foreach (var row in rows) row.Font.Dispose();
        rows.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Clear();
        base.Dispose(disposing);
    }
}
