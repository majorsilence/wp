using System.Runtime.CompilerServices;

namespace Majorsilence.WP.Tests;

/// <summary>
/// Tests never read or write the settings, recovery copies, templates or macros of the person running them: opening or saving
/// a file is remembered in the settings.
/// </summary>
internal static class OwnFolders
{
#pragma warning disable CA2255 // it has to happen before any test
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Set()
    {
        var root = Directory.CreateTempSubdirectory("wp-tests-").FullName;
        AppSettings.FilePath = Path.Combine(root, "settings.json");
        FileOperations.AutosaveDirectory = Path.Combine(root, "autosave");
        Templates.Directory = Path.Combine(root, "templates");
        Macros.MacroStore.Directory = Path.Combine(root, "macros");
    }
}
