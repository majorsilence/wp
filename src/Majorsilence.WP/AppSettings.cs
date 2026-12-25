using System.Text.Json;
using System.Text.Json.Serialization;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

// Written out at build time: a Native AOT build has no reflection to find the properties with.
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJson : JsonSerializerContext;

/// <summary>A file opened or saved, and when.</summary>
internal sealed record RecentFile(string Path, DateTime Opened);

/// <summary>The few options kept between runs, stored as JSON in the user's application data folder.</summary>
internal sealed class AppSettings
{
    /// <summary>Gets or sets where the settings file is. Tests point this at a temporary folder.</summary>
    public static string FilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Majorsilence.WP", "settings.json");

    /// <summary>Gets or sets the seconds between recovery copies (10 to 3600).</summary>
    public int AutosaveSeconds { get; set; } = 120;

    /// <summary>Gets or sets whether misspelled words are underlined as you type.</summary>
    public bool SpellAsYouGo { get; set; } = true;

    /// <summary>Gets or sets whether QuickCorrect fixes typing as you go.</summary>
    public bool QuickCorrect { get; set; } = true;

    /// <summary>Gets or sets the view new windows open in.</summary>
    public ViewMode View { get; set; } = ViewMode.Page;

    /// <summary>Gets or sets the keys and look of the window.</summary>
    public Workspace Workspace { get; set; } = Workspace.Standard;

    /// <summary>Gets or sets whether the window is light or dark.</summary>
    public ThemeChoice Theme { get; set; } = ThemeChoice.System;

    /// <summary>Gets or sets whether the page is dark too when the window is. Only for the screen: printing and PDF are always on white.</summary>
    public bool DarkPage { get; set; }

    /// <summary>Gets or sets whether Tools > Grammar Check may be used. It needs a LanguageTool server.</summary>
    public bool GrammarCheck { get; set; }

    /// <summary>Gets or sets the address of the LanguageTool server.</summary>
    public string GrammarAddress { get; set; } = GrammarClient.DefaultAddress;

    /// <summary>Gets or sets the language to check, or "auto".</summary>
    public string GrammarLanguage { get; set; } = GrammarClient.AutoLanguage;

    /// <summary>Gets or sets whether the server may be another computer, which is then sent the text of the document.</summary>
    public bool GrammarAllowRemote { get; set; }

    /// <summary>Gets or sets whether the start page is shown when the program starts and when the last document is closed.</summary>
    public bool StartPage { get; set; } = true;

    /// <summary>Gets or sets the files opened or saved last, newest first.</summary>
    public List<RecentFile> RecentFiles { get; set; } = [];

    /// <summary>Returns a copy with out-of-range values brought back into range.</summary>
    public AppSettings Normalised()
    {
        AutosaveSeconds = Math.Clamp(AutosaveSeconds, 10, 3600);
        RecentFiles = [.. (RecentFiles ?? []).Where(f => !string.IsNullOrWhiteSpace(f?.Path)).Take(10)];
        if (!Enum.IsDefined(View)) View = ViewMode.Page;
        if (!Enum.IsDefined(Theme)) Theme = ThemeChoice.System;
        if (!Enum.IsDefined(Workspace)) Workspace = Workspace.Standard;
        if (string.IsNullOrWhiteSpace(GrammarAddress)) GrammarAddress = GrammarClient.DefaultAddress;
        if (string.IsNullOrWhiteSpace(GrammarLanguage)) GrammarLanguage = GrammarClient.AutoLanguage;
        return this;
    }

    /// <summary>Reads the settings, or the defaults when the file is missing or unreadable.</summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath)) return (JsonSerializer.Deserialize(File.ReadAllText(FilePath), SettingsJson.Default.AppSettings) ?? new AppSettings()).Normalised();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // A damaged or locked settings file must never stop the program starting.
        }

        return new AppSettings();
    }

    /// <summary>Writes the settings; returns false when the file could not be written.</summary>
    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(Normalised(), SettingsJson.Default.AppSettings));
            File.Move(temp, FilePath, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
