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
    private readonly List<ToolStripMenuItem> workspaceItems = [];
    private readonly List<ToolStripMenuItem> themeItems = [];
    private ToolStripMenuItem? darkPageItem;

    // A menu item for a command. The keys come from the workspace (KeyMap).
    private ToolStripMenuItem Item(string command, string text, Action handler)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += (_, _) => RunCommand(command);
        commands.Add(command, new(text.Replace("&", "", StringComparison.Ordinal).TrimEnd('.'), handler, item, text.EndsWith("...", StringComparison.Ordinal)));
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
        undoItem = Item("Edit.Undo", "&Undo", () => view.Undo());
        redoItem = Item("Edit.Redo", "&Redo", () => view.Redo());

        boldItem = Item("Font.Bold", "&Bold", () => view.ToggleAttribute(Attr.Bold));
        italicItem = Item("Font.Italic", "&Italic", () => view.ToggleAttribute(Attr.Italic));
        underlineItem = Item("Font.Underline", "&Underline", () => view.ToggleAttribute(Attr.Underline));

        menu.Items.Add(SubMenu("&File",
            Item("File.New", "&New", NewDocument),
            Item("File.NewFromTemplate", "New from &Template...", NewFromTemplate),
            Item("File.SaveAsTemplate", "Save as T&emplate...", SaveAsTemplate),
            Item("File.Open", "&Open...", OpenFile),
            Item("File.Close", "&Close", CloseCurrent),
            Sep(),
            Item("File.Save", "&Save", () => SaveCurrent(false)),
            Item("File.SaveAs", "Save &As...", () => SaveCurrent(true)),
            Item("File.SaveAsPdf", "Save as &PDF...", SaveAsPdf),
            Item("File.Export", "&Export to DOCX / ODT...", ExportCopy),
            Item("File.PublishToEbook", "Publish to e&Book...", PublishToEbook),
            Sep(),
            Item("File.Print", "&Print...", PrintDocument),
            Item("File.PrintPreview", "Print Pre&view", PrintPreview),
            Sep(),
            Item("File.Exit", "E&xit", Close)));

        menu.Items.Add(SubMenu("&Edit",
            undoItem,
            redoItem,
            Sep(),
            Item("Edit.Cut", "Cu&t", () => view.Cut()),
            Item("Edit.Copy", "&Copy", () => view.Copy()),
            Item("Edit.Paste", "&Paste", () => view.Paste()),
            Sep(),
            Item("Edit.SelectAll", "Select &All", () => view.SelectAll()),
            Sep(),
            Item("Edit.Find", "&Find and Replace...", ShowFind),
            Item("Edit.FindCode", "Find &Code...", ShowFindCode),
            Item("Edit.FindNext", "Find &Next", () => view.FindNext()),
            Item("Edit.FindPrevious", "Find Pre&vious", () => view.FindNext(true)),
            Item("Edit.GoTo", "&Go To...", AskPage)));

        draftItem = Item("View.Draft", "&Draft", () => SetViewMode(ViewMode.Draft));
        pageItem = Item("View.Page", "&Page", () => SetViewMode(ViewMode.Page));
        quickCorrectItem = Item("Tools.QuickCorrect", "&QuickCorrect", () => view.QuickCorrectEnabled = !view.QuickCorrectEnabled);
        quickCorrectItem.Checked = true;
        spellItem = Item("Tools.SpellAsYouGo", "Spell &as You Go", () => view.SpellCheckAsYouGo = !view.SpellCheckAsYouGo);
        spellItem.Checked = true;
        twoPagesItem = Item("View.TwoPages", "&Two Pages", () => SetViewMode(ViewMode.TwoPages));
        revealItem = Item("View.RevealCodes", "Reveal &Codes", () => SetRevealCodes(!revealVisible));
        shadowItem = Item("View.ShadowCursor", "&Shadow Cursor", () => view.ShadowCursor = !view.ShadowCursor);
        guidelinesItem = Item("View.Guidelines", "&Guidelines", () => view.ShowGuidelines = !view.ShowGuidelines);
        rulerItem = Item("View.Ruler", "&Ruler", () => ruler.Visible = !ruler.Visible);
        foreach (var (text, pos) in new[] { ("&Bottom", RevealCodesPosition.Bottom), ("&Left", RevealCodesPosition.Left), ("&Right", RevealCodesPosition.Right) })
        {
            var item = Item("RevealCodes." + pos, text, () => SetRevealPosition(pos));
            revealPositionItems.Add(item);
        }

        workspaceItems.Clear();
        workspaceItems.Add(Item("Workspace.Standard", "&Standard", () => SetWorkspace(Workspace.Standard)));
        workspaceItems.Add(Item("Workspace.WordLike", "&Word-like Keys", () => SetWorkspace(Workspace.WordLike)));
        workspaceItems.Add(Item("Workspace.Classic", "&Classic (blue screen)", () => SetWorkspace(Workspace.Classic)));

        themeItems.Clear();
        foreach (var (text, choice) in new[] { ("&System", ThemeChoice.System), ("&Light", ThemeChoice.Light), ("&Dark", ThemeChoice.Dark) })
            themeItems.Add(Item("Theme." + choice, text, () => SetTheme(choice)));
        darkPageItem = Item("View.DarkPage", "Dark &Page", () => SetDarkPage(!settings.DarkPage));

        menu.Items.Add(SubMenu("&View",
            draftItem,
            pageItem,
            twoPagesItem,
            Sep(),
            SubMenu("&Zoom",
                Item("Zoom.50", "&50%", () => view.Zoom = 0.5),
                Item("Zoom.75", "&75%", () => view.Zoom = 0.75),
                Item("Zoom.100", "&100%", () => view.Zoom = 1.0),
                Item("Zoom.150", "1&50%", () => view.Zoom = 1.5),
                Item("Zoom.200", "&200%", () => view.Zoom = 2.0),
                Item("Zoom.PageWidth", "Page &Width", ZoomPageWidth),
                Item("Zoom.FullPage", "&Full Page", ZoomFullPage)),
            Sep(),
            revealItem,
            SubMenu("Reveal Codes &Position", [.. revealPositionItems]),
            SubMenu("&Workspace", [.. workspaceItems]),
            rulerItem,
            guidelinesItem,
            shadowItem,
            Sep(),
            SubMenu("T&heme", [.. themeItems, Sep(), darkPageItem]),
            Item("View.SearchCommands", "Search Co&mmands...", OpenSearch)));

        menu.Items.Add(SubMenu("&Insert",
            Item("Insert.Date", "&Date/Time", InsertDate),
            Item("Insert.Symbol", "&Symbol...", ShowSymbols),
            Item("Insert.PageBreak", "&Page Break", () => InsertCode(Element.HPg)),
            Item("Insert.ColumnBreak", "Column Brea&k", () => InsertCode(new Element(CodeKind.ColumnBreak))),
            Sep(),
            Item("Insert.HeaderA", "Header &A...", () => EditHeaderFooter(true)),
            Item("Insert.FooterA", "&Footer A...", () => EditHeaderFooter(false)),
            Item("Insert.HeaderB", "Header &B (even pages)...", () => EditHeaderFooter(true, true)),
            Item("Insert.FooterB", "Footer B (even pages)...", () => EditHeaderFooter(false, true)),
            Item("Insert.Footnote", "&Footnote...", () => InsertFootnote(false)),
            Item("Insert.Endnote", "&Endnote...", () => InsertFootnote(true)),
            Item("Insert.Bullets", "&Bullets", () => view.ToggleList(false)),
            Item("Insert.Numbering", "&Numbering", () => view.ToggleList(true)),
            SubMenu("&Outline",
                Item("Outline.Numbers", "&Outline Numbers", () => view.ToggleOutline()),
                Item("Outline.Demote", "&Demote (next level)", () => view.ChangeOutlineLevel(1)),
                Item("Outline.Promote", "&Promote (previous level)", () => view.ChangeOutlineLevel(-1))),
            Item("Insert.PageNumber", "Page &Number...", InsertPageNumber),
            Item("Insert.Table", "&Table...", CreateTable),
            Item("Insert.Image", "&Image...", InsertPicture),
            Item("Insert.Equation", "E&quation...", EditEquation),
            Item("Insert.FormField", "Fo&rm Field...", EditFormField),
            Item("Insert.HorizontalLine", "&Horizontal Line", () => view.InsertHorizontalLine()),
            Item("Insert.TextBox", "Text &Box...", InsertTextBox)));

        justifyItems.Clear();
        foreach (var (text, j, name) in new[]
                 {
                     ("&Left", Justification.Left, "Justify.Left"), ("&Center", Justification.Center, "Justify.Center"),
                     ("&Right", Justification.Right, "Justify.Right"), ("&Full", Justification.Full, "Justify.Full"),
                     ("&All", Justification.FullAllLines, "Justify.All"),
                 })
        {
            justifyItems.Add(Item(name, text, () => view.SetJustification(j)));
        }

        menu.Items.Add(SubMenu("F&ormat",
            Item("Format.Font", "&Font...", ShowFontDialog),
            SubMenu("&Text",
                boldItem,
                italicItem,
                underlineItem,
                Item("Font.DoubleUnderline", "&Double Underline", () => view.ToggleAttribute(Attr.DoubleUnderline)),
                Item("Font.Strikeout", "&Strikeout", () => view.ToggleAttribute(Attr.Strikeout)),
                Item("Font.Superscript", "Su&perscript", () => view.ToggleAttribute(Attr.Superscript)),
                Item("Font.Subscript", "Su&bscript", () => view.ToggleAttribute(Attr.Subscript)),
                Item("Font.SmallCaps", "S&mall Caps", () => view.ToggleAttribute(Attr.SmallCaps)),
                Item("Font.Redline", "&Redline", () => view.ToggleAttribute(Attr.Redline))),
            Item("Format.CopyFormat", "&QuickFormat: Copy Format", view.CopyFormat),
            Item("Format.ApplyFormat", "QuickFormat: &Apply Format", view.ApplyFormat),
            SubMenu("&Justification", [.. justifyItems]),
            SubMenu("Line &Spacing",
                Item("Spacing.Single", "&Single", () => SetSpacing(1)),
                Item("Spacing.OneAndHalf", "&1.5 lines", () => SetSpacing(1.5)),
                Item("Spacing.Double", "&Double", () => SetSpacing(2))),
            Sep(),
            Item("Format.Page", "&Margins / Page Setup...", ShowPageSetup),
            Item("Format.MakeItFit", "Make It &Fit...", ShowMakeItFit),
            Item("Format.Styles", "&Styles...", ShowStyles),
            Item("Format.TabSet", "&Tab Set...", ShowTabSet),
            Item("Format.Columns", "&Columns...", ShowColumns),
            Item("Format.Indent", "&Indent", () => InsertCode(new Element(CodeKind.Indent))),
            Item("Format.DoubleIndent", "Dou&ble Indent", () => InsertCode(new Element(CodeKind.IndentBoth))),
            Item("Format.HangingIndent", "&Hanging Indent", () => { InsertCode(new Element(CodeKind.Indent)); InsertCode(new Element(CodeKind.BackTab)); }),
            Item("Format.CenterLine", "Ce&nter Line", () => InsertCode(new Element(CodeKind.Center))),
            Item("Format.FlushRight", "Flus&h Right", () => InsertCode(new Element(CodeKind.FlushRight)))));

        menu.Items.Add(SubMenu("T&able",
            Item("Table.Create", "&Create...", CreateTable),
            Item("Table.InsertRow", "Insert &Row", () => view.InsertTableRow()),
            Item("Table.NextCell", "&Next Cell", () => view.MoveToCell(1)),
            Item("Table.Format", "&Format...", ShowTableFormat),
            Item("Table.Borders", "&Borders / Fill...", ShowTableFormat),
            Item("Table.JoinCell", "&Join Cell Right", () => view.JoinCellRight()),
            Item("Table.SplitCell", "&Split Cell", () => view.SplitCell()),
            Item("Table.Delete", "&Delete Table", () => view.DeleteTable()),
            Item("Table.Formula", "&Formula...", ShowFormula)));

        menu.Items.Add(SubMenu("&Tools",
            Item("Tools.SpellCheck", "&Spell Check...", ShowSpellCheck),
            spellItem,
            Item("Tools.Thesaurus", "&Thesaurus...", ShowThesaurus),
            Item("Tools.GrammarCheck", "&Grammar Check...", ShowGrammarCheck),
            quickCorrectItem,
            Sep(),
            Item("Tools.WordCount", "&Word Count", ShowWordCount),
            Item("Tools.Sort", "&Sort...", ShowSort),
            Item("Tools.Merge", "&Merge...", ShowMerge),
            SubMenu("&Redact",
                Item("Tools.MarkForRedaction", "&Mark / Unmark Text", MarkForRedaction),
                Item("Tools.SaveRedacted", "&Save Redacted Copy...", ShowRedaction)),
            ReferencesMenu(),
            MacroMenu(),
            Sep(),
            Item("Tools.Settings", "Se&ttings...", ShowSettings)));

        windowMenu = SubMenu("&Window");
        menu.Items.Add(windowMenu);

        menu.Items.Add(SubMenu("&Help",
            Item("Help.Keys", "&Keys...", ShowKeys),
            Item("Help.About", "&About Majorsilence.WP", ShowAbout)));
    }

    private void RebuildWindowMenu()
    {
        if (windowMenu is null) return;
        while (windowMenu.DropDownItems.Count > 0) windowMenu.DropDownItems.RemoveAt(0);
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

    internal void SetFont(string name)
    {
        var (s, e) = view.Selection;
        Formatting.SetFont(view.Document, s, e, name);
        recorder?.Add("Font", [name]);
    }

    internal void SetFontSize(double points)
    {
        var (s, e) = view.Selection;
        Formatting.SetFontSize(view.Document, s, e, points);
        recorder?.Add("FontSize", [points]);
    }

    internal void SetSpacing(double spacing)
    {
        recorder?.Add("LineSpacing", [spacing]);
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
        using var dialog = new TextBoxDialog(existing?.Text ?? "", existing?.Width ?? 3, alignment, existing?.Floating ?? false);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (at >= 0) view.EditTextBox(at, dialog.BoxText, dialog.BoxWidth, dialog.Alignment, dialog.Floating);
        else view.InsertTextBox(dialog.BoxText, dialog.BoxWidth, dialog.Alignment, dialog.Floating);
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

    private void AskPage()
    {
        var pages = view.TextLayout.Pages.Count;
        var answer = Prompt.Ask(this, "Go To", $"Page number (1 to {pages}):", "1");
        if (answer is null || !int.TryParse(answer, out var page)) return;
        GoToPage(page);
    }

    internal void GoToPage(int page)
    {
        recorder?.Add("GoToPage", [(double)page]);
        page = Math.Clamp(page, 1, view.TextLayout.Pages.Count);
        var first = view.TextLayout.Pages[page - 1].Lines.FirstOrDefault();
        view.CaretIndex = first?.Start ?? view.Document.Count;
    }

    private void ShowFontDialog()
    {
        using var dialog = new FontDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var f = dialog.Font;
        var doc = view.Document;
        doc.BeginGroup("Font");
        try
        {
            SetFont(f.FamilyName);
            SetFontSize(f.SizeInPoints);
        }
        finally { doc.EndGroup(); }
    }

    private void ShowSettings()
    {
        KeepViewSettings();
        using var dialog = new SettingsDialog(settings);
        while (true)
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (dialog.Problem is not { } problem) break;
            MessageBox.Show(this, problem, "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        ApplySettings(dialog.Result.Normalised());
        UpdateBars();
        SaveSettings();
    }

    private void InsertFootnote(bool endnote)
    {
        using var dialog = new FootnoteDialog(endnote);
        if (dialog.ShowDialog(this) == DialogResult.OK) view.InsertFootnote(dialog.Note, endnote);
    }

    // Edits the selected equation, or makes a new one.
    private void EditEquation()
    {
        using var dialog = new EquationDialog(view.SelectedEquation, view.Document.StateAt(view.CaretIndex));
        if (dialog.ShowDialog(this) == DialogResult.OK) view.InsertEquation(dialog.Equation);
    }

    // Edits the selected form field, or makes a new one.
    private void EditFormField()
    {
        var selected = view.SelectedFormField;
        var doc = view.Document;
        var taken = Enumerable.Range(0, doc.Count).Select(i => doc[i].Data as FormFieldData).Where(f => f is not null && !ReferenceEquals(f, selected)).Select(f => f!.Name).ToHashSet(StringComparer.Ordinal);
        using var dialog = new FormFieldDialog(selected, taken);
        if (dialog.ShowDialog(this) == DialogResult.OK) view.InsertFormField(dialog.Field);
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
        if (dialog.MatchLines) Formatting.SetLineSpacing(view.Document, 0, view.Document.Count, Math.Round(view.TextLayout.PleadingSpacing, 2));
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
