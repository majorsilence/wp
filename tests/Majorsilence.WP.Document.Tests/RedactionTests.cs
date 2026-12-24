using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class RedactionTests
{
    private const string Block = Redaction.Block;

    private static WpDocument Marked(string text, int start, int length)
    {
        var doc = WpDocument.FromText(text);
        Formatting.ToggleAttribute(doc, start, start + length, Attr.Redact);
        return doc;
    }

    private static Element[] Elements(WpDocument doc) => doc.Slice(0, doc.Count);

    private static string Redact(WpDocument doc, params string[] words) => Redaction.Apply(doc, new RedactionOptions { Words = words }).Document.GetText();

    [Fact]
    public void Marked_text_becomes_a_block_of_fixed_length_and_the_original_is_untouched()
    {
        var doc = Marked("Paid to Alexandra today", 8, 9);
        Assert.Equal("Alexandra", Assert.Single(Redaction.Marks(doc)).Text);
        var before = doc.Slice(0, doc.Count);
        doc.Modified = false;
        var (copy, places) = Redaction.Apply(doc, new RedactionOptions());
        Assert.Equal("Paid to " + Block + " today", copy.GetText());
        Assert.Equal(1, places);
        Assert.Equal(before, doc.Slice(0, doc.Count));
        Assert.False(doc.Modified);
        Assert.Empty(Redaction.Marks(copy));
        Redaction.Unmark(doc, Redaction.Marks(doc)[0]);
        Assert.Empty(Redaction.Marks(doc));
        Assert.Equal("Paid to Alexandra today", doc.GetText());
    }

    [Fact]
    public void Marked_text_is_removed_everywhere_unless_that_is_turned_off()
    {
        var doc = Marked("Smith met SMITH and Smithson", 0, 5);
        Assert.Equal($"{Block} met {Block} and {Block}son", Redact(doc));
        Assert.Equal($"{Block} met SMITH and Smithson", Redaction.Apply(doc, new RedactionOptions { EverywhereMarked = false }).Document.GetText());
        Assert.Equal($"{Block} met {Block} and Smithson", Redaction.Apply(doc, new RedactionOptions { WholeWords = true }).Document.GetText());
    }

    [Fact]
    public void Very_short_terms_match_whole_words_only() => Assert.Equal($"{Block} cat at {Block}", Redact(WpDocument.FromText("a cat at a"), "a"));

    [Fact]
    public void Words_are_found_through_codes_line_breaks_and_typographic_characters()
    {
        var doc = WpDocument.FromText("John\u00a0 Smith, John\nSmith, O\u2019Hara");
        Formatting.ToggleAttribute(doc, 1, 3, Attr.Bold);
        var (copy, _) = Redaction.Apply(doc, new RedactionOptions { Words = ["john smith", "o'hara"] });
        Assert.Equal($"{Block}, {Block}\n{Block}, {Block}", copy.GetText());

        // Codes that take no room do not split a word.
        var split = WpDocument.FromText("Smith left");
        split.Insert(2, [new Element(CodeKind.Justification, 2), new Element(CodeKind.LineSpacing, 200), new Element(CodeKind.TabSet, 0, new TabSettings(1, [], null)), new Element(CodeKind.Footnote, 0, "n"), new Element(CodeKind.Unknown, 0, new RawCode("Style", [1]))]);
        Assert.DoesNotContain("th", Redact(split, "Smith"), StringComparison.Ordinal);

        // A word hyphenated at the end of a line: soft hyphen, soft return.
        var broken = new WpDocument();
        broken.Load([.. WpDocument.ToElements("Smi"), new Element(CodeKind.Unknown, 0, new RawCode("SHyph", [0x83])), new Element(CodeKind.SoftReturn), .. WpDocument.ToElements("th left")]);
        Assert.Equal(Block + " left", Redact(broken, "Smith"));
    }

    [Fact]
    public void Notes_boxes_cells_and_headers_are_covered()
    {
        var doc = new WpDocument();
        doc.Load(
        [
            new Element(CodeKind.TableStart, 1, 1), .. WpDocument.ToElements("cell Smith"), new Element(CodeKind.Cell),
            new Element(CodeKind.Footnote, 0, "note Smith"), new Element(CodeKind.Footnote, 1, new NoteData("end Smith", [1, 2])),
            new Element(CodeKind.TextBox, 0, new TextBoxData("box Smith", 2)), .. WpDocument.ToElements("x"),
        ]);
        doc.Page.Header = new HeaderFooter("Smith " + HeaderFooter.PageNumber);
        doc.Page.FooterB = new HeaderFooter("by smith");
        doc.Styles["Smith heading"] = new TextState();
        var (copy, places) = Redaction.Apply(doc, new RedactionOptions { Words = ["Smith"] });
        Assert.Equal(6, places);
        var all = string.Join('|', copy.Slice(0, copy.Count).Select(e => e.NoteText + (e.Data as TextBoxData)?.Text)) + copy.GetText() + copy.Page.Header!.Text + copy.Page.FooterB!.Text;
        Assert.DoesNotContain("smith", all, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("note " + Block, all, StringComparison.Ordinal);
        Assert.Equal(Block + " " + HeaderFooter.PageNumber, copy.Page.Header.Text);
        Assert.DoesNotContain("Smith heading", copy.Styles.Keys);
        Assert.Null(copy.Slice(0, copy.Count).Select(e => e.Original).FirstOrDefault(o => o is not null));
    }

    [Fact]
    public void A_mark_round_a_note_or_picture_removes_it()
    {
        var doc = new WpDocument();
        doc.Load([Element.On(Attr.Redact), new Element(CodeKind.Footnote, 0, "all of this"), new Element(CodeKind.Picture, 0, new PictureData([1], 9, 9)), Element.Off(Attr.Redact)]);
        var (copy, places) = Redaction.Apply(doc, new RedactionOptions { Flatten = p => p.Bytes });
        Assert.Equal(2, places);
        Assert.Equal(Block, copy[0].NoteText);
        Assert.DoesNotContain(copy.Slice(0, copy.Count), e => e.Kind == CodeKind.Picture);
    }

    [Fact]
    public void Nothing_unknown_or_raw_is_carried_over()
    {
        var doc = new WpDocument { Preserved = [1, 2, 3], FilePath = "/tmp/Smith.wpd" };
        doc.Load([new Element(CodeKind.Unknown, 0, new RawCode("Undo", [1])), new Element((CodeKind)250, 0, "future"), new Element(CodeKind.Char, 'a', new RawCode(null, [2])),
            new Element(CodeKind.TabSet, 0, new TabSettings(0.5, [1, 2], [3])), new Element(CodeKind.Columns, 2, new ColumnSettings([2, 3], [0.5], [4]))]);
        var (copy, _) = Redaction.Apply(doc, new RedactionOptions());
        Assert.Null(copy.Preserved);
        Assert.Null(copy.FilePath);
        Assert.Equal([CodeKind.Char, CodeKind.TabSet, CodeKind.Columns], copy.Slice(0, copy.Count).Select(e => e.Kind));
        Assert.All(copy.Slice(0, copy.Count), e => Assert.Null(e.Original));
        Assert.Equal([1.0, 2.0], ((TabSettings)Elements(Wp6Format.Read(CrossCheck.Write(copy))).First(e => e.Kind == CodeKind.TabSet).Data!).Stops.Take(2));
    }

    [Fact]
    public void Marks_are_not_written_to_a_wpd_file_and_blocks_are()
    {
        var doc = Marked("keep secret", 5, 6);
        Assert.Equal(CrossCheck.Write(WpDocument.FromText("keep secret")), CrossCheck.Write(doc));
        var (copy, _) = Redaction.Apply(doc, new RedactionOptions());
        Assert.True(Wp6Format.CanWriteText(copy));
        Assert.Equal("keep " + Block, Wp6Format.Read(CrossCheck.Write(copy)).GetText());
    }
}
