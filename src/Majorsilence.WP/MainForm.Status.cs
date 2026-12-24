using Majorsilence.WP.Document;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    // Counting the words of a longer document waits for a pause in the typing.
    private const int CountAtOnce = 20_000;
    private readonly Majorsilence.Forms.Timer countTimer = new() { Interval = 600 };
    private StatusText documentText = null!;
    private StatusText positionText = null!;
    private StatusText modeText = null!;
    private StatusText wordText = null!;
    private StatusText savedText = null!;
    private (object? Document, long Version) counted;

    /// <summary>Gets the menu of a right click on the page.</summary>
    internal ContextMenuStrip PageMenu() => CommandMenu("Edit.Cut", "Edit.Copy", "Edit.Paste", null, "Edit.SelectAll");

    // ---- tabs ------------------------------------------------------------------------------------------------------

    private void BuildTabs()
    {
        tabs.TabChosen += i => ShowDocument(documents[i]);
        tabs.CloseChosen += i => CloseDocument(documents[i]);
        tabs.NewChosen += () => RunCommand("File.New");
    }

    // One document needs no tabs, and the blue screen has none.
    private void UpdateTabs()
    {
        if (current is null) return;
        tabs.Show([.. documents.Select(d => new DocumentTab(d.Title, d.Document.Modified, d.Document.FilePath ?? d.Title))], documents.IndexOf(current));
        var wanted = documents.Count > 1 && settings.Workspace != Workspace.Classic;
        if (tabs.Visible != wanted) tabs.Visible = wanted;
    }

    // ---- status line -----------------------------------------------------------------------------------------------

    private void BuildStatusLine()
    {
        documentText = statusLine.Add(new StatusText { Name = "Document" });
        positionText = statusLine.Add(new StatusText { Name = "Go to a page", Press = () => RunCommand("Edit.GoTo") });
        modeText = statusLine.Add(new StatusText { Name = "Insert or typeover", Press = PressMode });
        wordText = statusLine.Add(new StatusText { Name = "Word count", Press = () => RunCommand("Tools.WordCount") });
        savedText = statusLine.Add(new StatusText { Name = "Whether the changes are saved", Press = () => { if (current.Document.Modified) RunCommand("File.Save"); } });
        statusLine.ViewChosen += v => RunCommand(v switch { 0 => "View.Draft", 2 => "View.TwoPages", _ => "View.Page" });
        statusLine.ZoomChosen += zoom => view.Zoom = zoom;
        statusLine.ZoomMenu = () => CommandMenu("Zoom.50", "Zoom.75", "Zoom.100", "Zoom.150", "Zoom.200", null, "Zoom.PageWidth", "Zoom.FullPage");
        countTimer.Tick += (_, _) => { countTimer.Stop(); if (settings.Workspace != Workspace.Classic) CountWords(); ShowStatus(); };
    }

    // Stops what the text says is going on, or changes between insert and typeover.
    private void PressMode()
    {
        if (Recording) RunCommand("Macro.Record");
        else if (view.Block) RunCommand("Edit.Cancel");
        else view.Typeover = !view.Typeover;
        view.Focus();
        UpdateBars();
    }

    // What is selected or worked in, in place of the caret's position, or null in ordinary text.
    private string? WorkingOnText()
        => view.SelectedObject is >= 0 and var at
            ? view.Document[at].Kind switch
            {
                CodeKind.TextBox => $"Text box {view.ObjectWidth:0.00}\" wide",
                CodeKind.Picture => $"Picture {view.ObjectWidth:0.00}\" wide",
                CodeKind.Equation => "Equation",
                _ => "Form field",
            }
            : view.CaretCell is { } cell ? $"Table row {cell.Row}, column {cell.Column}" : null;

    private void UpdateStatus()
    {
        if (current is null || savedText is null) return;
        var classic = settings.Workspace == Workspace.Classic;
        var at = view.TextLayout.Locate(view.CaretIndex);
        var page = view.Document.Page;
        var line = page.Top + (at.Top + (at.Line?.Baseline ?? 0)) / 72.0;
        var across = page.Left + at.X / 72.0;
        documentText.Text = classic ? $"Doc {documents.IndexOf(current) + 1}  {current.Title}     F3 Keys   Alt+= Menu" : "";
        positionText.Text = (classic ? $"Pg {at.Page + 1}" : $"Page {at.Page + 1} of {view.TextLayout.Pages.Count}") + "   " + ((classic ? null : WorkingOnText()) ?? $"Ln {line:0.00}\"   Pos {across:0.00}\"");
        modeText.Text = Recording ? "Recording" : view.Block ? "Block on" : view.Typeover ? "Typeover" : "Insert";
        savedText.Text = classic ? "" : current.Document.Modified ? "Not saved" : current.Document.FilePath is null ? "" : "Saved";
        if (classic) (wordText.Text, counted) = ("", default);
        else if (counted != (view.Document, view.EditVersion))
        {
            countTimer.Stop();
            if (view.Document.Count <= CountAtOnce || counted.Document != view.Document) CountWords();
            else countTimer.Start();
        }

        ShowStatus();
    }

    private void ShowStatus()
    {
        statusLine.ShowControls = settings.Workspace != Workspace.Classic;
        statusLine.Show(view.Mode switch { ViewMode.Draft => 0, ViewMode.TwoPages => 2, _ => 1 }, view.Zoom);
    }

    private static int WordsIn(string text) => text.Split([' ', '\n', '\t', '\f'], StringSplitOptions.RemoveEmptyEntries).Length;

    private void CountWords()
    {
        counted = (view.Document, view.EditVersion);
        var words = WordsIn(view.Document.GetText());
        wordText.Text = words == 1 ? "1 word" : words.ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " words";
    }
}
