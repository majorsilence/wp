using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    // Everything the program can be told to do, by name. Keys and macros refer to these names.
    // Asks: whether it shows a dialog.
    private sealed record Command(string Label, Action Run, ToolStripMenuItem? Item, bool Asks = false);

    private readonly Dictionary<string, Command> commands = new(StringComparer.Ordinal);
    private readonly Dictionary<Keys, string> keys = [];
    private readonly List<(CommandBarItem Button, string Tip, string Command)> hints = [];
    private bool rulerWanted = true;
    private bool barsHidden;

    /// <summary>Gets the names of the commands.</summary>
    internal IReadOnlyCollection<string> CommandNames => commands.Keys;

    /// <summary>Gets what a key does in the current workspace, or null.</summary>
    internal string? CommandFor(Keys key) => keys.GetValueOrDefault(key);

    /// <summary>Runs a command by name. Returns whether there is one.</summary>
    internal bool RunCommand(string name)
    {
        if (!commands.TryGetValue(name, out var command)) return false;
        panel.CommitTyped();
        if (start.Visible && !StayOnStartPage.Contains(name) && !name.StartsWith("Workspace.", StringComparison.Ordinal)
            && !name.StartsWith("Theme.", StringComparison.Ordinal) && !name.StartsWith("Help.", StringComparison.Ordinal))
            HideStartPage();
        if (recorder is { } writer && !name.StartsWith("Macro.", StringComparison.Ordinal) && name is not ("View.SearchCommands" or "View.NextArea")) RunRecorded(writer, name, command);
        else command.Run();
        if (!IsDisposed) UpdateBars();   // a change to the text does not have to move the caret
        return true;
    }

    /// <summary>Handles the workspace's keys before the menus and the control with the focus see them.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!search.Visible && start.Visible && start.ContainsFocus)
        {
            if (keyData == Keys.Escape) { HideStartPage(); return true; }
            if (keys.TryGetValue(keyData, out var chosen) && !ForThePageOnly(chosen) && RunCommand(chosen)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Text typed in the search or in a list of the command bar has its own copy, paste and undo.
        if (!search.Visible && panel.ContainsFocus)
        {
            if (panel.HandleKey(keyData)) return true;
            if (keys.TryGetValue(keyData, out var command) && !ForThePageOnly(command) && RunCommand(command)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        var elsewhere = search.Visible || (bar.ContainsFocus && !bar.Focused);
        if (keys.TryGetValue(keyData, out var name) && !(elsewhere && (search.Visible || name.StartsWith("Edit.", StringComparison.Ordinal))) && RunCommand(name)) return true;
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // Commands that have keys but no place in the menus.
    private void AddKeyCommands()
    {
        commands.Add("Edit.Block", new("Block on or off", () => { view.Block = !view.Block; UpdateBars(); }, null));
        commands.Add("Edit.Cancel", new("Cancel the block", () => { view.Block = false; view.Select(view.CaretIndex, view.CaretIndex); }, null));
        commands.Add("Edit.Replace", new("Replace", () => { ShowPanel(PanelSection.Find, 0); panel.FindText.ReplaceBox.Focus(); }, null, true));
        commands.Add("Window.Next", new("Next document", () => ShowDocument(documents[(documents.IndexOf(current) + 1) % documents.Count]), null));
        commands.Add("Window.Previous", new("Previous document", () => ShowDocument(documents[(documents.IndexOf(current) + documents.Count - 1) % documents.Count]), null));
        commands.Add("View.NextArea", new("Go to the command bar, the side panel or back to the page", NextArea, null));
        commands.Add("View.MenuBar", new("Show or hide the menus", () => { if (settings.Workspace == Workspace.Classic) menu.Visible = !menu.Visible; }, null));
    }

    private void SetWorkspace(Workspace workspace)
    {
        KeepViewSettings();
        settings.Workspace = workspace;
        ApplySettings(settings);
        UpdateBars();
        SaveSettings();
    }

    // What the View and Tools menus changed belongs in the settings. The view of the classic workspace is part of it, not a choice.
    private void KeepViewSettings()
    {
        settings.SpellAsYouGo = view.SpellCheckAsYouGo;
        settings.QuickCorrect = view.QuickCorrectEnabled;
        if (settings.Workspace != Workspace.Classic) settings.View = view.Mode;
    }

    private void SaveSettings()
    {
        if (!settings.Save())
            MessageBox.Show(this, "The settings are in effect but could not be saved.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ApplyWorkspace(Workspace workspace)
    {
        keys.Clear();
        var shown = new HashSet<string>();
        foreach (var command in commands.Values) command.Item?.ShortcutKeyDisplayString = "";
        foreach (var (key, name) in KeyMap.For(workspace))
        {
            keys.Add(key, name);
            if (shown.Add(name) && commands[name].Item is { } item) item.ShortcutKeyDisplayString = KeyMap.Describe(key);
        }

        foreach (var (button, tip, name) in hints)
            button.Tip = keys.FirstOrDefault(k => k.Value == name) is { Value: not null } k ? tip + " (" + KeyMap.Describe(k.Key) + ")" : tip;

        var classic = workspace == Workspace.Classic;
        if (classic) HideStartPage();
        if (classic != barsHidden)
        {
            // Without bars the ruler goes too, and comes back only if it was there.
            if (classic) rulerWanted = ruler.Visible;
            menu.Visible = bar.Visible = !classic;
            ruler.Visible = !classic && rulerWanted;
            strip.Visible = !classic;
            barsHidden = classic;
        }

        ApplyColors();
        PlaceSearch();
        UpdateTabs();
        PlacePanel();
        if (!classic) view.Block = false;
    }

    private void ShowKeys()
    {
        using var dialog = new KeysDialog(KeyLines());
        dialog.ShowDialog(this);
    }

    internal IEnumerable<string> KeyLines() => keys.Select(k => KeyMap.Describe(k.Key) + "   " + commands[k.Value].Label);
}
