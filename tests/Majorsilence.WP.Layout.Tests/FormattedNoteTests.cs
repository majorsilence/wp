using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class FormattedNoteTests
{
    private static Element[] Text(string text) => [.. text.Select(c => c == '\n' ? Element.HRt : Element.Char(c))];

    private static WpDocument WithNote(IReadOnlyList<Element> content, int kind = 0)
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [.. Text("body"), new(CodeKind.Footnote, kind, new NoteData("note words", null) { Content = content })]);
        return doc;
    }

    [Fact]
    public void A_note_keeps_its_bold_words()
    {
        var doc = WithNote([.. Text("note "), Element.On(Attr.Bold), .. Text("words"), Element.Off(Attr.Bold)]);

        var page = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0];

        var atoms = page.FootnoteBlocks[0].Lines.SelectMany(l => l.Atoms).ToList();
        Assert.False(atoms.Single(a => a.Text == "note").Font.Bold);
        Assert.True(atoms.Single(a => a.Text == "words").Font.Bold);
        Assert.Equal("1", atoms[0].Text);
        Assert.Equal("1 note words", Assert.Single(page.FootnoteLines));
    }

    [Fact]
    public void A_table_in_a_note_is_laid_out_and_takes_its_room()
    {
        var doc = WithNote([new(CodeKind.TableStart, 2, 2), .. Text("a"), new(CodeKind.Cell), .. Text("b"), new(CodeKind.Cell), .. Text("c"), new(CodeKind.Cell), .. Text("d"), new(CodeKind.Cell)]);

        var page = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0];

        Assert.Equal(2, page.FootnoteBlocks[0].TableRows.Count);
        Assert.True(page.FootnoteHeight > 2 * DocumentLayout.NoteLineHeight);
        Assert.Equal(page.FootnoteEntryHeight(0) + DocumentLayout.NoteSeparator, page.FootnoteHeight, 3);
    }

    [Fact]
    public void A_formatted_endnote_is_listed_after_the_text()
    {
        var doc = WithNote([Element.On(Attr.Italic), .. Text("words"), Element.Off(Attr.Italic)], kind: 1);

        var lines = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[0].EndnoteLines;

        Assert.Equal("Endnotes", lines[0].Text);
        Assert.Contains(lines[1].Block!.Lines.SelectMany(l => l.Atoms), a => a.Text == "words" && a.Font.Italic);
    }

    [Fact]
    public void A_note_that_moves_to_the_next_page_with_its_line_keeps_its_height()
    {
        var doc = WpDocument.FromText("");
        var content = (Element[])[Element.On(Attr.Bold), .. Text("one\ntwo\nthree"), Element.Off(Attr.Bold)];
        doc.Insert(0, [.. Text(string.Concat(Enumerable.Repeat("line\n", 44))), .. Text("noted"), new(CodeKind.Footnote, 0, new NoteData("one two three", null) { Content = content })]);

        var page = new DocumentLayout(doc, new FixedWidthMeasurer()).Pages[1];

        Assert.Equal(page.FootnoteEntryHeight(0) + DocumentLayout.NoteSeparator, page.FootnoteHeight, 3);
    }
}
