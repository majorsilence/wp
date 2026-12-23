using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class GeneratedTableTests
{
    private static IEnumerable<Element> Heading(WpDocument doc, int level, string text)
    {
        var s = doc.Styles["Heading " + level];
        var on = Enumerable.Range(0, Attr.Count).Where(s.Has).ToList();
        return [new Element(CodeKind.FontSize, (int)(s.FontSize * 100)), .. on.Select(Element.On), .. WpDocument.ToElements(text), .. on.Select(Element.Off), new Element(CodeKind.FontSize, 1200), Element.HRt];
    }

    // The page a line of text is really on, worked out from the lines of each page.
    private static int PageOf(WpDocument doc, DocumentLayout layout, string text)
    {
        var table = Marks.Table(doc, GeneratedTables.Contents);
        for (var p = 0; p < layout.Pages.Count; p++)
            if (layout.Pages[p].Lines.Any(l => (table is not var (a, b) || l.End > b || l.End <= a) && doc.GetText(l.Start, l.End - l.Start).Contains(text, StringComparison.Ordinal))) return p + 1;
        return 0;
    }

    private static string TableText(WpDocument doc, int table)
    {
        var (start, end) = Marks.Table(doc, table)!.Value;
        return doc.GetText(start, end - start);
    }

    [Fact]
    public void A_contents_table_longer_than_a_page_still_has_the_right_page_numbers()
    {
        var doc = new WpDocument();
        var items = new List<Element>();
        for (var i = 1; i <= 70; i++)
        {
            items.AddRange(Heading(doc, i % 5 == 1 ? 1 : 2, "Chapter" + i + "."));
            items.AddRange(WpDocument.ToElements(string.Concat(Enumerable.Repeat("Text of the chapter.\n", 11))));
        }

        doc.Load(items);
        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());
        Assert.Equal(70, GeneratedTables.Generate(doc, layout, GeneratedTables.Contents, 0));
        var lines = TableText(doc, GeneratedTables.Contents).Split('\n').Where(l => l.Contains('\t', StringComparison.Ordinal) && l.Contains("Chapter", StringComparison.Ordinal)).Select(l => l.Split('\t')).ToList();
        Assert.Equal(70, lines.Count);
        Assert.All(lines, l => Assert.Equal(PageOf(doc, layout, l[^2]).ToString(System.Globalization.CultureInfo.InvariantCulture), l[^1]));
        Assert.True(PageOf(doc, layout, "Chapter1.") >= 2);

        // Written again, nothing changes; after more text, only its numbers do; one undo takes the table away.
        var before = doc.Slice(0, doc.Count);
        GeneratedTables.Generate(doc, layout, GeneratedTables.Contents, 500);
        Assert.Equal(before, doc.Slice(0, doc.Count));
        doc.InsertText(Marks.Table(doc, 0)!.Value.End, string.Concat(Enumerable.Repeat("More\n", 60)));
        GeneratedTables.Generate(doc, layout, GeneratedTables.Contents, 0);
        Assert.Equal(1, Enumerable.Range(0, doc.Count).Count(i => doc[i].Data is MarkData { Kind: MarkKind.TableStart }));
        Assert.EndsWith("\t" + PageOf(doc, layout, "Chapter70."), TableText(doc, 0).TrimEnd('\n'), StringComparison.Ordinal);
        doc.Undo();
        doc.Undo();
        doc.Undo();
        Assert.Equal(items, doc.Slice(0, doc.Count));
    }

    [Fact]
    public void Marked_text_and_levels_are_listed_and_what_follows_keeps_its_look()
    {
        var doc = new WpDocument();
        doc.Load([Element.On(Attr.Italic), .. WpDocument.ToElements("before "), new Element(CodeKind.Mark, 0, new MarkData(MarkKind.Contents, "Marked", Category: 2)), .. WpDocument.ToElements("marked words\n"), Element.HPg, .. WpDocument.ToElements("last")]);
        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());
        Assert.Equal(1, GeneratedTables.Generate(doc, layout, GeneratedTables.Contents, doc.Count));
        Assert.True(doc.StateAt(doc.Count).Has(Attr.Italic));
        var (start, end) = Marks.Table(doc, 0)!.Value;
        Assert.Equal(CodeKind.HardPage, doc[start - 1].Kind);   // after the page break, not before it
        Assert.Equal("last", doc.GetText(end, doc.Count - end));
        Assert.Contains("Marked\t1\n", doc.GetText(start, end - start), StringComparison.Ordinal);
        Assert.False(doc.StateAt(start + 8).Has(Attr.Italic));

        // Without its end mark, the text after the start is the user's own and is left alone.
        doc.Delete(end - 1, 1);
        Assert.Equal((start, start + 1), Marks.Table(doc, 0));
        Assert.Equal(0, GeneratedTables.Generate(new WpDocument(), new DocumentLayout(new WpDocument(), new FixedWidthMeasurer()), 0, 0));
    }

    [Fact]
    public void Authorities_are_grouped_sorted_and_listed_once_per_page()
    {
        var doc = WpDocument.FromText("Smith v. Jones, 1 U.S. 2 (1900) holds. Smith at 3. Smithson is not cited.\n28 U.S.C. 1331 applies.\nAdams v. Baker, 5 U.S. 6. Nothing\nSmith again.");
        var page = doc.GetText().IndexOf("Smith again", StringComparison.Ordinal);
        doc.Insert(page, Element.HPg);
        Assert.Equal(3, Marks.MarkAll(doc, new MarkData(MarkKind.Authority, "Smith v. Jones, 1 U.S. 2 (1900)", "Smith", 1)));
        Assert.Equal(0, Marks.MarkAll(doc, new MarkData(MarkKind.Authority, "Smith v. Jones, 1 U.S. 2 (1900)", "Smith", 1)));
        Assert.Equal(1, Marks.MarkAll(doc, new MarkData(MarkKind.Authority, "28 U.S.C. 1331", "", 2)));
        Assert.Equal(1, Marks.MarkAll(doc, new MarkData(MarkKind.Authority, "Adams v. Baker, 5 U.S. 6", "", 1)));
        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());
        GeneratedTables.Generate(doc, layout, GeneratedTables.Authorities, 0);
        Assert.Equal("\tTable of Authorities\n\nCases\nAdams v. Baker, 5 U.S. 6\t1\nSmith v. Jones, 1 U.S. 2 (1900)\t1, 2\n\nStatutes\n28 U.S.C. 1331\t1\n\n", TableText(doc, GeneratedTables.Authorities));
        Assert.Equal(0, Marks.MarkAll(doc, new MarkData(MarkKind.Authority, "28 U.S.C. 1331", "", 2)));   // not in the table itself
    }

    [Fact]
    public void Tables_and_marks_survive_docx()
    {
        var doc = new WpDocument();
        doc.Load([.. Heading(doc, 1, "One"), new Element(CodeKind.Mark, 0, new MarkData(MarkKind.Authority, "A \"quoted\" v. B\\C", "A", 3)), .. WpDocument.ToElements("A cited\n"), .. Heading(doc, 2, "Two"), .. WpDocument.ToElements("end")]);
        doc.Page.PleadingLines = 25;
        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());
        GeneratedTables.Generate(doc, layout, GeneratedTables.Contents, 0);
        GeneratedTables.Generate(doc, layout, GeneratedTables.Authorities, doc.Count);
        var back = DocxFormat.Read(DocxFormat.Write(doc));
        Assert.Equal(25, back.Page.PleadingLines);
        Assert.Equal(Marks.Authorities(doc).Select(a => a.Mark), Marks.Authorities(back).Select(a => a.Mark));
        Assert.Equal(TableText(doc, 0).TrimStart('\t'), TableText(back, 0).TrimStart('\t'));
        var text = back.GetText();
        layout = new DocumentLayout(back, new FixedWidthMeasurer());
        Assert.Equal(2, GeneratedTables.Generate(back, layout, GeneratedTables.Contents, 0));
        Assert.Equal(1, GeneratedTables.Generate(back, layout, GeneratedTables.Authorities, 0));
        Assert.Equal(text.Replace("\t", "", StringComparison.Ordinal), back.GetText().Replace("\t", "", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(28)]
    [InlineData(25)]
    public void Lines_spaced_for_pleading_paper_stand_beside_its_numbers(int count)
    {
        var doc = WpDocument.FromText(string.Join('\n', Enumerable.Range(1, count * 2)));
        Formatting.SetFontSize(doc, 0, 1, 18);   // a heading keeps the lines after it in step
        doc.Page.PleadingLines = count;
        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());
        Formatting.SetLineSpacing(doc, 0, doc.Count, Math.Round(layout.PleadingSpacing, 2));
        Assert.Equal(2, layout.Pages.Count);
        var numbers = layout.Pleading()!.Numbers;
        foreach (var page in layout.Pages)
        {
            Assert.Equal(count, page.Lines.Count);
            for (var i = 0; i < count; i++) Assert.Equal(numbers[i].Baseline, doc.Page.Top * 72 + page.Lines[i].Top + page.Lines[i].Baseline, 0.1);
        }

        doc.Page.PleadingLines = 0;
        Assert.Null(layout.Pleading());
    }
}
