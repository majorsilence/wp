using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    private ToolStripComboBox fontBox = null!;
    private ToolStripComboBox sizeBox = null!;
    private ToolStripComboBox zoomBox = null!;
    private ToolStripComboBox spacingBox = null!;
    private ToolStripButton boldButton = null!;
    private ToolStripButton italicButton = null!;
    private ToolStripButton underlineButton = null!;
    private readonly List<ToolStripButton> justifyButtons = [];
    private ToolStripButton revealButton = null!;
    private ToolStripStatusLabel documentLabel = null!;
    private ToolStripStatusLabel modeLabel = null!;
    private ToolStripStatusLabel positionLabel = null!;

    // A button for a command; its tip says which key does the same in the current workspace.
    private ToolStripButton Button(string text, string tip, string command, bool toggle = false)
    {
        var b = new ToolStripButton(text) { ToolTipText = tip, CheckOnClick = toggle };
        b.Click += (_, _) => RunCommand(command);
        hints.Add((b, tip, command));
        return b;
    }

    private void BuildToolbar()
    {
        revealButton = Button("Reveal Codes", "Reveal Codes", "View.RevealCodes");
        toolbar.Items.Add(Button("New", "New", "File.New"));
        toolbar.Items.Add(Button("Open", "Open", "File.Open"));
        toolbar.Items.Add(Button("Save", "Save", "File.Save"));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(Button("Cut", "Cut", "Edit.Cut"));
        toolbar.Items.Add(Button("Copy", "Copy", "Edit.Copy"));
        toolbar.Items.Add(Button("Paste", "Paste", "Edit.Paste"));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(Button("Undo", "Undo", "Edit.Undo"));
        toolbar.Items.Add(Button("Redo", "Redo", "Edit.Redo"));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(Button("Find", "Find and Replace", "Edit.Find"));
        toolbar.Items.Add(revealButton);
        toolbar.Items.Add(new ToolStripSeparator());

        zoomBox = new ToolStripComboBox { Width = 90 };
        foreach (var z in new[] { "50%", "75%", "100%", "125%", "150%", "200%", "Page Width", "Full Page" }) zoomBox.Items.Add(z);
        zoomBox.Text = "100%";
        zoomBox.SelectedIndexChanged += (_, _) => ApplyZoomText(zoomBox.Text);
        toolbar.Items.Add(new ToolStripLabel("Zoom:"));
        toolbar.Items.Add(zoomBox);
    }

    private void ApplyZoomText(string text)
    {
        if (updatingBars) return;
        if (text == "Page Width") ZoomPageWidth();
        else if (text == "Full Page") ZoomFullPage();
        else if (double.TryParse(text.TrimEnd('%'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pct))
            view.Zoom = pct / 100.0;
    }

    private void BuildPropertyBar()
    {
        fontBox = new ToolStripComboBox { Width = 170 };
        foreach (var f in new[] { "Times New Roman", "Arial", "Courier New", "Liberation Serif", "Liberation Sans", "DejaVu Serif", "DejaVu Sans", "Georgia", "Verdana" }) fontBox.Items.Add(f);
        fontBox.Text = TextState.DefaultFont;
        fontBox.SelectedIndexChanged += (_, _) =>
        {
            if (updatingBars || string.IsNullOrEmpty(fontBox.Text)) return;
            var (s, e) = view.Selection;
            Formatting.SetFont(view.Document, s, e, fontBox.Text);
            view.Focus();
        };

        sizeBox = new ToolStripComboBox { Width = 60 };
        foreach (var n in new[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72 }) sizeBox.Items.Add(n.ToString(System.Globalization.CultureInfo.InvariantCulture));
        sizeBox.Text = "12";
        sizeBox.SelectedIndexChanged += (_, _) =>
        {
            if (updatingBars || !double.TryParse(sizeBox.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pt) || pt < 1 || pt > 400) return;
            var (s, e) = view.Selection;
            Formatting.SetFontSize(view.Document, s, e, pt);
            view.Focus();
        };

        boldButton = Button("B", "Bold", "Font.Bold", true);
        italicButton = Button("I", "Italic", "Font.Italic", true);
        underlineButton = Button("U", "Underline", "Font.Underline", true);

        propertyBar.Items.Add(fontBox);
        propertyBar.Items.Add(sizeBox);
        propertyBar.Items.Add(new ToolStripSeparator());
        propertyBar.Items.Add(boldButton);
        propertyBar.Items.Add(italicButton);
        propertyBar.Items.Add(underlineButton);
        propertyBar.Items.Add(new ToolStripSeparator());
        foreach (var (text, tip, command) in new[]
                 {
                     ("Left", "Left justification", "Justify.Left"), ("Center", "Center", "Justify.Center"),
                     ("Right", "Right", "Justify.Right"), ("Full", "Full", "Justify.Full"),
                 })
        {
            var b = Button(text, tip, command);
            justifyButtons.Add(b);
            propertyBar.Items.Add(b);
        }

        propertyBar.Items.Add(new ToolStripSeparator());
        spacingBox = new ToolStripComboBox { Width = 60 };
        foreach (var s in new[] { "1.0", "1.5", "2.0" }) spacingBox.Items.Add(s);
        spacingBox.Text = "1.0";
        spacingBox.SelectedIndexChanged += (_, _) =>
        {
            if (updatingBars || !double.TryParse(spacingBox.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sp)) return;
            SetSpacing(sp);
            view.Focus();
        };
        propertyBar.Items.Add(new ToolStripLabel("Spacing:"));
        propertyBar.Items.Add(spacingBox);
    }

    private void BuildAppBar()
    {
        documentLabel = new ToolStripStatusLabel("Document1") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        modeLabel = new ToolStripStatusLabel("Insert") { AutoSize = false, Width = 70 };
        positionLabel = new ToolStripStatusLabel("Pg 1 Ln 1.00\" Pos 1.00\"") { AutoSize = false, Width = 210, TextAlign = ContentAlignment.MiddleRight };
        appBar.Items.Add(documentLabel);
        appBar.Items.Add(modeLabel);
        appBar.Items.Add(positionLabel);
    }

    /// <summary>Brings the toolbars, menus and application bar in line with the caret and selection.</summary>
    private void UpdateBars()
    {
        if (view is null || positionLabel is null) return;
        updatingBars = true;
        try
        {
            var state = view.StateAtCaret;
            var (s, e) = view.Selection;
            // With a selection, the formatting shown is that of its first character.
            var at = e > s ? s + 1 : s;
            if (e > s) state = view.Document.StateAt(Math.Min(at, view.Document.Count));
            boldButton.Checked = state.Has(Attr.Bold);
            italicButton.Checked = state.Has(Attr.Italic);
            underlineButton.Checked = state.Has(Attr.Underline);
            if (boldItem is not null) boldItem.Checked = boldButton.Checked;
            if (italicItem is not null) italicItem.Checked = italicButton.Checked;
            if (underlineItem is not null) underlineItem.Checked = underlineButton.Checked;
            if (fontBox.Text != state.FontName) fontBox.Text = state.FontName;
            var size = Math.Round(state.FontSize, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            if (sizeBox.Text != size) sizeBox.Text = size;
            var spacing = state.LineSpacing.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            if (spacingBox.Text != spacing) spacingBox.Text = spacing;
            for (var i = 0; i < justifyButtons.Count; i++) justifyButtons[i].Checked = (int)state.Justification == i;
            for (var i = 0; i < justifyItems.Count; i++) justifyItems[i].Checked = (int)state.Justification == (i == 4 ? 4 : i);
            var zoomText = Math.Round(view.Zoom * 100).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
            if (zoomBox.Text != zoomText && zoomBox.Text is not ("Page Width" or "Full Page")) zoomBox.Text = zoomText;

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

            var c = view.TextLayout.Locate(view.CaretIndex);
            var page = view.Document.Page;
            var lineInches = page.Top + (c.Top + (c.Line?.Baseline ?? 0) - 0) / 72.0;
            var posInches = page.Left + c.X / 72.0;
            positionLabel.Text = $"Pg {c.Page + 1} Ln {lineInches:0.00}\" Pos {posInches:0.00}\"";
            modeLabel.Text = view.Block ? "Block on" : view.Typeover ? "Typeover" : "Insert";
            for (var i = 0; i < workspaceItems.Count; i++) workspaceItems[i].Checked = (int)settings.Workspace == i;
            documentLabel.Text = settings.Workspace == Workspace.Classic ? $"Doc {documents.IndexOf(current) + 1}  {current.Title}     F3 Keys   Alt+= Menu" : string.Join("   ", documents.Select(d => (d == current ? "[" + d.Title + "]" : d.Title)));
        }
        finally { updatingBars = false; }
    }
}
