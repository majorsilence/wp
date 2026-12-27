using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;

namespace Majorsilence.WP;

/// <summary>Where Reveal Codes sits relative to the document.</summary>
public enum RevealCodesPosition
{
    /// <summary>Below the document.</summary>
    Bottom,
    /// <summary>Left of the document.</summary>
    Left,
    /// <summary>Right of the document.</summary>
    Right,
}

/// <summary>The application window: menu bar, command bar, ruler, document window, Reveal Codes and status line.</summary>
public sealed partial class MainForm : Form
{
    private readonly MenuStrip menu = new();
    private readonly CommandBar bar = new() { Dock = DockStyle.Top };
    private readonly CommandSearch search;
    private readonly CommandSearchButton searchButton = new();
    private readonly StatusLine statusLine = new() { Dock = DockStyle.Bottom };
    private readonly DocumentTabs tabs = new() { Dock = DockStyle.Top, Visible = false };
    private readonly SplitContainer split = new() { Dock = DockStyle.Fill };
    private readonly DocumentView view = new();
    private readonly RevealCodesView reveal;
    private readonly RulerControl ruler;
    private readonly List<OpenDocument> documents = [];
    private OpenDocument current;
    private int untitledCount;
    private bool updatingBars;
    private RevealCodesPosition revealPosition = RevealCodesPosition.Bottom;

