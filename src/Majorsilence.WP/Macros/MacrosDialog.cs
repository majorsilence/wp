using Majorsilence.Forms;

namespace Majorsilence.WP.Macros;

/// <summary>Lists the macros, to play, edit or delete one.</summary>
internal sealed class MacrosDialog : Form
{
    private readonly ListBox list = new() { Left = 12, Top = 12, Width = 240, Height = 236 };
    private readonly Button play = new() { Text = "Play", Left = 264, Top = 12, Width = 90 };
    private readonly Button edit = new() { Text = "Edit...", Left = 264, Top = 46, Width = 90 };
    private readonly Button delete = new() { Text = "Delete", Left = 264, Top = 114, Width = 90 };
    private readonly MacroPlayer player;

    public MacrosDialog(MacroPlayer player, string? selected)
    {
        this.player = player;
        Text = "Macros";
        Width = 382;
        Height = 300;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        var fresh = new Button { Text = "New...", Left = 264, Top = 80, Width = 90 };
        var close = new Button { Text = "Close", Left = 264, Top = 218, Width = 90, DialogResult = DialogResult.Cancel };
        Controls.AddRange([list, play, edit, fresh, delete, close]);
        CancelButton = close;
        AcceptButton = play;
        play.Click += (_, _) => Choose();
        list.DoubleClick += (_, _) => Choose();
        edit.Click += (_, _) => { if (Selected is { } name) Edit(name); };
        fresh.Click += (_, _) => New();
        delete.Click += (_, _) => Delete();
        list.SelectedIndexChanged += (_, _) => ShowButtons();
        Fill(selected);
    }

    /// <summary>Gets the macro to play or change.</summary>
    public string? Selected => list.SelectedItem as string;

    internal ListBox List => list;

    private void Choose()
    {
        if (Selected is not null) DialogResult = DialogResult.OK;
    }

    private void Fill(string? selected)
    {
        list.Items.Clear();
        foreach (var name in MacroStore.List()) list.Items.Add(name);
        if (list.Items.Count > 0) list.SelectedIndex = Math.Max(0, selected is null ? 0 : list.Items.IndexOf(selected));
        ShowButtons();
    }

    private void ShowButtons() => play.Enabled = edit.Enabled = delete.Enabled = Selected is not null;

    private void New()
    {
        if (Prompt.Ask(this, "New Macro", "Name:") is not { } typed || MacroStore.Clean(typed) is not { Length: > 0 } name) return;
        if (MacroStore.Exists(name)) MessageBox.Show(this, "There is already a macro named \"" + name + "\".", "New Macro", MessageBoxButtons.OK, MessageBoxIcon.Information);
        else Edit(name);
    }

    private void Edit(string name)
    {
        try
        {
            using var dialog = new MacroEditDialog(name, MacroStore.Exists(name) ? MacroStore.Load(name) : "// " + name + "\n", player);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            MacroStore.Save(name, dialog.MacroText);
            Fill(name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Failed(e); }
    }

    private void Delete()
    {
        if (Selected is not { } name || MessageBox.Show(this, "Delete the macro \"" + name + "\"? This cannot be undone.", "Macros", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { MacroStore.Delete(name); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Failed(e); }
        Fill(null);
    }

    private void Failed(Exception e) => MessageBox.Show(this, e.Message, "Macros", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}

/// <summary>Changes the text of a macro. The first mistake is shown as it is typed.</summary>
internal sealed class MacroEditDialog : Form
{
    private readonly TextBox source = new() { Left = 12, Top = 42, Width = 556, Height = 320, Multiline = true, AcceptsReturn = true };
    private readonly ComboBox shapes = new() { Left = 70, Top = 10, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label status = new() { Left = 12, Top = 370, Width = 390, Height = 40 };
    private readonly MacroPlayer player;

    public MacroEditDialog(string name, string text, MacroPlayer player)
    {
        this.player = player;
        Text = "Macro: " + name;
        Width = 594;
        Height = 452;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        var save = new Button { Text = "Save", Left = 414, Top = 374, Width = 74, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 494, Top = 374, Width = 74, DialogResult = DialogResult.Cancel };
        Controls.AddRange([new Label { Text = "Insert:", Left = 12, Top = 13, Width = 54 }, shapes, source, status, save, cancel]);
        CancelButton = cancel;
        foreach (var shape in player.Shapes) shapes.Items.Add(shape);
        source.Text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        source.TextChanged += (_, _) => Check();
        shapes.SelectedIndexChanged += (_, _) =>
        {
            if (shapes.SelectedItem is not string shape) return;
            var word = shape.Split(' ')[0];
            source.SelectedText = shape + "\n" + (word is "If" or "While" or "Repeat" ? "End" + word + "\n" : "");
            source.Focus();
        };
        Check();
    }

    /// <summary>Gets the macro as typed.</summary>
    public string MacroText => source.Text;

    internal TextBox SourceBox => source;

    internal ComboBox ShapesBox => shapes;

    internal string Status => status.Text;

    // An unfinished macro can be saved; it just cannot be played yet.
    private void Check()
    {
        try
        {
            MacroProgram.Parse(source.Text, player);
            status.Text = "";
        }
        catch (MacroException e) { status.Text = "Line " + e.Line + ": " + e.Message; }
    }
}
