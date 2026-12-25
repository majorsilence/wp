using Majorsilence.Forms;

namespace Majorsilence.WP.Macros;

/// <summary>Lists the macros, to play, edit or delete one.</summary>
internal sealed class MacrosDialog : DialogForm
{
    private readonly ListBox list = new() { };
    private readonly Button play = new() { Text = "Play" };
    private readonly Button edit = new() { Text = "Edit..." };
    private readonly Button delete = new() { Text = "Delete" };
    private readonly MacroPlayer player;

    public MacrosDialog(MacroPlayer player, string? selected)
        : base("Macros", 460)
    {
        this.player = player;
        AddField("Macro", list, 220);
        var fresh = new Button { Text = "New..." };
        var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel };
        SetButtons(play, close, [fresh, edit, play, close], delete);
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
internal sealed class MacroEditDialog : DialogForm
{
    private readonly TextBox source = new() { Multiline = true, AcceptsReturn = true };
    private readonly ComboBox shapes = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label status = new() { };
    private readonly MacroPlayer player;

    public MacroEditDialog(string name, string text, MacroPlayer player)
        : base("Macro: " + name, 556)
    {
        this.player = player;
        AddField("Insert", shapes, width: 320);
        AddField("Macro", source, 300);
        AddWide(status, 36);
        var save = new Button { Text = "Save", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        // Enter is a new line here.
        SetButtons(null, cancel, [save, cancel]);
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
