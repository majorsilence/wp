using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    private readonly Dictionary<string, string> menuPaths = new(StringComparer.Ordinal);

    // ---- colours ---------------------------------------------------------------------------------------------------

    private void ApplyColors()
    {
        var palette = WindowTheme.For(settings.Theme);
        var classic = settings.Workspace == Workspace.Classic;
        WindowTheme.Apply(palette);
        // A new theme does not repaint the title bar, nor the buttons on it (see docs/forms-gaps.md).
        TitleBar.Invalidate(true);

        bar.Palette = tabs.Palette = ruler.Palette = search.Palette = searchButton.Palette = palette;
        reveal.Palette = statusLine.Palette = classic ? Palette.Blue : palette;
        view.Colors = classic ? ViewColors.BlueScreen : palette.View(settings.DarkPage);
        strip.Palette = palette;
        start.Palette = palette;
        panel.ApplyPalette(classic ? Palette.Blue : palette, classic);
        split.BackColor = classic ? Palette.Blue.Line : palette.Line;
        Invalidate(true);
    }

    private void SetTheme(ThemeChoice choice)
    {
        settings.Theme = choice;
        KeepLook();
    }

    private void SetDarkPage(bool dark)
    {
        settings.DarkPage = dark;
        KeepLook();
    }

    private void KeepLook()
    {
        KeepViewSettings();
        ApplyColors();
        UpdateBars();
        SaveSettings();
    }

    private void OnSystemColorsChanged(object? sender, EventArgs e)
    {
        if (settings.Theme == ThemeChoice.System) ApplyColors();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemInformation.PrefersDarkColorSchemeChanged -= OnSystemColorsChanged;
            countTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    // ---- search ----------------------------------------------------------------------------------------------------

    private void ConnectSearch()
    {
        SystemInformation.PrefersDarkColorSchemeChanged += OnSystemColorsChanged;
        foreach (var item in menu.Items.OfType<ToolStripMenuItem>()) NotePaths(item, Plain(item));
        searchButton.Click += (_, _) => OpenSearch();
        search.Closed += backToPage => { PlaceSearch(); if (backToPage) view.Focus(); };
        search.Chosen += name => RunCommand(name);
        search.FindInDocument += text =>
        {
            if (!view.Find(text)) MessageBox.Show(this, "\"" + text + "\" is not in the document.", "Find", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        SizeChanged += (_, _) => PlaceSearch();
        PlaceSearch();
    }

    private static string Plain(ToolStripItem item) => item.Text.Replace("&", "", StringComparison.Ordinal).TrimEnd('.');

    private void NotePaths(ToolStripMenuItem parent, string path)
    {
        foreach (var item in parent.DropDownItems.OfType<ToolStripMenuItem>())
        {
            if (commands.FirstOrDefault(c => c.Value.Item == item).Key is { } name) menuPaths[name] = path;
            NotePaths(item, path + " > " + Plain(item));
        }
    }

    private IEnumerable<FoundCommand> SearchableCommands()
        => from command in commands
           where command.Key is not ("View.SearchCommands" or "View.NextArea") && (command.Key != "View.MenuBar" || settings.Workspace == Workspace.Classic)
           let key = keys.FirstOrDefault(k => k.Value == command.Key)
           select new FoundCommand(command.Key, command.Value.Label, menuPaths.GetValueOrDefault(command.Key, ""), key.Value is null ? "" : KeyMap.Describe(key.Key));

    // The search is at the right of the menus, as wide as there is room for.
    private void PlaceSearch()
    {
        if (search is null) return;
        const int Menus = 550, Right = 14;
        var room = ClientSize.Width - Menus - Right;
        searchButton.Visible = settings.Workspace != Workspace.Classic && room >= 150 && !search.Visible;
        searchButton.Bounds = new Rectangle(ClientSize.Width - Right - Math.Clamp(room, 150, 312), menu.Top + Math.Max(0, (menu.Height - searchButton.Height) / 2), Math.Clamp(room, 150, 312), searchButton.Height);
        searchButton.BringToFront();
        var width = Math.Clamp(ClientSize.Width - 2 * Right, 200, 560);
        search.SetBounds(ClientSize.Width - Right - width, menu.Top, width, search.Height);
    }

    private void OpenSearch()
    {
        PlaceSearch();
        search.Open();
        searchButton.Visible = false;
    }
}
