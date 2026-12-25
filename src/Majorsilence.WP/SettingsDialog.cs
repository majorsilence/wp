using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Edits <see cref="AppSettings"/>.</summary>
internal sealed class SettingsDialog : DialogForm
{
    private readonly NumericUpDown seconds = new() { Minimum = 10, Maximum = 3600 };
    private readonly CheckBox spell = new() { Text = "Spell check as you type" };
    private readonly CheckBox quick = new() { Text = "QuickCorrect as you type" };
    private readonly ComboBox view = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox workspace = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox grammar = new() { Text = "Grammar check with a LanguageTool server" };
    private readonly TextBox address = new() { };
    private readonly TextBox language = new() { };
    private readonly CheckBox remote = new() { Text = "The server may be another computer" };

    private readonly CheckBox start = new() { Text = "Show the start page" };

    // Chosen in the View menu, or a list the program keeps; kept as they are.
    private readonly List<RecentFile> recent;
    private readonly ThemeChoice theme;
    private readonly bool darkPage;

    public SettingsDialog(AppSettings settings)
        : base("Settings", 400)
    {
        theme = settings.Theme;
        darkPage = settings.DarkPage;
        recent = settings.RecentFiles;
        start.Checked = settings.StartPage;
        seconds.Value = Math.Clamp(settings.AutosaveSeconds, 10, 3600);
        spell.Checked = settings.SpellAsYouGo;
        quick.Checked = settings.QuickCorrect;
        view.Items.AddRange(["Draft", "Page", "Two Pages"]);
        view.SelectedIndex = settings.View switch { ViewMode.Draft => 0, ViewMode.TwoPages => 2, _ => 1 };
        workspace.Items.AddRange(["Standard", "Word-like keys", "Classic (blue screen)"]);
        workspace.SelectedIndex = (int)settings.Workspace;
        grammar.Checked = settings.GrammarCheck;
        address.Text = settings.GrammarAddress;
        language.Text = settings.GrammarLanguage;
        remote.Checked = settings.GrammarAllowRemote;
        AddField("Seconds between recovery copies", seconds, width: 120);
        AddWide(spell);
        AddWide(quick);
        AddWide(start);
        AddFields(("Open documents in view", view), ("Workspace", workspace));
        AddWide(grammar);
        AddFields(("Server address", address), ("Language (auto, en-GB...)", language));
        AddWide(remote);
        AddNote("That computer is then sent the text of the documents you check.");
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
    }

    /// <summary>Gets the settings as edited.</summary>
    public AppSettings Result => new()
    {
        AutosaveSeconds = (int)seconds.Value,
        SpellAsYouGo = spell.Checked,
        QuickCorrect = quick.Checked,
        View = view.SelectedIndex switch { 0 => ViewMode.Draft, 2 => ViewMode.TwoPages, _ => ViewMode.Page },
        Workspace = (Workspace)Math.Max(0, workspace.SelectedIndex),
        Theme = theme,
        DarkPage = darkPage,
        StartPage = start.Checked,
        RecentFiles = recent,
        GrammarCheck = grammar.Checked,
        GrammarAddress = address.Text.Trim(),
        GrammarLanguage = language.Text.Trim(),
        GrammarAllowRemote = remote.Checked,
    };

    /// <summary>Gets why the settings cannot be used as they are, or null.</summary>
    public string? Problem
    {
        get
        {
            if (!grammar.Checked) return null;
            try
            {
                using var client = new GrammarClient(Result.Normalised().GrammarAddress, language.Text, remote.Checked);
                return null;
            }
            catch (GrammarException e) { return e.Message; }
        }
    }

    internal CheckBox GrammarBox => grammar;

    internal TextBox AddressBox => address;

    internal CheckBox RemoteBox => remote;
}
