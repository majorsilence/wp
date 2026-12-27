using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>Tables with what WordPerfect keeps for undo inside their definition.</summary>
public class Wp6TableUndoTests
{
    private static byte[] Sample(string name)
    {
        TestSet.RequireOrSkip();
        return File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", name));
    }

    private static List<string> Tables(WpDocument doc)
        => Enumerable.Range(0, doc.Count).Where(i => doc[i].Kind == CodeKind.TableStart).Select(i => $"{doc[i].Value}x{doc[i].TableRows}").ToList();

    [Theory]
    [InlineData("10e.wpd")]
    [InlineData("tableBorders.wpd")]
    public void The_tables_show_as_the_libwpd_port_reads_them_and_are_written_back_unchanged(string name)
    {
        var file = Sample(name);
        var doc = Wp6Format.Read(file);

        Assert.NotEmpty(Tables(doc));
        Assert.Equal(Tables(LegacyFormats.Import(file)), Tables(doc));
        Assert.Equal(file, Wp6Format.Write(doc));
    }

    [Theory]
    [InlineData("10e.wpd")]
    [InlineData("tableBorders.wpd")]
    public void Text_typed_in_the_tables_is_saved(string name)
    {
        var doc = Wp6Format.Read(Sample(name));
        var expected = Tables(doc);
        // From the last table back, so that the places before stay where they are.
        for (var i = doc.Count - 1; i >= 0; i--)
            if (doc[i].Kind == CodeKind.TableStart) doc.Insert(i + 1, WpDocument.ToElements("typed "));

        var file = Wp6Format.Write(doc);
        var read = Wp6Format.Read(file);

        Assert.Equal(expected, Tables(read));
        Assert.Equal(expected, Tables(LegacyFormats.Import(file)));
        Assert.Equal(doc.GetText(), read.GetText());
    }
}
