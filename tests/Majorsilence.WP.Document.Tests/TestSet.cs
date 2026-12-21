using Xunit;
namespace Majorsilence.WP.Document.Tests;

/// <summary>
/// Finds libwpd's regression documents. Set <c>WPD_TESTSET</c> to a directory holding WP1..WP6, or run
/// <c>tools/fetch-testset.sh</c> to put them in <c>testset/testset</c>. Tests skip when neither exists.
/// </summary>
internal static class TestSet
{
    public static string? Root
    {
        get
        {
            var env = Environment.GetEnvironmentVariable("WPD_TESTSET");
            if (!string.IsNullOrEmpty(env) && Directory.Exists(env)) return env;
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "testset", "testset");
                if (Directory.Exists(candidate)) return candidate;
            }

            return null;
        }
    }

    /// <summary>The document files in one format directory (the .raw and .writerperfect companions are left out).</summary>
    public static IEnumerable<string> Documents(string format)
    {
        var dir = Path.Combine(Root ?? throw new InvalidOperationException("no test set"), format);
        return Directory.EnumerateFiles(dir)
            .Where(f => !f.EndsWith(".raw", StringComparison.Ordinal)
                        && !f.EndsWith(".writerperfect", StringComparison.Ordinal)
                        && !f.EndsWith(".in", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
    }

    public static void RequireOrSkip() => Assert.SkipUnless(Root is not null, "libwpd regression documents not found; run tools/fetch-testset.sh or set WPD_TESTSET");
}
