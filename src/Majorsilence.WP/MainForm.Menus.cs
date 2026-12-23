using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    private ToolStripMenuItem? windowMenu;
    private ToolStripMenuItem? revealItem;
    private ToolStripMenuItem? rulerItem;
    private ToolStripMenuItem? guidelinesItem;
    private ToolStripMenuItem? shadowItem;
    private ToolStripMenuItem? draftItem;
    private ToolStripMenuItem? pageItem;
    private ToolStripMenuItem? twoPagesItem;
    private ToolStripMenuItem? spellItem;
    private ToolStripMenuItem? quickCorrectItem;
    private readonly List<ToolStripMenuItem> justifyItems = [];
    private ToolStripMenuItem? boldItem;
    private ToolStripMenuItem? italicItem;
    private ToolStripMenuItem? underlineItem;
    private ToolStripMenuItem? undoItem;
    private ToolStripMenuItem? redoItem;
    private readonly List<ToolStripMenuItem> revealPositionItems = [];

    // A menu item. A null handler means the feature is not built yet: the item is shown disabled so the menu matches
    // WordPerfect's but nothing pretends to work.
    private static ToolStripMenuItem Item(string text, Action? handler, Keys shortcut = Keys.None, string? shortcutText = null)
    {
        var item = new ToolStripMenuItem(text);
        if (handler is null) item.Enabled = false;
        else item.Click += (_, _) => handler();
        if (shortcut != Keys.None)
        {
            item.ShortcutKeys = shortcut;
        }
        else if (shortcutText is not null) item.ShortcutKeyDisplayString = shortcutText;
        return item;
    }

    private static ToolStripMenuItem SubMenu(string text, params ToolStripItem[] items)
    {
        var m = new ToolStripMenuItem(text);
        foreach (var i in items) m.DropDownItems.Add(i);
        return m;
    }

    private static ToolStripSeparator Sep() => new();

    private void BuildMenus()
    {
        undoItem = Item("&Undo", () => view.Undo(), Keys.Control | Keys.Z);
        redoItem = Item("&Redo", () => view.Redo(), Keys.Control | Keys.Shift | Keys.Z);

        boldItem = Item("&Bold", () => view.ToggleAttribute(Attr.Bold), Keys.Control | Keys.B);
        italicItem = Item("&Italic", () => view.ToggleAttribute(Attr.Italic), Keys.Control | Keys.I);
        underlineItem = Item("&Underline", () => view.ToggleAttribute(Attr.Underline), Keys.Control | Keys.U);

        menu.Items.Add(SubMenu("&File",
            Item("&New", NewDocument, Keys.Control | Keys.N),
            Item("New from &Template...", NewFromTemplate),
            Item("Save as T&emplate...", SaveAsTemplate),
            Item("&Open...", OpenFile, Keys.Control | Keys.O),
            Item("&Close", CloseCurrent, Keys.Control | Keys.F4),
            Sep(),
            Item("&Save", () => SaveCurrent(false), Keys.Control | Keys.S),
            Item("Save &As...", () => SaveCurrent(true), Keys.F3),
            Item("Save as &PDF...", SaveAsPdf),
            Item("&Export to DOCX / ODT...", ExportCopy),
            Item("Publish to e&Book...", PublishToEbook),
            Sep(),
            Item("&Print...", PrintDocument, Keys.Control | Keys.P),
            Item("Print Pre&view", PrintPreview),
            Sep(),
            Item("Document &Properties...", null),
            Sep(),
            Item("E&xit", Close, Keys.Alt | Keys.F4)));

        menu.Items.Add(SubMenu("&Edit",
            undoItem,
            redoItem,
            Sep(),
            Item("Cu&t", () => view.Cut(), Keys.Control | Keys.X),
            Item("&Copy", () => view.Copy(), Keys.Control | Keys.C),
            Item("&Paste", () => view.Paste(), Keys.Control | Keys.V),
            Item("Paste &Special...", null),
            Sep(),
            Item("Select &All", () => view.SelectAll(), Keys.Control | Keys.A),
            Sep(),
            Item("&Find and Replace...", ShowFind, Keys.Control | Keys.F),
            Item("Find &Code...", ShowFindCode),
            Item("Find &Next", () => view.FindNext(), Keys.Shift | Keys.F2),
            Item("Find Pre&vious", () => view.FindNext(true), Keys.Alt | Keys.F2),
            Item("&Go To...", GoToPage, Keys.Control | Keys.G)));

        draftItem = Item("&Draft", () => SetViewMode(ViewMode.Draft), Keys.Control | Keys.F5);
        pageItem = Item("&Page", () => SetViewMode(ViewMode.Page), Keys.Alt | Keys.F5);
        quickCorrectItem = Item("&QuickCorrect", () => view.QuickCorrectEnabled = !view.QuickCorrectEnabled);
        quickCorrectItem.Checked = true;
        spellItem = Item("Spell &as You Go", () => view.SpellCheckAsYouGo = !view.SpellCheckAsYouGo);
        spellItem.Checked = true;
        twoPagesItem = Item("&Two Pages", () => SetViewMode(ViewMode.TwoPages));
        revealItem = Item("Reveal &Codes", () => SetRevealCodes(!revealVisible), Keys.Alt | Keys.F3);
        shadowItem = Item("&Shadow Cursor", () => view.ShadowCursor = !view.ShadowCursor);
        guidelinesItem = Item("&Guidelines", () => view.ShowGuidelines = !view.ShowGuidelines);
        rulerItem = Item("&Ruler", () => ruler.Visible = !ruler.Visible, Keys.Alt | Keys.Shift | Keys.F3);
        foreach (var (text, pos) in new[] { ("&Bottom", RevealCodesPosition.Bottom), ("&Left", RevealCodesPosition.Left), ("&Right", RevealCodesPosition.Right) })
        {
            var item = Item(text, () => SetRevealPosition(pos));
            revealPositionItems.Add(item);
        }

        menu.Items.Add(SubMenu("&View",
            draftItem,
            pageItem,
            twoPagesItem,
            Sep(),
            SubMenu("&Zoom",
                Item("&50%", () => view.Zoom = 0.5),
                Item("&75%", () => view.Zoom = 0.75),
                Item("&100%", () => view.Zoom = 1.0),
                Item("1&50%", () => view.Zoom = 1.5),
                Item("&200%", () => view.Zoom = 2.0),
                Item("Page &Width", ZoomPageWidth),
                Item("&Full Page", ZoomFullPage)),
            Sep(),
            revealItem,
            SubMenu("Reveal Codes &Position", [.. revealPositionItems]),
            rulerItem,
            guidelinesItem,
            shadowItem,
            Item("&Toolbars...", null),
            Item("&Guidelines", null),
            Item("&Shadow Cursor", null),
            Item("Show &Symbols", null)));

        menu.Items.Add(SubMenu("&Insert",
            Item("&Date/Time", InsertDate, Keys.Control | Keys.D),
            Item("&Symbol...", ShowSymbols, Keys.Control | Keys.W),
            Item("&Page Break", () => InsertCode(Element.HPg), Keys.Control | Keys.Shift | Keys.Enter),
            Item("Column Brea&k", () => InsertCode(new Element(CodeKind.ColumnBreak))),
            Sep(),
            Item("Header &A...", () => EditHeaderFooter(true)),
            Item("&Footer A...", () => EditHeaderFooter(false)),
            Item("Header &B (even pages)...", () => EditHeaderFooter(true, true)),
            Item("Footer B (even pages)...", () => EditHeaderFooter(false, true)),
            Item("&Footnote...", () => InsertFootnote(false)),
            Item("&Endnote...", () => InsertFootnote(true)),
            Item("&Bullets", () => view.ToggleList(false)),
            Item("&Numbering", () => view.ToggleList(true)),
            SubMenu("&Outline",
                Item("&Outline Numbers", () => view.ToggleOutline()),
                Item("&Demote (next level)", () => view.ChangeOutlineLevel(1)),
                Item("&Promote (previous level)", () => view.ChangeOutlineLevel(-1))),
            Item("Page &Number...", InsertPageNumber),
            Item("&Table...", CreateTable),
            Item("&Image...", InsertPicture),
            Item("&Horizontal Line", () => view.InsertHorizontalLine()),
            Item("Text &Box...", InsertTextBox)));

        justifyItems.Clear();
        foreach (var (text, j, key) in new[]
                 {
                     ("&Left", Justification.Left, Keys.Control | Keys.L), ("&Center", Justification.Center, Keys.Control | Keys.E),
                     ("&Right", Justification.Right, Keys.Control | Keys.R), ("&Full", Justification.Full, Keys.Control | Keys.J),
                     ("&All", Justification.FullAllLines, Keys.None),
                 })
        {
            justifyItems.Add(Item(text, () => view.SetJustification(j), key));
        }

        menu.Items.Add(SubMenu("F&ormat",
            Item("&Font...", ShowFontDialog, Keys.F9),
            SubMenu("&Text",
                boldItem,
                italicItem,
                underlineItem,
                Item("&Double Underline", () => view.ToggleAttribute(Attr.DoubleUnderline)),
                Item("&Strikeout", () => view.ToggleAttribute(Attr.Strikeout)),
                Item("Su&perscript", () => view.ToggleAttribute(Attr.Superscript)),
                Item("Su&bscript", () => view.ToggleAttribute(Attr.Subscript)),
                Item("S&mall Caps", () => view.ToggleAttribute(Attr.SmallCaps)),
                Item("&Redline", () => view.ToggleAttribute(Attr.Redline))),
            Item("&QuickFormat: Copy Format", view.CopyFormat),
            Item("QuickFormat: &Apply Format", view.ApplyFormat),
            SubMenu("&Justification", [.. justifyItems]),
            SubMenu("Line &Spacing",
                Item("&Single", () => SetSpacing(1)),
                Item("&1.5 lines", () => SetSpacing(1.5)),
                Item("&Double", () => SetSpacing(2))),
            Sep(),
            Item("&Margins / Page Setup...", ShowPageSetup, Keys.Control | Keys.F8),
            Item("Make It &Fit...", ShowMakeItFit),
            Item("&Styles...", ShowStyles, Keys.Alt | Keys.F8),
            Item("&Tab Set...", ShowTabSet),
            Item("&Columns...", ShowColumns),
            Item("&Indent", () => InsertCode(new Element(CodeKind.Indent)), Keys.F7),
            Item("&Hanging Indent", () => { InsertCode(new Element(CodeKind.Indent)); InsertCode(new Element(CodeKind.BackTab)); }, Keys.Control | Keys.F7),
            Item("Ce&nter Line", () => InsertCode(new Element(CodeKind.Center)), Keys.Shift | Keys.F7),
            Item("Flus&h Right", () => InsertCode(new Element(CodeKind.FlushRight)), Keys.Alt | Keys.F7),
            Item("&QuickFormat", null)));

        menu.Items.Add(SubMenu("T&able",
            Item("&Create...", CreateTable, Keys.F12),
            Item("Insert &Row", () => view.InsertTableRow()),
            Item("&Next Cell", () => view.MoveToCell(1), Keys.None),
            Item("&Format...", ShowTableFormat, shortcutText: "Ctrl+F12"),
            Item("&Borders / Fill...", ShowTableFormat, shortcutText: "Shift+F12"),
            Item("&Join Cell Right", () => view.JoinCellRight()),
            Item("&Split Cell", () => view.SplitCell()),
            Item("&Delete Table", () => view.DeleteTable()),
            Item("&Formula...", ShowFormula)));

        menu.Items.Add(SubMenu("&Tools",
            Item("&Spell Check...", ShowSpellCheck, Keys.Control | Keys.F1),
            spellItem,
            Item("&Thesaurus...", ShowThesaurus, Keys.Alt | Keys.F1),
            Item("&Grammar Check...", ShowGrammarCheck, Keys.Alt | Keys.Shift | Keys.F1),
            quickCorrectItem,
            Sep(),
            Item("&Word Count", ShowWordCount),
            Item("&Sort...", ShowSort, Keys.Alt | Keys.F9),
            Item("&Merge...", ShowMerge, Keys.Shift | Keys.F9),
            SubMenu("&Redact",
                Item("&Mark / Unmark Text", MarkForRedaction),
                Item("&Save Redacted Copy...", ShowRedaction)),
            Item("Ma&cro", null),
            Sep(),
            Item("Se&ttings...", ShowSettings, Keys.Alt | Keys.F12)));

        windowMenu = SubMenu("&Window",
            Item("&Cascade", null),
            Item("Tile &Horizontally", null),
            Item("Tile &Vertically", null),
            Sep());
        menu.Items.Add(windowMenu);

        menu.Items.Add(SubMenu("&Help",
            Item("&About Majorsilence.WP", ShowAbout)));
    }

    private void RebuildWindowMenu()
    {
        if (windowMenu is null) return;
        while (windowMenu.DropDownItems.Count > 4) windowMenu.DropDownItems.RemoveAt(4);
        for (var i = 0; i < documents.Count; i++)
        {
            var doc = documents[i];
            var item = new ToolStripMenuItem($"&{i + 1} {doc.Title}") { Checked = doc == current };
            item.Click += (_, _) => ShowDocument(doc);
            windowMenu.DropDownItems.Add(item);
        }
    }

    // ---- commands ----------------------------------------------------------------------------------------------

    private void SetViewMode(ViewMode mode)
    {
        view.Mode = mode;
        UpdateBars();
    }

    private void ZoomPageWidth()
    {
        var available = view.ClientSize.Width - 60;
        view.Zoom = available / (view.Document.Page.Width * 96.0);
    }

    private void ZoomFullPage()
    {
        var available = view.ClientSize.Height - 40;
        view.Zoom = available / (view.Document.Page.Height * 96.0);
    }

    private void InsertCode(Element e)
    {
        var (s, en) = view.Selection;
        var doc = view.Document;
        doc.BeginGroup("Insert");
        try
        {
            if (en > s) doc.Delete(s, en - s);
            doc.Insert(s, e);
            view.CaretIndex = s + 1;
        }
        finally { doc.EndGroup(); }
    }

    private void InsertDate() => view.TypeText(DateTime.Now.ToString("MMMM d, yyyy", System.Globalization.CultureInfo.CurrentCulture));

    private void SetSpacing(double spacing)
    {
        var (s, e) = view.Selection;
        Formatting.SetLineSpacing(view.Document, s, e, spacing);
    }

    private void NewFromTemplate()
    {
        using var dialog = new TemplatesDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Selected is not { } name) return;
        if (Templates.Create(name) is { } doc) OpenDocument(doc, name + " " + NextUntitled());
        else MessageBox.Show(this, "The template \"" + name + "\" could not be read.", "New from Template", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void SaveAsTemplate()
    {
        if (Prompt.Ask(this, "Save as Template", "Template name:", current.Title) is not { } name || string.IsNullOrWhiteSpace(name)) return;
        try { Templates.Save(view.Document, name); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            MessageBox.Show(this, "The template could not be saved: " + e.Message, "Save as Template", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void InsertTextBox()
    {
        // With the caret next to a text box, the dialog changes that box.
        var at = view.TextBoxNearCaret();
        var existing = at >= 0 ? view.Document[at].Data as TextBoxData : null;
        var alignment = at >= 0 ? view.Document[at].Value switch { 1 => Justification.Center, 2 => Justification.Right, _ => Justification.Left } : Justification.Left;
        using var dialog = new TextBoxDialog(existing?.Text ?? "", existing?.Width ?? 3, alignment);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (at >= 0) view.EditTextBox(at, dialog.BoxText, dialog.BoxWidth, dialog.Alignment);
        else view.InsertTextBox(dialog.BoxText, dialog.BoxWidth, dialog.Alignment);
    }

    private void ShowFindCode()
    {
        using var dialog = new FindCodeDialog(view);
        dialog.ShowDialog(this);
    }

    private void ShowFind()
    {
        findDialog ??= new FindReplaceDialog(view);
        findDialog.Prepare();
        findDialog.Show(this);
    }

    private void GoToPage()
    {
        var pages = view.TextLayout.Pages.Count;
        var answer = Prompt.Ask(this, "Go To", $"Page number (1 to {pages}):", "1");
        if (answer is null || !int.TryParse(answer, out var page)) return;
        page = Math.Clamp(page, 1, pages);
        var first = view.TextLayout.Pages[page - 1].Lines.FirstOrDefault();
        view.CaretIndex = first?.Start ?? view.Document.Count;
    }

    private void ShowFontDialog()
    {
        using var dialog = new FontDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var f = dialog.Font;
        var (s, e) = view.Selection;
        var doc = view.Document;
        doc.BeginGroup("Font");
        try
        {
            Formatting.SetFont(doc, s, e, f.FamilyName);
            Formatting.SetFontSize(doc, s, e, f.SizeInPoints);
        }
        finally { doc.EndGroup(); }
    }

    private void ShowSettings()
    {
        settings.SpellAsYouGo = view.SpellCheckAsYouGo;
        settings.QuickCorrect = view.QuickCorrectEnabled;
        settings.View = view.Mode;
        using var dialog = new SettingsDialog(settings);
        while (true)
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (dialog.Problem is not { } problem) break;
            MessageBox.Show(this, problem, "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        var result = dialog.Result.Normalised();
        ApplySettings(result);
        if (!result.Save())
            MessageBox.Show(this, "The settings are in effect but could not be saved.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void InsertFootnote(bool endnote)
    {
        using var dialog = new FootnoteDialog(endnote);
        if (dialog.ShowDialog(this) == DialogResult.OK) view.InsertFootnote(dialog.Note, endnote);
    }

    private void InsertPicture()
    {
        using var dialog = new OpenFileDialog { Filter = "Pictures (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp|All files (*.*)|*.*", Title = "Insert Image" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (!view.InsertPicture(File.ReadAllBytes(dialog.FileName)))
                MessageBox.Show(this, "That file is not a PNG, JPEG, GIF or BMP picture.", "Insert Image", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "The picture could not be read: " + e.Message, "Insert Image", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowTableFormat()
    {
        if (view.TableFormat() is not { } current)
        {
            MessageBox.Show(this, "Put the caret in a table first.", "Table Format");
            return;
        }

        using var dialog = new TableFormatDialog(current.Widths, current.Borders, view.TableHeaderRows);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (dialog.Widths is not { } widths)
        {
            MessageBox.Show(this, "Give one width for each column, between 0.2 and 20 inches.", "Table Format");
            return;
        }

        if (dialog.FillInvalid)
        {
            MessageBox.Show(this, "Give the fill colour as six hex digits (RRGGBB), or 'none'.", "Table Format");
            return;
        }

        view.SetTableFormat(widths, dialog.Borders);
        view.SetHeaderRows(dialog.HeaderRows);
        if (dialog.Fill is { } fill) view.SetTableFill(dialog.FillScope, fill);
    }

    private void ShowSort()
    {
        using var dialog = new SortDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (view.SortParagraphs(dialog.Descending, dialog.Numeric) == 0)
            MessageBox.Show(this, "There is nothing to sort: select two or more paragraphs outside tables.", "Sort", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowSymbols()
    {
        using var dialog = new SymbolDialog();
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Chosen.Length > 0) view.TypeText(dialog.Chosen);
    }

    private void ShowMerge()
    {
        var fields = MailMerge.FieldsIn(view.Document);
        if (fields.Count == 0)
        {
            MessageBox.Show(this, "Write the fields of the letter as {{Name}}, {{Address}} and so on, then merge it with a data file whose first row names them.", "Merge", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new OpenFileDialog { Filter = "Data files (*.csv;*.txt;*.tsv)|*.csv;*.txt;*.tsv|All files (*.*)|*.*", Title = "Merge: choose the data file" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (MailMerge.ReadDelimited(File.ReadAllText(dialog.FileName)) is not { Rows.Count: > 0 } data)
            {
                MessageBox.Show(this, "The data file has no records: the first row must name the fields and the rows after it hold the data.", "Merge", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var (merged, missing) = MailMerge.Run(view.Document, data);
            OpenDocument(merged, "Merge result");
            if (missing.Count > 0)
                MessageBox.Show(this, "The data file has no field named " + string.Join(", ", missing) + "; those were left as written.", "Merge", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "The data file could not be read: " + e.Message, "Merge", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowFormula()
    {
        if (view.TableFormat() is null)
        {
            MessageBox.Show(this, "Put the caret in a table cell first.", "Formula");
            return;
        }

        using var dialog = new FormulaDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (!view.CalculateCell(dialog.Formula, out _))
            MessageBox.Show(this, "That formula could not be worked out. Use SUM, AVG, MIN, MAX or COUNT of ABOVE, LEFT or a range such as A1:B3.", "Formula");
    }

    private void CreateTable()
    {
        using var dialog = new TableDialog();
        if (dialog.ShowDialog(this) == DialogResult.OK) view.InsertTable(dialog.Rows, dialog.Columns);
    }

    private void ShowStyles()
    {
        using var dialog = new StylesDialog(view);
        dialog.ShowDialog(this);
    }

    private void ShowColumns()
    {
        var page = view.Document.Page;
        using var dialog = new ColumnsDialog(page.Columns, page.ColumnGap);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        page.Columns = dialog.Columns;
        page.ColumnGap = dialog.Gap;
        view.ApplyPageSetup();
    }

    private void ShowTabSet()
    {
        using var dialog = new TabSetDialog(view.Document.Page.TabInterval, view.Document.Page.TabStops);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        view.Document.Page.TabInterval = dialog.Interval;
        view.Document.Page.TabStops.Clear();
        view.Document.Page.TabStops.AddRange(dialog.Stops);
        view.ApplyPageSetup();
    }

    private void ShowMakeItFit()
    {
        using var dialog = new MakeItFitDialog(view.TextLayout.Pages.Count);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (!view.MakeItFit(dialog.Pages))
            MessageBox.Show(this, "The document cannot be made to fit in " + dialog.Pages + " page(s) with margins of at least 0.5\" and single spacing.", "Make It Fit", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowSpellCheck()
    {
        using var dialog = new SpellCheckDialog(view);
        dialog.ShowDialog(this);
    }

    private void ShowGrammarCheck()
    {
        if (!settings.GrammarCheck)
        {
            MessageBox.Show(this, "Grammar check is off. It needs a LanguageTool server, a free program you can run on this computer. Once it is running, turn grammar check on in Tools > Settings.", "Grammar Check", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var dialog = new GrammarDialog(view, new GrammarClient(settings.GrammarAddress, settings.GrammarLanguage, settings.GrammarAllowRemote));
            dialog.ShowDialog(this);
        }
        catch (GrammarException e)
        {
            MessageBox.Show(this, e.Message, "Grammar Check", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void MarkForRedaction()
    {
        if (!view.MarkForRedaction())
            MessageBox.Show(this, "Select the text to mark first.", "Redact", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowRedaction()
    {
        using var dialog = new RedactionDialog(view);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var options = dialog.Options;
        if (Redaction.Marks(view.Document).Count == 0 && Redaction.Terms(view.Document, options).Count == 0)
        {
            MessageBox.Show(this, "Mark some text or type the words to remove first.", "Redaction", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var save = new SaveFileDialog { Filter = FileOperations.RedactedFilter, Title = "Save Redacted Copy", FileName = "Redacted copy", DefaultExt = "pdf" };
        if (save.ShowDialog(this) != DialogResult.OK) return;
        var path = Path.HasExtension(save.FileName) ? save.FileName : save.FileName + ".pdf";
        if (File.Exists(path))
        {
            MessageBox.Show(this, "That file exists already. Give the redacted copy a new name.", "Redaction", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var places = FileOperations.SaveRedacted(view.Document, options, path);
            MessageBox.Show(this, places + (places == 1 ? " place was" : " places were") + " blacked out in " + Path.GetFileName(path) + ". Read the copy through before you send it: words inside pictures were not looked for.",
                "Redaction", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "The redacted copy could not be saved: " + e.Message, "Redaction", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowThesaurus()
    {
        try
        {
            using var dialog = new ThesaurusDialog(view, ThesaurusDialog.LoadData());
            dialog.ShowDialog(this);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, "The thesaurus could not be read: " + e.Message, "Thesaurus", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void InsertPageNumber()
    {
        using var dialog = new PageNumberDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        dialog.Apply(view.Document.Page);
        view.ApplyHeaderFooter();
    }

    private void EditHeaderFooter(bool header, bool b = false)
    {
        var page = view.Document.Page;
        var existing = header ? (b ? page.HeaderB : page.Header) : (b ? page.FooterB : page.Footer);
        using var dialog = new HeaderFooterDialog((header ? "Header " : "Footer ") + (b ? "B" : "A"), existing);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (header && b) page.HeaderB = dialog.Result;
        else if (header) page.Header = dialog.Result;
        else if (b) page.FooterB = dialog.Result;
        else page.Footer = dialog.Result;
        page.HeaderFooterEdited = true;
        view.ApplyHeaderFooter();
    }

    private void ShowPageSetup()
    {
        using var dialog = new PageSetupDialog(view.Document.Page);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (!dialog.Apply()) { MessageBox.Show(this, "The margins leave no room for text.", "Page Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        view.ApplyPageSetup();
    }

    private void ShowWordCount()
    {
        var text = view.Document.GetText();
        var words = text.Split([' ', '\n', '\t', '\f'], StringSplitOptions.RemoveEmptyEntries).Length;
        var chars = text.Count(c => !char.IsWhiteSpace(c));
        var paragraphs = text.Split('\n').Count(p => p.Trim().Length > 0);
        MessageBox.Show(this, $"Pages: {view.TextLayout.Pages.Count}\nWords: {words}\nCharacters (without spaces): {chars}\nParagraphs: {paragraphs}",
            "Word Count", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowAbout()
        => MessageBox.Show(this,
            "Majorsilence.WP\n\nA word processor in the style of WordPerfect, written to exercise Majorsilence.Forms.\nLicensed under the LGPL 2.1 or later; file reading is derived from libwpd.\n\n\"WordPerfect\" is a trademark of its owner; this project is not affiliated with or endorsed by it.",
            "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
