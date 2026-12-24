using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    // In a window narrower than this the panel lies over the page instead of beside it.
    private const int PanelBeside = 1000;
    private readonly SidePanel panel;
    private readonly PanelStrip strip = new() { Dock = DockStyle.Right };
    private ToolStripMenuItem? panelItem;

    /// <summary>Gets the side panel.</summary>
    internal SidePanel Panel => panel;

    private SidePanel MakePanel()
        => new(view, name => RunCommand(name),
            () => settings.GrammarCheck ? new GrammarClient(settings.GrammarAddress, settings.GrammarLanguage, settings.GrammarAllowRemote) : null, SaveRedacted,
            new PropertyHost(name => RunCommand(name), CurrentState, SetFont, SetFontSize, Say),
            symbol =>
            {
                view.TypeText(symbol);
                view.Focus();   // so that what is typed next goes on after it
                UpdateBars();
            })
        { Dock = DockStyle.Right };

    // Opens Properties at a field, on the named page of ordinary text or the page that fits what is selected.
    private void ShowProperties(Control field, int? page = null)
    {
        panel.Show(PanelSection.Properties, page, true);
        if (field.Parent == panel.Page) field.Focus();
    }

    // Does what a macro statement says, and writes it down while a macro is recorded.
    internal void Say(string statement, object[] values)
    {
        switch (statement)
        {
            case "PaperSize":
                var paper = PagePropertiesPage.Papers.First(p => p.Name == (string)values[0]);
                view.Document.ChangePage("Paper size", p => (p.Width, p.Height) = (paper.Width, paper.Height));
                break;
            case "Margins":
                view.Document.ChangePage("Margins", p => (p.Left, p.Right, p.Top, p.Bottom) = ((double)values[0], (double)values[1], (double)values[2], (double)values[3]));
                break;
            case "Columns":
                view.Document.ChangePage("Columns", p => (p.Columns, p.ColumnGap) = ((int)(double)values[0], (double)values[1]));
                break;
            case "TabStops":
                view.Document.ChangePage("Tab stops", p =>
                {
                    p.TabInterval = (double)values[0];
                    p.TabStops.Clear();
                    p.TabStops.AddRange(TabPropertiesPage.ParseStops((string)values[1]));
                });
                break;
            case "PleadingPaper": SetPleading((int)(double)values[0]); break;
            case "SpaceToPleading":
                if (view.Document.Page.PleadingLines > 0) SpaceToPleading();
                break;
            case "SaveStyle": view.SaveStyle((string)values[0]); break;
            case "DeleteStyle": view.Document.SetStyle((string)values[0], null); break;
            case "ObjectWidth": view.SetObjectWidth((double)values[0]); break;
            case "ObjectText": view.SetObjectText((string)values[0]); break;
            case "HeaderRows": view.SetHeaderRows((int)(double)values[0]); break;
            case "TableBorders": view.SetTableFormat(view.TableFormat()?.Widths, Enum.Parse<TableBorders>((string)values[0], true)); break;
            case "TableColumnWidths":
                if (view.TableFormat() is { } now && TablePropertiesPage.ParseWidths((string)values[0], now.Widths.Length) is { } widths) view.SetTableFormat(widths, now.Borders);
                break;
            case "TableFill":
                view.SetTableFill(Enum.Parse<TableScope>((string)values[0], true), TablePropertiesPage.ParseColor((string)values[1]) ?? -1);
                break;
        }

        recorder?.Add(statement, values);
        UpdateBars();
    }

    // Turning pleading paper on spaces the text to stand beside the numbers; it is all one step.
    private void SetPleading(int lines)
    {
        var was = view.Document.Page.PleadingLines;
        view.Document.BeginGroup("Pleading paper");
        try
        {
            if (view.Document.ChangePage("Pleading paper", p => p.PleadingLines = lines) && was == 0 && lines > 0) SpaceToPleading();
        }
        finally { view.Document.EndGroup(); }
    }

    private void SpaceToPleading()
        => Formatting.SetLineSpacing(view.Document, 0, view.Document.Count, Math.Round(view.TextLayout.PleadingSpacing, 2));

    // A text box near the caret is selected and its text is there to change; otherwise a new one is put in first.
    private void InsertTextBox()
    {
        var at = view.TextBoxNearCaret();
        if (at < 0)
        {
            view.InsertTextBox("Text", 3, Justification.Left);
            at = view.TextBoxNearCaret();
        }

        if (at < 0) return;
        view.Select(at, at + 1);
        EditBoxText();
    }

    private void EditBoxText()
    {
        ShowProperties(panel.BoxProperties.TextField!);
        panel.BoxProperties.TextField!.SelectAll();
    }

    private void EditObject()
    {
        if (view.SelectedObject is not (>= 0 and var at)) return;
        switch (view.Document[at].Kind)
        {
            case CodeKind.TextBox: EditBoxText(); break;
            case CodeKind.Equation: EditEquation(); break;
            case CodeKind.FormField: EditFormField(); break;
            default: ShowProperties(panel.PictureProperties.WidthBox); break;
        }
    }

    private void ConnectPanel()
    {
        panel.Changed += () => { PlacePanel(); strip.Open = panel.Visible ? panel.Section : null; UpdateBars(); };
        // The blue screen has nothing on it but the text, so there Esc closes the panel as well.
        panel.LeaveRequested += () =>
        {
            if (settings.Workspace == Workspace.Classic && panel.Visible) panel.Close();
            else view.Focus();
        };
        strip.Pressed += section =>
        {
            if (panel.Visible && panel.Section == section) panel.Close();
            else panel.Show(section, null, false);
        };
        strip.SizeChanged += (_, _) => PlacePanel();
        strip.LocationChanged += (_, _) => PlacePanel();
        SizeChanged += (_, _) => PlacePanel();
    }

    private void ShowPanel(PanelSection section, int tab) => panel.Show(section, tab, true);

    private void TogglePanel()
    {
        if (panel.Visible) panel.Close();
        else panel.Show(panel.Section, null, false);
    }

    private void PlacePanel()
    {
        if (panel is null) return;
        if (ClientSize.Width >= PanelBeside)
        {
            if (panel.Dock == DockStyle.Right) return;
            panel.Dock = DockStyle.Right;
            panel.Width = SidePanel.PanelWidth;
            // Next to the strip and inside it, so beside the ruler and under the tabs.
            var (at, outside) = (Controls.GetChildIndex(panel), Controls.GetChildIndex(strip));
            Controls.SetChildIndex(panel, at < outside ? outside - 1 : outside);
            return;
        }

        if (panel.Dock != DockStyle.None)
        {
            panel.Dock = DockStyle.None;
            panel.BringToFront();
        }

        // On the blue screen there is no strip to be beside.
        var place = strip.Visible
            ? new Rectangle(strip.Left - SidePanel.PanelWidth, strip.Top, SidePanel.PanelWidth, strip.Height)
            : new Rectangle(ClientSize.Width - SidePanel.PanelWidth, 0, SidePanel.PanelWidth, statusLine.Top);
        if (panel.Bounds != place) panel.Bounds = place;
    }

    // F6 goes through what is on the screen: the page, the command bar, the panel.
    private void NextArea()
    {
        if (panel.ContainsFocus) view.Focus();
        else if (bar.ContainsFocus) { if (panel.Visible) panel.FocusPage(); else view.Focus(); }
        else if (bar.Visible) bar.EnterBar();
        else if (panel.Visible) panel.FocusPage();
    }

    // A field of the panel has its own copy, paste and undo; looking for things works from there as well.
    private static bool ForThePageOnly(string command)
        => command.StartsWith("Edit.", StringComparison.Ordinal) && command is not ("Edit.Find" or "Edit.Replace" or "Edit.FindNext" or "Edit.FindPrevious" or "Edit.FindCode" or "Edit.GoTo");

    private void SaveRedacted(RedactionOptions options)
    {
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
}
