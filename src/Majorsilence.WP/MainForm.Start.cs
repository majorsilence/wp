using Majorsilence.Forms;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    // Commands that can be used from the start page without leaving it: they open a document themselves or change the window.
    private static readonly string[] StayOnStartPage = ["File.Open", "File.NewFromTemplate", "File.Exit", "Tools.Settings", "View.SearchCommands", "View.StartPage"];

    private readonly StartPage start = new();
    private List<Recovery>? unsaved;

    /// <summary>Gets the start page.</summary>
    internal StartPage Start => start;

    /// <summary>Gets whether the start page is shown.</summary>
    internal bool StartPageShown => start.Visible;

    private void ConnectStartPage()
    {
        start.NewChosen += template =>
        {
            if (template is null) HideStartPage();
            else if (Templates.Create(template) is { } doc) OpenDocument(doc, template + " " + NextUntitled());
        };
        start.OpenChosen += path =>
        {
            if (!OpenPath(path)) FillStartPage();   // a file that has gone leaves the list
        };
        start.BrowseChosen += () => RunCommand("File.Open");
        start.TemplatesChosen += () => RunCommand("File.NewFromTemplate");
        start.KeysChosen += workspace =>
        {
            SetWorkspace(workspace);
            if (workspace == Workspace.Classic) HideStartPage();
            else FillStartPage();
        };
        start.RestoreChosen += () =>
        {
            Restore(Unsaved());
            unsaved = [];
            if (start.Visible) FillStartPage();
        };
        start.DiscardChosen += () =>
        {
            var one = Unsaved().Count == 1 ? "the unsaved document" : $"the {Unsaved().Count} unsaved documents";
            if (!ConfirmDiscardRecovery($"Delete {one}? This cannot be undone.")) return;
            foreach (var each in Unsaved()) FileOperations.DeleteAutosave(Path.GetFileNameWithoutExtension(each.File));
            unsaved = [];
            FillStartPage();
        };
        start.Typed += text =>
        {
            HideStartPage();
            view.TypeText(text);
        };
        SizeChanged += (_, _) => PlaceStartPage();
    }

    /// <summary>Gets or sets how the user is asked before unsaved documents are deleted. Tests answer for the user.</summary>
    internal Func<string, bool> ConfirmDiscardRecovery { get; set; } = null!;

    /// <summary>What is shown when the program starts: the start page, or with it off only the question about unsaved documents.</summary>
    public void Welcome()
    {
        if (settings.StartPage && settings.Workspace != Workspace.Classic) ShowStartPage();
        else OfferRecovery();
    }

    private void ShowStartPage()
    {
        panel.CommitTyped();
        start.Visible = true;
        FillStartPage();
        PlaceStartPage();
        start.BringToFront();
        search.BringToFront();
        searchButton.BringToFront();
        start.FocusFirst();
        ShowTitle();
    }

    private void HideStartPage()
    {
        if (!start.Visible) return;
        start.Visible = false;
        view.Focus();
        ShowTitle();
    }

    private void FillStartPage()
        => start.Fill([.. settings.RecentFiles.Where(f => File.Exists(f.Path)).Take(7)], Unsaved(), settings.Workspace);

    // Everything below the menus.
    private void PlaceStartPage()
    {
        if (!start.Visible) return;
        var top = menu.Visible ? menu.Bottom : menu.Top;
        start.SetBounds(0, top, ClientSize.Width, Math.Max(0, ClientSize.Height - top));
    }

    // The recovery copies there when first asked: those this run writes later are not from last time.
    private List<Recovery> Unsaved()
        => unsaved ??= [.. FileOperations.FindAutosaves()
            .Where(f => documents.All(d => d.AutosaveId != Path.GetFileNameWithoutExtension(f)))
            .Select(f => new Recovery(f, FileOperations.AutosaveTitle(f), File.GetLastWriteTimeUtc(f)))
            .OrderByDescending(r => r.When)];

    private void Restore(IReadOnlyList<Recovery> copies)
    {
        var failed = new List<string>();
        foreach (var copy in copies)
        {
            try
            {
                var doc = FileOperations.Load(copy.File);
                doc.Modified = true;
                OpenDocument(doc, "Recovered " + (copy.Title.Length > 0 ? copy.Title : NextUntitled()));
                AutosaveNow();   // under its new name before the old copy goes
                FileOperations.DeleteAutosave(Path.GetFileNameWithoutExtension(copy.File));
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                failed.Add(copy.Title);
            }
        }

        if (failed.Count > 0)
            MessageBox.Show(this, "Could not be read: " + string.Join(", ", failed) + ". The recovery copy has been kept.", "Recover documents", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    // Remembers a file that was opened or saved, newest first.
    private void Remember(string path)
    {
        var full = Path.GetFullPath(path);
        settings.RecentFiles.RemoveAll(f => string.Equals(f.Path, full, StringComparison.Ordinal));
        settings.RecentFiles.Insert(0, new RecentFile(full, DateTime.UtcNow));
        settings.Save();   // a list that cannot be kept is not worth a message
    }
}
