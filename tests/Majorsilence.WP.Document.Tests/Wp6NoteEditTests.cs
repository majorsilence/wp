using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>A note read from a file and then changed.</summary>
public class Wp6NoteEditTests
{
    private static List<string> Notes(WpDocument doc)
        => Enumerable.Range(0, doc.Count).Where(i => doc[i].Kind == CodeKind.Footnote).Select(i => doc[i].NoteText).ToList();

    [Fact]
    public void A_files_note_with_new_text_is_saved_and_the_others_are_kept()
    {
        TestSet.RequireOrSkip();
        var file = Directory.EnumerateFiles(Path.Combine(TestSet.Root!, "WP6")).Order(StringComparer.Ordinal)
            .Select(File.ReadAllBytes).First(b => Wp6Format.CanRead(b) && Notes(Wp6Format.Read(b)).Count > 0);
        var doc = Wp6Format.Read(file);
        var at = Enumerable.Range(0, doc.Count).First(i => doc[i].Kind == CodeKind.Footnote);
        var expected = Notes(doc);
        expected[0] = "A new note";

        doc.Replace(at, 1, [new Element(CodeKind.Footnote, doc[at].Value, "A new note")], "Edit note", false);
        var written = Wp6Format.Write(doc);

        Assert.Equal(expected, Notes(Wp6Format.Read(written)));
        Assert.Equal(expected.Count, Notes(LegacyFormats.Import(written)).Count);
        Assert.Contains("A new note", Notes(LegacyFormats.Import(written))[0], StringComparison.Ordinal);
    }

    // This file gives 0 as the place of its packet index, and the index says its own size.
    [Fact]
    public void Notes_open_from_a_file_that_does_not_say_where_its_index_is()
    {
        TestSet.RequireOrSkip();
        var file = File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", "Ecclesiastes.wpd"));
        var doc = Wp6Format.Read(file);
        var notes = Notes(doc);

        Assert.Equal(25, notes.Count);
        Assert.Equal(Notes(LegacyFormats.Import(file)).Count, notes.Count);
        Assert.Equal(file, Wp6Format.Write(doc));
        Assert.False(Wp6Format.WouldLoseNotes(doc));

        doc.Replace(0, 0, [new Element(CodeKind.Footnote, 0, "Added here")], "Footnote", false);
        var written = Wp6Format.Write(doc);

        Assert.Equal(["Added here", .. notes], Notes(Wp6Format.Read(written)));
        Assert.Equal(26, Notes(LegacyFormats.Import(written)).Count);
        // And the new file can take another.
        Assert.False(Wp6Format.WouldLoseNotes(Wp6Format.Read(written)));
    }
}