    /// <summary>Creates the window with one empty document.</summary>
    public MainForm()
    {
        Text = "Majorsilence.WP";
        Width = 1200;
        Height = 780;
        reveal = new RevealCodesView(view) { Dock = DockStyle.Fill };
        ruler = new RulerControl(view) { Dock = DockStyle.Top };
        view.Dock = DockStyle.Fill;

        view.EditingShortcuts = false;   // the workspace has them

        search = new CommandSearch(SearchableCommands);
        panel = MakePanel();
        BuildMenus();
        AddKeyCommands();
        BuildBar();
        BuildStatusLine();
        BuildTabs();

        Controls.Add(ruler);
        Controls.Add(panel);
        Controls.Add(strip);
        Controls.Add(tabs);
        Controls.Add(bar);
        menu.AccessibleName = "Menu bar";
        Controls.Add(menu);
        Controls.Add(statusLine);
        MainMenuStrip = menu;
        ApplyRevealLayout(false);   // adds the document view
        Controls.Add(searchButton);
        Controls.Add(search);
        ConnectSearch();
        ConnectPanel();
        Controls.Add(start);
        ConnectStartPage();
        ConfirmDiscardRecovery = question => MessageBox.Show(this, question, "Recover documents", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;

        current = new OpenDocument(new WpDocument(), NextUntitled());
        documents.Add(current);
        ShowDocument(current);

        view.SelectionChanged += (_, _) => UpdateBars();
        view.Performed += (name, values, counts) => recorder?.Add(name, values, counts);
        view.TextBoxActivated += (_, _) => EditBoxText();
        view.EquationActivated += (_, _) => EditEquation();
        view.NoteActivated += (_, _) => EditNote(view.NoteNearCaret());
        view.FormFieldActivated += (_, _) => EditFormField();
        view.ZoomChanged += (_, _) => UpdateBars();
        view.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Right) PageMenu().Show(view, e.Location);
        };
        reveal.CodeActivated += (_, index) => EditCode(index);
        FormClosing += OnFormClosing;
        autosaveTimer.Tick += (_, _) => AutosaveNow();
        autosaveTimer.Start();
        ApplySettings(AppSettings.Load());
        UpdateBars();
    }

    private AppSettings settings = new();

    /// <summary>Puts the settings into effect.</summary>
    internal void ApplySettings(AppSettings settings)
    {
        this.settings = settings;
        autosaveTimer.Interval = settings.AutosaveSeconds * 1000;
        view.SpellCheckAsYouGo = settings.SpellAsYouGo;
        view.QuickCorrectEnabled = settings.QuickCorrect;
        view.Mode = settings.Workspace == Workspace.Classic ? ViewMode.Draft : settings.View;
        ApplyWorkspace(settings.Workspace);
    }

    private readonly Majorsilence.Forms.Timer autosaveTimer = new() { Interval = 120_000 };

    /// <summary>Writes a recovery copy of every document with unsaved changes. Runs every two minutes.</summary>
    public void AutosaveNow()
    {
        foreach (var d in documents)
        {
            if (!d.Document.Modified) continue;
            try { FileOperations.WriteAutosave(d.AutosaveId, d.Document, d.Title); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* try again next time */ }
        }
    }

    /// <summary>Offers to open recovery copies left by a session that did not end cleanly, and removes them.</summary>
    public void OfferRecovery()
    {
        var files = Unsaved();
        if (files.Count == 0) return;
        var answer = MessageBox.Show(this, $"{files.Count} unsaved document(s) from an earlier session were found. Recover them?", "Recover documents", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes) Restore(files);
        else
            foreach (var each in files) FileOperations.DeleteAutosave(Path.GetFileNameWithoutExtension(each.File));
        unsaved = [];
    }

    /// <summary>Gets the document view (for tests and automation).</summary>
    public DocumentView View => view;

    /// <summary>Gets the Reveal Codes view.</summary>
    public RevealCodesView Reveal => reveal;

    private string NextUntitled() => "Document" + ++untitledCount;

    // ---- documents -------------------------------------------------------------------------------------------------

    private void ShowDocument(OpenDocument doc)
    {
        HideStartPage();
        current.Caret = view.CaretIndex;
        current = doc;
        doc.Document.Changed -= OnDocumentChanged;
        doc.Document.Changed += OnDocumentChanged;
        view.Document = doc.Document;
        view.CaretIndex = Math.Min(doc.Caret, doc.Document.Count);
        view.Focus();
        panel.DocumentShown();
        UpdateTitle();
        RebuildWindowMenu();
        UpdateBars();
    }

    // This can come before the view has seen the change, so only what does not ask the view anything happens here.
    private void OnDocumentChanged(DocumentChange change)
    {
        HideStartPage();
        panel.DocumentEdited(change);
        ShowTitle();
    }

    private void ShowTitle()
    {
        Text = start.Visible ? "Majorsilence.WP" : $"{(current.Document.Modified ? "*" : "")}{current.Title} - Majorsilence.WP";
        UpdateTabs();
    }

    private void UpdateTitle()
    {
        ShowTitle();
        UpdateStatus();
    }

    /// <summary>Opens a document in a new window of the application and shows it.</summary>
    public void OpenDocument(WpDocument document, string title)
    {
        var doc = new OpenDocument(document, title);
        // A fresh, untouched untitled document is replaced rather than left behind.
        if (documents.Count == 1 && !current.Document.Modified && current.Document.FilePath is null && current.Document.Count == 0)
        {
            documents.Clear();
            current = doc;
        }

        documents.Add(doc);
        ShowDocument(doc);
    }

    private bool ConfirmDiscard(OpenDocument doc)
    {
        if (!doc.Document.Modified) return true;
        var answer = MessageBox.Show(this, $"Save changes to {doc.Title}?", "Majorsilence.WP", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel) return false;
        if (answer == DialogResult.No) return true;
        var saved = current;
        if (doc != current) ShowDocument(doc);
        var ok = SaveCurrent(false);
        _ = saved;
        return ok;
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        panel.CommitTyped();
        foreach (var d in documents.ToArray())
        {
            if (!ConfirmDiscard(d)) { e.Cancel = true; return; }
        }

        foreach (var d in documents) FileOperations.DeleteAutosave(d.AutosaveId);
    }

    private void CloseCurrent() => CloseDocument(current);

    private void CloseDocument(OpenDocument closing)
    {
        var (shown, at) = (current, documents.IndexOf(closing));
        if (!ConfirmDiscard(closing)) return;
        FileOperations.DeleteAutosave(closing.AutosaveId);
        closing.Document.Changed -= OnDocumentChanged;
        documents.Remove(closing);
        if (documents.Count == 0)
        {
            var fresh = new OpenDocument(new WpDocument(), NextUntitled());
            documents.Add(fresh);
            current = fresh;
            ShowDocument(fresh);
            if (settings.StartPage && settings.Workspace != Workspace.Classic) ShowStartPage();
        }
        else ShowDocument(shown != closing ? shown : documents[Math.Min(at, documents.Count - 1)]);   // the one that takes its place
    }

    private void NewDocument() => OpenDocument(new WpDocument(), NextUntitled());

    private void OpenFile()
    {
        using var dialog = new OpenFileDialog { Filter = FileOperations.OpenFilter, Title = "Open" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        OpenPath(dialog.FileName);
    }

    /// <summary>Opens a file, showing a message if it cannot be read.</summary>
    public bool OpenPath(string path)
    {
        var existing = documents.FirstOrDefault(d => string.Equals(d.Document.FilePath, path, StringComparison.Ordinal));
        if (existing is not null) { ShowDocument(existing); Remember(path); return true; }
        try
        {
            var name = Path.GetFileName(path);
            string? note = null;
            OpenDocument(FileOperations.Load(path, () => Prompt.Ask(this, "Open " + name, "Password:", secret: true), text => note = text), name);
            Remember(path);
            if (note is not null) MessageBox.Show(this, note, "Open PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Open", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private bool SaveCurrent(bool saveAs)
    {
        var path = current.Document.FilePath;
        if (saveAs || path is null)
        {
            using var dialog = new SaveFileDialog { Filter = FileOperations.SaveFilter, Title = "Save As", FileName = current.Title, DefaultExt = "wpd" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            path = dialog.FileName;
            if (!Path.HasExtension(path)) path += ".wpd";
        }

        // The warning is about the .wpd writer; .txt holds text only, and DOCX and ODT keep these.
        if (!path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".odt", StringComparison.OrdinalIgnoreCase)
            && FileOperations.Wp6Losses(current.Document) is { } losses
            && MessageBox.Show(this, "Saving as a WordPerfect file would lose:\n\n" + losses + "\n\nSave anyway? (Export to DOCX or ODT keeps them.)",
                "Save", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return false;

        if (path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) && !ConfirmMarks("Save")) return false;

        try
        {
            FileOperations.Save(current.Document, path);
            FileOperations.DeleteAutosave(current.AutosaveId);
            current.Title = Path.GetFileName(path);
            Remember(path);
            UpdateTitle();
            RebuildWindowMenu();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Save", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    // Text marked for redaction is still in an ordinary copy, which is easy to miss.
    private bool ConfirmMarks(string title)
        => Redaction.Marks(current.Document).Count == 0
           || MessageBox.Show(this, "Text is marked for redaction, but this copy will still contain it. Use Tools > Redact > Save Redacted Copy to remove it.\n\nGo on anyway?",
               title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;

    private void ExportCopy()
    {
        if (!ConfirmMarks("Export")) return;
        using var dialog = new SaveFileDialog { Filter = FileOperations.ExportFilter, Title = "Export", FileName = Path.GetFileNameWithoutExtension(current.Title) };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var path = dialog.FileName;
        if (!Path.HasExtension(path)) path += ".docx";
        try
        {
            if (path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) WritePdf(path);
            else FileOperations.Export(current.Document, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SaveAsPdf()
    {
        if (!ConfirmMarks("Save as PDF")) return;
        using var dialog = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", Title = "Save as PDF", FileName = Path.GetFileNameWithoutExtension(current.Title), DefaultExt = "pdf" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var path = dialog.FileName;
        if (!Path.HasExtension(path)) path += ".pdf";
        try { WritePdf(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Save as PDF", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void PublishToEbook()
    {
        if (!ConfirmMarks("Publish to eBook")) return;
        using var dialog = new EpubDialog(Path.GetFileNameWithoutExtension(current.Title));
        EpubInfo? info;
        while (true)
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            info = dialog.Read(out var problem);
            if (info is not null) break;
            MessageBox.Show(this, problem, "Publish to eBook", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        using var save = new SaveFileDialog { Filter = "eBook (*.epub)|*.epub", Title = "Publish to eBook", FileName = Path.GetFileNameWithoutExtension(current.Title), DefaultExt = "epub" };
        if (save.ShowDialog(this) != DialogResult.OK) return;
        var path = Path.HasExtension(save.FileName) ? save.FileName : save.FileName + ".epub";
        try { FileOperations.WriteEpub(current.Document, info, path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Publish to eBook", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Writes the current document's pages, as laid out for the screen, to a PDF.</summary>
    public void WritePdf(string path) => WritePdf(path, null);

    internal void WritePdf(string path, BatesStamp? bates)
    {
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, FileOperations.ToPdf(current.Document, view.TextLayout, current.Title, bates));
        File.Move(temp, path, true);
    }

    private void PrintDocument()
    {
        if (!ConfirmMarks("Print")) return;
        using var printDoc = DocumentPrinter.Create(current.Document, view.TextLayout, current.Title);
        printDoc.Print();
    }

    private void PrintPreview()
    {
        using var printDoc = DocumentPrinter.Create(current.Document, view.TextLayout, current.Title);
        using var preview = new PrintPreviewDialog { Document = printDoc };
        preview.ShowDialog(this);
    }

    // ---- Reveal Codes ----------------------------------------------------------------------------------------------

    /// <summary>Shows or hides Reveal Codes.</summary>
    public void SetRevealCodes(bool show)
    {
        ApplyRevealLayout(show);
        UpdateBars();
    }

    private void SetRevealPosition(RevealCodesPosition position)
    {
        revealPosition = position;
        ApplyRevealLayout(revealVisible);
        UpdateBars();
    }

    // Reveal Codes hidden: the document view is the form's own fill control, with no SplitContainer (a collapsed Panel2 left
    // Panel1 at its splitter distance before the Forms fix, so the app does not depend on that fix). Shown: a split holds both.
    private void ApplyRevealLayout(bool show)
    {
        SuspendLayout();
        Controls.Remove(split);
        Controls.Remove(view);
        split.Panel1.Controls.Clear();
        split.Panel2.Controls.Clear();
        view.Dock = DockStyle.Fill;
        reveal.Dock = DockStyle.Fill;
        if (!show)
        {
            Controls.Add(view);
        }
        else
        {
            split.Orientation = revealPosition == RevealCodesPosition.Bottom ? Orientation.Horizontal : Orientation.Vertical;
            if (revealPosition == RevealCodesPosition.Left)
            {
                split.Panel1.Controls.Add(reveal);
                split.Panel2.Controls.Add(view);
            }
            else
            {
                split.Panel1.Controls.Add(view);
                split.Panel2.Controls.Add(reveal);
            }

            Controls.Add(split);
        }

        // The fill control goes at the back of the child order (index 0) so the bars dock outside it.
        if (show) Controls.SetChildIndex(split, 0);
        else Controls.SetChildIndex(view, 0);
        ResumeLayout(true);

        if (show)
        {
            PerformLayout();
            split.SplitterDistance = revealPosition switch
            {
                RevealCodesPosition.Bottom => Math.Max(100, split.Height * 2 / 3),
                RevealCodesPosition.Left => Math.Max(150, split.Width / 3),
                _ => Math.Max(150, split.Width * 2 / 3),
            };
        }

        revealVisible = show;
        view.Focus();
    }

    private bool revealVisible;

    /// <summary>Gets whether Reveal Codes is showing.</summary>
    public bool IsRevealCodesShown => revealVisible;

    internal void EditCode(int index)
    {
        var e = view.Document[index];
        // The page of the panel shows what is in force just after the code, or the object the code is.
        switch (e.Kind)
        {
            case CodeKind.Font or CodeKind.FontSize or CodeKind.Color or CodeKind.LineSpacing or CodeKind.Justification or CodeKind.AttrOn or CodeKind.AttrOff:
                view.CaretIndex = index + 1;
                ShowProperties(e.Kind switch
                {
                    CodeKind.Justification => panel.TextProperties.AlignBox,
                    CodeKind.LineSpacing => panel.TextProperties.SpacingBox,
                    CodeKind.FontSize => panel.TextProperties.SizeBox,
                    _ => panel.TextProperties.FontBox,
                }, 0);
                break;
            case CodeKind.Footnote:
                EditNote(index);
                break;
            case CodeKind.TableStart:
                view.CaretIndex = index + 1;
                ShowProperties(panel.TableProperties.WidthsBox);
                break;
            case CodeKind.Picture or CodeKind.TextBox or CodeKind.Equation or CodeKind.FormField:
                view.Select(index, index + 1);
                panel.Show(PanelSection.Properties, null, true);
                break;
            default:
                MessageBox.Show(this, $"[{e.RevealName}] cannot be edited yet. Drag it out of Reveal Codes to delete it.", "Edit code", MessageBoxButtons.OK, MessageBoxIcon.Information);
                break;
        }
    }
}
