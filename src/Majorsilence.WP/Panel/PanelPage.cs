using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP;

/// <summary>
/// A page of the side panel. The document can change while a page is open, so a page that keeps places in the text moves them
/// in <see cref="DocumentEdited(DocumentChange)"/> and shows what there is now in <see cref="Sync"/>.
/// </summary>
internal abstract class PanelPage : Panel
{
    internal const int Edge = 16, Inside = 260;
    private readonly Font small = new("Noto Sans", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly Font normal = new("Noto Sans", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly HashSet<Control> strong = [];
    private readonly HashSet<Button> primary = [];
    private int y = 12;

    protected PanelPage(DocumentView view)
    {
        View = view;
        AutoScroll = true;
    }

    protected DocumentView View { get; }

    /// <summary>Gets the control that takes the focus when the page is opened.</summary>
    public abstract Control First { get; }

    /// <summary>Starts the page's work.</summary>
    /// <param name="byCommand">Whether a command asked for this page, not a click on its tab.</param>
    public virtual void Opened(bool byCommand) => Sync();

    /// <summary>Called when another document is shown.</summary>
    public virtual void DocumentShown() { }

    /// <summary>Called while the document changes, before the page may look at it.</summary>
    public virtual void DocumentEdited(DocumentChange change) { }

    /// <summary>Called when the document, the selection or a setting may have changed, while the page is shown.</summary>
    public virtual void Sync() { }

    /// <summary>Called when the panel is closed.</summary>
    public virtual void Closed() { }

    /// <summary>Does what Enter does in a field or list. Returns whether it does anything there.</summary>
    public virtual bool PressEnter(Control field, bool shift) => false;

    /// <summary>Gets where a place in the text is after a change.</summary>
    public static int Moved(int place, DocumentChange change)
        => change.Index + change.Removed <= place ? place + change.Inserted - change.Removed
            : change.Index < place ? change.Index + change.Inserted
            : place;

    /// <summary>Gets whether a change was in a stretch of text or right at its end, where typing makes a word longer.</summary>
    public static bool Touches(int start, int end, DocumentChange change)
        => change.Index <= end && change.Index + change.Removed > start;

    // ---- layout: from the top down, all as wide as the panel ---------------------------------------------------------

    private T Put<T>(T control, int height, int gap) where T : Control
    {
        control.SetBounds(Edge, y, Inside, height);
        y += height + gap;
        if (control is not Label) control.Font = normal;
        Controls.Add(control);
        return control;
    }

    protected Label Note(string text, int height = 18, int gap = 4) => Put(new Label { Text = text, Font = small }, height, gap);

    protected Label Strong(string text, float size, int height, int gap = 2)
    {
        var label = Put(new Label { Text = text, Font = new Font("Noto Sans", size, FontStyle.Bold, GraphicsUnit.Pixel) }, height, gap);
        strong.Add(label);
        return label;
    }

    protected TextBox Field(string label, int height = 28)
    {
        Note(label);
        return Put(new TextBox { AccessibleName = label, Multiline = height > 28 }, height, 10);
    }

    protected ComboBox Choice(string label)
    {
        Note(label);
        return Put(new ComboBox { AccessibleName = label, DropDownStyle = ComboBoxStyle.DropDownList }, 28, 10);
    }

    protected ListBox List(string label, int height, bool showLabel = true)
    {
        if (showLabel) Note(label);
        return Put(new ListBox { AccessibleName = label, ItemHeight = 26 }, height, 10);
    }

    protected CheckBox Check(string text) => Put(new CheckBox { Text = text }, 24, 4);

    protected void Gap(int height) => y += height;

    /// <summary>Puts a control of the page's own in the line.</summary>
    protected void Add(Control control, int height) => Put(control, height, 10);

    /// <summary>Puts one or two buttons in a line. Only the first of the page can be the one that stands out.</summary>
    protected Button[] Buttons(bool first, params (string Text, Action Press)[] all)
    {
        var width = (Inside - 12 * (all.Length - 1)) / all.Length;
        var made = new Button[all.Length];
        for (var i = 0; i < all.Length; i++)
        {
            var press = all[i].Press;
            made[i] = new Button { Text = all[i].Text, Font = normal };
            made[i].SetBounds(Edge + i * (width + 12), y, width, 30);
            made[i].Click += (_, _) => press();
            Controls.Add(made[i]);
        }

        if (first) primary.Add(made[0]);
        y += 38;
        return made;
    }

    // ---- colours -----------------------------------------------------------------------------------------------------

    /// <summary>Gives the page the colours that the theme does not.</summary>
    public void ApplyPalette(Palette p)
    {
        BackColor = p.Bar;
        foreach (Control c in Controls)
        {
            if (c is Label or CheckBox) c.BackColor = p.Bar;
            if (c is Label) c.ForeColor = strong.Contains(c) ? p.Text : p.Muted;
            if (c is StyleList styles) styles.Palette = p;
        }

        foreach (var style in primary.SelectMany(b => new[] { b.Style, b.StyleHover }))
        {
            style.BackgroundColor = p.Accent;
            style.ForegroundColor = p.OnAccent;
        }

        Invalidate(true);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        small.Dispose();
        normal.Dispose();
    }
}
