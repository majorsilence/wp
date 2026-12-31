using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>
/// Checks every WordPerfect file under the folder in <c>WPD_CORPUS</c>, for collections of real documents that are not part of
/// the repository. Skipped when the variable is not set.
/// </summary>
public class CorpusTests
{
    [Fact]
    public void Real_files_are_saved_without_loss()
    {
        var folder = Environment.GetEnvironmentVariable("WPD_CORPUS");
        Assert.SkipWhen(string.IsNullOrEmpty(folder), "WPD_CORPUS is not set.");

        var failures = new List<string>();
        var checkedFiles = 0;
        foreach (var path in Directory.EnumerateFiles(folder!, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var data = File.ReadAllBytes(path);
            var wp6 = Wp6Format.CanRead(data);
            if (!wp6 && !LegacyFormats.CanRead(data)) continue;
            checkedFiles++;
            try
            {
                if (wp6)
                {
                    // Nothing was changed, so nothing in the file may change.
                    if (!Wp6Format.Write(Wp6Format.Read(data)).AsSpan().SequenceEqual(data)) failures.Add(path + ": saved differently");
                }
                else if (!LegacyFormats.IsEncrypted(data))
                {
                    var doc = LegacyFormats.Read(data);
                    if (Wp6Format.Read(Wp6Format.Write(doc)).GetText() != doc.GetText()) failures.Add(path + ": text changed by saving as WordPerfect 6");
                }
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                failures.Add($"{path}: {e.GetType().Name}: {e.Message}");
            }
        }

        Assert.True(checkedFiles > 0, "No WordPerfect files found.");
        Assert.True(failures.Count == 0, $"{failures.Count} of {checkedFiles} files:\n" + string.Join('\n', failures));
    }
}
