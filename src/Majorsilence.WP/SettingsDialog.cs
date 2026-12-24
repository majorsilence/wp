using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Edits <see cref="AppSettings"/>.</summary>
internal sealed class SettingsDialog : Form
{
    private readonly NumericUpDown seconds = new() { Left = 200, Top = 12, Width = 70, Minimum = 10, Maximum = 3600 };
    private readonly CheckBox spell = new() { Left = 12, Top = 44, Width = 260, Text = "Spell check as you type" };
    private readonly CheckBox quick = new() { Left = 12, Top = 70, Width = 260, Text = "QuickCorrect as you type" };
    private readonly ComboBox view = new() { Left = 200, Top = 100, Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox workspace = new() { Left = 200, Top = 130, Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox grammar = new() { Left = 12, Top = 166, Width = 380, Text = "Grammar check with a LanguageTool server" };
    private readonly TextBox address = new() { Left = 200, Top = 192, Width = 190 };
    private readonly TextBox language = new() { Left = 200, Top = 222, Width = 90 };
    private readonly CheckBox remote = new() { Left = 12, Top = 252, Width = 380, Text = "The server may be another computer" };

    private readonly CheckBox start = new() { Left = 12, Top = 300, Width = 380, Text = "Show the start page" };

    // Chosen in the View menu, or a list the program keeps; kept as they are.
    private readonly List<RecentFile> recent;
    private readonly ThemeChoice theme;
    private readonly bool darkPage;

    public SettingsDialog(AppSettings settings)
    {
        theme = settings.Theme;
        darkPage = settings.DarkPage;
        recent = settings.RecentFiles;
        start.Checked = settings.StartPage;
        Controls.Add(start);
        Text = "Settings";
        Width = 418;
        Height = 405;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        seconds.Value = Math.Clamp(settings.AutosaveSeconds, 10, 3600);
        spell.Checked = settings.SpellAsYouGo;
        quick.Checked = settings.QuickCorrect;
        view.Items.AddRange(["Draft", "Page", "Two Pages"]);
        view.SelectedIndex = settings.View switch { ViewMode.Draft => 0, ViewMode.TwoPages => 2, _ => 1 };
        Controls.Add(new Label { Text = "Recovery copy every (seconds):", Left = 12, Top = 15, Width = 185 });
        Controls.Add(seconds);
        Controls.Add(spell);
        Controls.Add(quick);
        Controls.Add(new Label { Text = "Open documents in view:", Left = 12, Top = 103, Width = 185 });
        Controls.Add(view);
        workspace.Items.AddRange(["Standard", "Word-like keys", "Classic (blue screen)"]);
        workspace.SelectedIndex = (int)settings.Workspace;
        Controls.Add(new Label { Text = "Workspace:", Left = 12, Top = 133, Width = 185 });
        Controls.Add(workspace);
        grammar.Checked = settings.GrammarCheck;
        address.Text = settings.GrammarAddress;
        language.Text = settings.GrammarLanguage;
        remote.Checked = settings.GrammarAllowRemote;
        Controls.Add(grammar);
        Controls.Add(new Label { Text = "Server address:", Left = 30, Top = 195, Width = 165 });
        Controls.Add(address);
        Controls.Add(new Label { Text = "Language (auto, en-GB...):", Left = 30, Top = 225, Width = 168 });
        Controls.Add(language);
        Controls.Add(remote);
        Controls.Add(new Label { Text = "That computer is then sent the text of the documents you check.", Left = 30, Top = 276, Width = 365 });
        var ok = new Button { Text = "OK", Left = 242, Top = 332, Width = 70, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 320, Top = 332, Width = 70, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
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
