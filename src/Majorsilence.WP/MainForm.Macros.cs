using Majorsilence.Forms;
using Majorsilence.WP.Macros;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    private MacroRecorder? recorder;
    private MacroPlayer? player;
    private string recordingName = "";
    private string? lastMacro;
    private bool playing;
    private ToolStripMenuItem? recordItem;

    /// <summary>Gets what carries macros out.</summary>
    internal MacroPlayer Player => player ??= new MacroPlayer(this);

    /// <summary>Gets whether what is done is being written down as a macro.</summary>
    internal bool Recording => recorder is not null;

    private ToolStripMenuItem MacroMenu()
    {
        recordItem = Item("Macro.Record", "&Record...", RecordMacro);
        return SubMenu("Ma&cro", Item("Macro.Play", "&Play / Edit...", ShowMacros), recordItem, Item("Macro.PlayAgain", "Play &Again", () => PlayAgain()));
    }

    // Commands that show no dialog are written down by name. For the others, what was done with the dialog is, if a macro can say
    // that; if not, the command is, which shows the dialog again when the macro is played.
    private void RunRecorded(MacroRecorder recorder, string name, Command command)
    {
        if (!command.Asks)
        {
            recorder.Hold();
            try { command.Run(); }
            finally { recorder.Release(); }
            recorder.Add(name, []);
            return;
        }

        var (steps, document, version, selection) = (recorder.Count, view.Document, view.EditVersion, view.Selection);
        command.Run();
        if (recorder.Count != steps) return;
        if (name.StartsWith("File.", StringComparison.Ordinal) || view.Document != document || view.EditVersion != version || view.Selection != selection) recorder.Add(name, []);
    }

    private void RecordMacro()
    {
        if (recorder is not null) { StopRecording(); return; }
        if (playing || Prompt.Ask(this, "Record Macro", "Name:") is not { } typed || MacroStore.Clean(typed) is not { Length: > 0 } name) return;
        if (MacroStore.Exists(name) && MessageBox.Show(this, "Replace the macro \"" + name + "\"?", "Record Macro", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        StartRecording(name);
    }

    internal void StartRecording(string name)
    {
        recordingName = name;
        recorder = new MacroRecorder();
        view.KeyboardOnly = true;   // a place on the screen means nothing when the macro is played
        recordItem!.Text = "Stop &Recording";
        UpdateBars();
    }

    /// <summary>Ends recording and saves the macro. Returns its text, or null when nothing was done.</summary>
    internal string? StopRecording()
    {
        var text = recorder is { Count: > 0 } ? recorder.Text : null;
        recorder = null;
        view.KeyboardOnly = false;
        recordItem!.Text = "&Record...";
        UpdateBars();
        if (text is null) return null;
        text = "// " + recordingName + "\n" + text;
        try
        {
            MacroStore.Save(recordingName, text);
            lastMacro = recordingName;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { MacroFailed("The macro could not be saved: " + e.Message); }
        return text;
    }

    private void ShowMacros()
    {
        if (recorder is not null) { MacroFailed("Stop recording first."); return; }
        if (playing) return;
        using var dialog = new MacrosDialog(Player, lastMacro);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Selected is { } name) PlayMacro(name);
    }

    private void PlayAgain()
    {
        if (recorder is not null) MacroFailed("Stop recording first.");
        else if (lastMacro is { } name && MacroStore.Exists(name)) PlayMacro(name);
        else ShowMacros();
    }

    /// <summary>Plays a macro by name, and says so when something goes wrong.</summary>
    internal void PlayMacro(string name)
    {
        if (playing) return;
        lastMacro = name;
        playing = true;
        try { Player.Play(MacroStore.Load(name)); }
        catch (MacroException e) { MacroFailed("Line " + e.Line + ": " + e.Message); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { MacroFailed("The macro could not be read: " + e.Message); }
        finally
        {
            playing = false;
            if (!IsDisposed) UpdateBars();
        }
    }

    private void MacroFailed(string message) => MessageBox.Show(this, message, "Macro", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
