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

    private static ComboBox List(int width) => new() { Width = width, Height = 28, TabStop = false, Font = new Majorsilence.Forms.Drawing.Font("Noto Sans", 13f, Majorsilence.Forms.Drawing.FontStyle.Regular, Majorsilence.Forms.Drawing.GraphicsUnit.Pixel) };

    // A button for a command; its tip says which key does the same in the current workspace.
    private CommandBarItem Button(string icon, string name, string command, string? label = null, bool atRight = false, bool labelIfRoom = false, string? context = null)
    {
        var item = bar.Add(new CommandBarItem { Icon = icon, Name = name, Label = label, AtRight = atRight, LabelIfRoom = labelIfRoom, Context = context, Press = () => RunCommand(command) });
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

    private void Drop(string context, string? icon, string name, string? label, params string?[] names)
        => bar.Add(new CommandBarItem { Icon = icon, Name = name, Label = label, Context = context, Tip = name, Menu = () => CommandMenu(names) });

    // Choosing from a list, or Enter after typing in it, puts it into effect; Esc goes back to the page.
    private void AddList(ComboBox list, string name, string context, Action<string> apply)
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
        bar.Add(new CommandBarItem { Name = name, Host = list, Context = context });
    }

    // Shows a value in a list without choosing it. One that is not in the list leaves nothing chosen, so that any line can be.
    private static void Display(ComboBox list, string text)
    {
        if (list.Text == text) return;
        if (!list.Items.Contains(text)) list.SelectedIndex = -1;
        list.Text = text;
    }

    // The order the buttons for justification and position come in, which is not the order of the values.
    private static readonly Justification[] ButtonOrder = [Justification.Left, Justification.Center, Justification.Right, Justification.Full];

    private readonly List<CommandBarItem> sideButtons = [];
    private readonly List<CommandBarItem> ownLineButtons = [];
    private readonly List<CommandBarItem> besideButtons = [];
    private CommandBarItem tableBold = null!;

    private void BuildBar()
    {
        Button("save", "Save", "File.Save");
        undoButton = Button("undo", "Undo", "Edit.Undo");
        redoButton = Button("redo", "Redo", "Edit.Redo");
        bar.AddLine();

        AddList(styleBox, "Style", "text", name => { if (view.Document.Styles.ContainsKey(name)) view.ApplyStyle(name); });
        foreach (var f in new[] { "Times New Roman", "Arial", "Courier New", "Liberation Serif", "Liberation Sans", "DejaVu Serif", "DejaVu Sans", "Georgia", "Verdana" }) fontBox.Items.Add(f);
        AddList(fontBox, "Font", "text", SetFont);
        foreach (var n in new[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72 }) sizeBox.Items.Add(n.ToString(System.Globalization.CultureInfo.InvariantCulture));
        AddList(sizeBox, "Font size", "text", text =>
        {
            if (double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var points) && points is >= 1 and <= 400) SetFontSize(points);
        });
        Line("text");

        boldButton = Button("bold", "Bold", "Font.Bold", context: "text");
        italicButton = Button("italic", "Italic", "Font.Italic", context: "text");
        underlineButton = Button("underline", "Underline", "Font.Underline", context: "text");
        Drop("text", null, "More text formatting", "More", "Font.DoubleUnderline", "Font.Strikeout", "Font.Superscript", "Font.Subscript", "Font.SmallCaps", "Font.Redline", null, "Format.CopyFormat", "Format.ApplyFormat", null, "Format.Font");
        Line("text");

        foreach (var (icon, name, command) in new[]
                 {
                     ("left", "Left justification", "Justify.Left"), ("center", "Center", "Justify.Center"),
                     ("right", "Right justification", "Justify.Right"), ("full", "Full justification", "Justify.Full"),
                 })
            justifyButtons.Add(Button(icon, name, command, context: "text"));
        Line("text");

        Button("bullets", "Bullets", "Insert.Bullets", context: "text");
        Button("numbers", "Numbering", "Insert.Numbering", context: "text");
        Drop("text", "spacing", "Line spacing", null, "Spacing.Single", "Spacing.OneAndHalf", "Spacing.Double");
        Line("text");
        Drop("text", "plus", "Insert", "Insert", "Insert.Table", "Insert.Image", "Insert.TextBox", "Insert.Equation", "Insert.FormField", "Insert.HorizontalLine", "Insert.Symbol", null,
            "Insert.Date", "Insert.PageBreak", "Insert.ColumnBreak", null, "Insert.Footnote", "Insert.Endnote", "Insert.PageNumber", "Insert.HeaderA", "Insert.FooterA");

        BuildObjectBars();
        revealButton = Button("codes", "Reveal Codes", "View.RevealCodes", "Reveal Codes", true, true);
        bar.LeaveRequested += (_, _) => view.Focus();
    }

    private void Line(string context) => bar.Add(new CommandBarItem { Context = context });

    // What the bar holds for a table, a picture, a text box, an equation or a form field. It starts by saying which it is.
    private void BuildObjectBars()
    {
        foreach (var (context, title) in new[] { ("table", "Table"), ("box", "Text box"), ("picture", "Picture"), ("equation", "Equation"), ("field", "Form field") })
            bar.Add(new CommandBarItem { Name = title + " commands", Label = title, Context = context });

        Button("rowadd", "Insert row", "Table.InsertRow", "Insert row", context: "table");
        Drop("table", "table", "Rows and columns", "Rows", "Table.InsertRow", "Table.InsertColumn", null, "Table.DeleteRow", "Table.DeleteColumn");
        Button("join", "Join cell with the next", "Table.JoinCell", "Join", context: "table");
        Button("split", "Split cell", "Table.SplitCell", "Split", context: "table");
        Line("table");
        Drop("table", "table", "Borders", "Borders", "TableBorders.Grid", "TableBorders.Outside", "TableBorders.None");
        Drop("table", "fill", "Fill", "Fill", "TableFill.Blue", "TableFill.Sand", "TableFill.Grey", "TableFill.Rose", null, "TableFill.None");
        Button("sum", "Formula", "Table.Formula", "Formula", context: "table");
        Line("table");
        foreach (var (icon, name, command) in new[] { ("left", "Left justification", "Justify.Left"), ("center", "Center", "Justify.Center"), ("right", "Right justification", "Justify.Right") })
            justifyButtons.Add(Button(icon, name, command, context: "table"));
        tableBold = Button("bold", "Bold", "Font.Bold", context: "table");
        Line("table");
        Button("trash", "Delete table", "Table.Delete", "Delete", context: "table");

        foreach (var context in new[] { "box", "picture" })
        {
            Line(context);
            foreach (var (icon, name, command) in new[] { ("bleft", "Left", "Object.Left"), ("bcenter", "Center", "Object.Center"), ("bright", "Right", "Object.Right") })
                sideButtons.Add(Button(icon, name, command, context: context));
            Line(context);
            ownLineButtons.Add(Button("alone", "On a line of its own", "Object.OwnLine", context: context));
            besideButtons.Add(Button("wrap", "Text beside it", "Object.Beside", context: context));
            Line(context);
            if (context == "box") Button("edit", "Edit text", "Object.Edit", "Edit text", context: context);
            Button("trash", "Delete", "Object.Delete", "Delete", context: context);
        }

        foreach (var context in new[] { "equation", "field" })
        {
            Button("edit", "Edit", "Object.Edit", "Edit", context: context);
            Button("trash", "Delete", "Object.Delete", "Delete", context: context);
        }
    }

    // What is being worked on: a selected object, else the table the caret is in, else text.
    private string WorkingOn()
        => view.SelectedObject is >= 0 and var at
            ? view.Document[at].Kind switch { CodeKind.TextBox => "box", CodeKind.Picture => "picture", CodeKind.Equation => "equation", _ => "field" }
            : view.TableFormat() is not null ? "table" : "text";

    // The style whose formatting the text has, or nothing: documents keep the formatting of a style, not its name.
    private string StyleOf(TextState state)
        => view.Document.Styles.FirstOrDefault(s => s.Value is var f && f.FontName == state.FontName && Math.Abs(f.FontSize - state.FontSize) < 0.05 && f.Attributes == state.Attributes
            && f.Color == state.Color && f.Justification == state.Justification && Math.Abs(f.LineSpacing - state.LineSpacing) < 0.005).Key ?? "";

    // With a selection, the formatting shown is that of its first character, after the codes in front of it.
    private TextState CurrentState()
    {
        var (s, e) = view.Selection;
        var at = s;
        while (at < e && !view.Document[at].IsChar) at++;
        return at < e ? view.Document.StateAt(at) : view.StateAtCaret;
    }

    /// <summary>Brings the bars and menus in line with the caret and selection.</summary>
    private void UpdateBars()
    {
        if (view is null || undoItem is null) return;
        updatingBars = true;
        try
        {
            var state = CurrentState();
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
            // The first four are for text, the last three for a table.
            for (var i = 0; i < justifyButtons.Count; i++) justifyButtons[i].Checked = state.Justification == ButtonOrder[i < 4 ? i : i - 4];
            tableBold.Checked = state.Has(Attr.Bold);
            bar.Context = settings.Workspace == Workspace.Classic ? "text" : WorkingOn();
            if (view.SelectedObject >= 0)
            {
                for (var i = 0; i < sideButtons.Count; i++) sideButtons[i].Checked = view.ObjectSide == ButtonOrder[i % 3];
                foreach (var button in ownLineButtons) button.Checked = !view.ObjectBeside;
                foreach (var button in besideButtons) button.Checked = view.ObjectBeside;
            }
            for (var i = 0; i < justifyItems.Count; i++) justifyItems[i].Checked = state.Justification == (i < 4 ? ButtonOrder[i] : Justification.FullAllLines);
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

            for (var i = 0; i < workspaceItems.Count; i++) workspaceItems[i].Checked = (int)settings.Workspace == i;
            panelItem!.Checked = panel.Visible;
            UpdateStatus();
            panel.Sync();
        }
        finally { updatingBars = false; }
    }
}
