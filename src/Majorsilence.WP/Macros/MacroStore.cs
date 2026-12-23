namespace Majorsilence.WP.Macros;

/// <summary>The user's macros: text files in one folder. Documents do not hold macros.</summary>
internal static class MacroStore
{
    private const string Extension = ".wpmacro";
    private const int MostBytes = 1_000_000;

    /// <summary>Gets or sets the folder. Tests point this at a temporary folder.</summary>
    public static string Directory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Majorsilence.WP", "macros");

    /// <summary>Gets the names of the macros, sorted.</summary>
    public static List<string> List()
        => System.IO.Directory.Exists(Directory)
            ? [.. System.IO.Directory.EnumerateFiles(Directory, "*" + Extension).Select(f => Path.GetFileNameWithoutExtension(f)).Order(StringComparer.OrdinalIgnoreCase)]
            : [];

    /// <summary>Returns a name without what a file name cannot have; empty when nothing is left.</summary>
    public static string Clean(string name)
        => string.Concat(name.Where(c => c >= ' ' && !"\\/:*?\"<>|".Contains(c, StringComparison.Ordinal))).Trim().TrimStart('.') is var clean && clean.Length > 100 ? clean[..100] : clean;

    /// <summary>Gets whether there is a macro of this name.</summary>
    public static bool Exists(string name) => File.Exists(PathOf(name));

    /// <summary>Reads a macro. Throws <see cref="IOException"/> when it cannot be read.</summary>
    public static string Load(string name)
    {
        var file = new FileInfo(PathOf(name));
        return file.Exists && file.Length > MostBytes ? throw new IOException("The file is too large for a macro.") : File.ReadAllText(file.FullName);
    }

    /// <summary>Writes a macro.</summary>
    public static void Save(string name, string text)
    {
        System.IO.Directory.CreateDirectory(Directory);
        var temp = PathOf(name) + ".tmp";
        File.WriteAllText(temp, text);
        File.Move(temp, PathOf(name), true);
    }

    /// <summary>Deletes a macro.</summary>
    public static void Delete(string name) => File.Delete(PathOf(name));

    private static string PathOf(string name) => Clean(name) is { Length: > 0 } clean ? Path.Combine(Directory, clean + Extension) : throw new IOException("A macro needs a name.");
}
