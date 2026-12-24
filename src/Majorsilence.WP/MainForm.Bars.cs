using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    private readonly ComboBox styleBox = List(112);
    private readonly ComboBox fontBox = List(140);
    private readonly ComboBox sizeBox = List(58);
    private CommandBarItem boldButton = null!;
    private CommandBarItem italicButton = null!;
    private CommandBarItem underlineButton = null!;
    private CommandBarItem undoButton = null!;
    private CommandBarItem redoButton = null!;
    private CommandBarItem revealButton = null!;
    private readonly List<CommandBarItem> justifyButtons = [];
    private ToolStripStatusLabel documentLabel = null!;
    private ToolStripStatusLabel modeLabel = null!;
    private ToolStripStatusLabel positionLabel = null!;
    private ToolStripStatusLabel zoomLabel = null!;

    private static ComboBox List(int width) => new() { Width = width, Height = 28, TabStop = false, Font = new Majorsilence.Forms.Drawing.Font("Noto Sans", 13f, Majorsilence.Forms.Drawing.FontStyle.Regular, Majorsilence.Forms.Drawing.GraphicsUnit.Pixel) };

    // A button for a command; its tip says which key does the same in the current workspace.
    private CommandBarItem Button(string icon, string name, string command, string? label = null, bool atRight = false, bool labelIfRoom = false)
    {
        var item = bar.Add(new CommandBarItem { Icon = icon, Name = name, Label = label, AtRight = atRight, LabelIfRoom = labelIfRoom, Press = () => RunCommand(command) });
        hints.Add((item, name, command));
        return item;
    }

    // A menu of commands, as they are in the menu bar; null is a line.
    private ContextMenuStrip CommandMenu(params string?[] names)
    {
        var result = new ContextMenuStrip();
        foreach (var name in names)
        {
            if (name is null) { result.Items.Add(new ToolStripSeparator()); continue; }
            var command = commands[name];
            var item = new ToolStripMenuItem(command.Item?.Text ?? command.Label)
            {
                Checked = command.Item?.Checked ?? false, Enabled = command.Item?.Enabled ?? true, ShortcutKeyDisplayString = command.Item?.ShortcutKeyDisplayString ?? "",
            };
            item.Click += (_, _) => RunCommand(name);
            result.Items.Add(item);
        }

        return result;
    }

    private void Drop(string? icon, string name, string? label, params string?[] names)
        => bar.Add(new CommandBarItem { Icon = icon, Name = name, Label = label, Tip = name, Menu = () => CommandMenu(names) });

    // Choosing from a list, or Enter after typing in it, puts it into effect; Esc goes back to the page.
    private void AddList(ComboBox list, string name, Action<string> apply)
    {
        void Use(string? text)
        {
            if (updatingBars || string.IsNullOrWhiteSpace(text)) return;
            apply(text.Trim());
            view.Focus();
            UpdateBars();
        }

        list.SelectionChangeCommitted += (_, _) => Use(list.SelectedItem as string);   // not when the text happens to be one of the list while it is typed
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) Use(list.Text);
            else if (e.KeyCode == Keys.Escape) { view.Focus(); UpdateBars(); }
            else return;
            e.Handled = true;
        };
        bar.Add(new CommandBarItem { Name = name, Host = list });
    }

    // Shows a value in a list without choosing it. One that is not in the list leaves nothing chosen, so that any line can be.
    private static void Display(ComboBox list, string text)
    {
        if (list.Text == text) return;
        if (!list.Items.Contains(text)) list.SelectedIndex = -1;
        list.Text = text;
    }

    private void BuildBar()
    {
        Button("save", "Save", "File.Save");
        undoButton = Button("undo", "Undo", "Edit.Undo");
        redoButton = Button("redo", "Redo", "Edit.Redo");
        bar.AddLine();

        AddList(styleBox, "Style", name => { if (view.Document.Styles.ContainsKey(name)) view.ApplyStyle(name); });
        foreach (var f in new[] { "Times New Roman", "Arial", "Courier New", "Liberation Serif", "Liberation Sans", "DejaVu Serif", "DejaVu Sans", "Georgia", "Verdana" }) fontBox.Items.Add(f);
        AddList(fontBox, "Font", SetFont);
        foreach (var n in new[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72 }) sizeBox.Items.Add(n.ToString(System.Globalization.CultureInfo.InvariantCulture));
        AddList(sizeBox, "Font size", text =>
        {
            if (double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var points) && points is >= 1 and <= 400) SetFontSize(points);
        });
        bar.AddLine();

        boldButton = Button("bold", "Bold", "Font.Bold");
        italicButton = Button("italic", "Italic", "Font.Italic");
        underlineButton = Button("underline", "Underline", "Font.Underline");
        Drop(null, "More text formatting", "More", "Font.DoubleUnderline", "Font.Strikeout", "Font.Superscript", "Font.Subscript", "Font.SmallCaps", "Font.Redline", null, "Format.CopyFormat", "Format.ApplyFormat", null, "Format.Font");
        bar.AddLine();

        foreach (var (icon, name, command) in new[]
                 {
                     ("left", "Left justification", "Justify.Left"), ("center", "Center", "Justify.Center"),
                     ("right", "Right justification", "Justify.Right"), ("full", "Full justification", "Justify.Full"),
                 })
            justifyButtons.Add(Button(icon, name, command));
        bar.AddLine();

        Button("bullets", "Bullets", "Insert.Bullets");
        Button("numbers", "Numbering", "Insert.Numbering");
        Drop("spacing", "Line spacing", null, "Spacing.Single", "Spacing.OneAndHalf", "Spacing.Double");
        bar.AddLine();
        Drop("plus", "Insert", "Insert", "Insert.Table", "Insert.Image", "Insert.TextBox", "Insert.Equation", "Insert.FormField", "Insert.HorizontalLine", "Insert.Symbol", null,
            "Insert.Date", "Insert.PageBreak", "Insert.ColumnBreak", null, "Insert.Footnote", "Insert.Endnote", "Insert.PageNumber", "Insert.HeaderA", "Insert.FooterA");

        revealButton = Button("codes", "Reveal Codes", "View.RevealCodes", "Reveal Codes", true, true);
        bar.LeaveRequested += (_, _) => view.Focus();
    }

    // The style whose formatting the text has, or nothing: documents keep the formatting of a style, not its name.
    private string StyleOf(TextState state)
        => view.Document.Styles.FirstOrDefault(s => s.Value is var f && f.FontName == state.FontName && Math.Abs(f.FontSize - state.FontSize) < 0.05 && f.Attributes == state.Attributes
            && f.Color == state.Color && f.Justification == state.Justification && Math.Abs(f.LineSpacing - state.LineSpacing) < 0.005).Key ?? "";

    private void BuildAppBar()
    {
        documentLabel = new ToolStripStatusLabel("Document1") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        modeLabel = new ToolStripStatusLabel("Insert") { AutoSize = false, Width = 70 };
        positionLabel = new ToolStripStatusLabel("Pg 1 Ln 1.00\" Pos 1.00\"") { AutoSize = false, Width = 210, TextAlign = ContentAlignment.MiddleRight };
        zoomLabel = new ToolStripStatusLabel("100%") { AutoSize = false, Width = 60, TextAlign = ContentAlignment.MiddleRight, ToolTipText = "Zoom" };
        zoomLabel.Click += (_, _) => ZoomMenu().Show(appBar, new Point(Math.Max(0, appBar.Width - 170), 0));
        appBar.Items.Add(documentLabel);
        appBar.Items.Add(modeLabel);
        appBar.Items.Add(positionLabel);
        appBar.Items.Add(zoomLabel);
    }

    private ContextMenuStrip ZoomMenu() => CommandMenu("Zoom.50", "Zoom.75", "Zoom.100", "Zoom.150", "Zoom.200", null, "Zoom.PageWidth", "Zoom.FullPage");

    /// <summary>Brings the toolbars, menus and application bar in line with the caret and selection.</summary>
    private void UpdateBars()
    {
        if (view is null || positionLabel is null) return;
        updatingBars = true;
        try
        {
            var state = view.StateAtCaret;
            var (s, e) = view.Selection;
            // With a selection, the formatting shown is that of its first character, after the codes in front of it.
            var at = s;
            while (at < e && !view.Document[at].IsChar) at++;
            if (at < e) state = view.Document.StateAt(at);
            boldButton.Checked = state.Has(Attr.Bold);
            italicButton.Checked = state.Has(Attr.Italic);
            underlineButton.Checked = state.Has(Attr.Underline);
            if (boldItem is not null) boldItem.Checked = boldButton.Checked;
            if (italicItem is not null) italicItem.Checked = italicButton.Checked;
            if (underlineItem is not null) underlineItem.Checked = underlineButton.Checked;
            Display(fontBox, state.FontName);
            Display(sizeBox, Math.Round(state.FontSize, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
            if (!styleBox.Items.Cast<string>().SequenceEqual(view.Document.Styles.Keys))
            {
                styleBox.Items.Clear();
                foreach (var name in view.Document.Styles.Keys) styleBox.Items.Add(name);
            }

            Display(styleBox, StyleOf(state));
            for (var i = 0; i < justifyButtons.Count; i++) justifyButtons[i].Checked = (int)state.Justification == i;
            for (var i = 0; i < justifyItems.Count; i++) justifyItems[i].Checked = (int)state.Justification == (i == 4 ? 4 : i);
            zoomLabel.Text = Math.Round(view.Zoom * 100).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";

            draftItem!.Checked = view.Mode == ViewMode.Draft;
            pageItem!.Checked = view.Mode == ViewMode.Page;
            quickCorrectItem!.Checked = view.QuickCorrectEnabled;
            spellItem!.Checked = view.SpellCheckAsYouGo;
            twoPagesItem!.Checked = view.Mode == ViewMode.TwoPages;
            revealItem!.Checked = revealVisible;
            rulerItem!.Checked = ruler.Visible;
            guidelinesItem!.Checked = view.ShowGuidelines;
            shadowItem!.Checked = view.ShadowCursor;
            revealButton.Checked = revealVisible;
            for (var i = 0; i < revealPositionItems.Count; i++) revealPositionItems[i].Checked = (int)revealPosition == i;
            undoItem!.Enabled = view.Document.CanUndo;
            redoItem!.Enabled = view.Document.CanRedo;
            undoButton.Enabled = view.Document.CanUndo;
            redoButton.Enabled = view.Document.CanRedo;
            for (var i = 0; i < themeItems.Count; i++) themeItems[i].Checked = (int)settings.Theme == i;
            darkPageItem!.Checked = settings.DarkPage;
            bar.Invalidate();

            var c = view.TextLayout.Locate(view.CaretIndex);
            var page = view.Document.Page;
            var lineInches = page.Top + (c.Top + (c.Line?.Baseline ?? 0) - 0) / 72.0;
            var posInches = page.Left + c.X / 72.0;
            positionLabel.Text = $"Pg {c.Page + 1} Ln {lineInches:0.00}\" Pos {posInches:0.00}\"";
            modeLabel.Text = Recording ? "Recording" : view.Block ? "Block on" : view.Typeover ? "Typeover" : "Insert";
            for (var i = 0; i < workspaceItems.Count; i++) workspaceItems[i].Checked = (int)settings.Workspace == i;
            documentLabel.Text = settings.Workspace == Workspace.Classic ? $"Doc {documents.IndexOf(current) + 1}  {current.Title}     F3 Keys   Alt+= Menu" : string.Join("   ", documents.Select(d => (d == current ? "[" + d.Title + "]" : d.Title)));
        }
        finally { updatingBars = false; }
    }
}
