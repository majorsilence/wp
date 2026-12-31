using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Layout.Tests;

public class MidDocumentTests
{
    private static Element[] Text(string text) => [.. text.Select(c => c == '\n' ? Element.HRt : Element.Char(c))];

    private static Line LineOf(DocumentLayout layout, string word)
        => layout.Pages.SelectMany(p => p.Lines).First(l => l.Atoms.Any(a => a.Text == word));

    private static double XOf(DocumentLayout layout, string word) => LineOf(layout, word).Atoms.First(a => a.Text == word).X;

    [Fact]
    public void Margins_changed_partway_move_what_follows()
    {
        var doc = WpDocument.FromText("");
        // Half an inch more at the left from the second paragraph, and back in the third.
        doc.Insert(0, [.. Text("first\n"), new(CodeKind.Margins, 0, new MarginChange(1.5, null, null, null, null)), .. Text("second\n"),
            new(CodeKind.Margins, 0, new MarginChange(1, null, null, null, null)), .. Text("third")]);

        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());

        Assert.Equal(0, XOf(layout, "first"), 3);
        Assert.Equal(36, XOf(layout, "second"), 3);
        Assert.Equal(0, XOf(layout, "third"), 3);
    }

    [Fact]
    public void A_header_defined_partway_starts_with_its_page_and_a_discontinued_one_stops()
    {
        var doc = WpDocument.FromText("");
        doc.Page.Header = new HeaderFooter("one", Justification.Left);
        doc.Insert(0, [.. Text("a"), Element.HPg, new(CodeKind.HeaderChange, 0, new HeaderChange(0, new HeaderFooter("two", Justification.Left), null)), .. Text("b"), Element.HPg,
            .. Text("c"), Element.HPg, new(CodeKind.HeaderChange, 0, new HeaderChange(0, null, null)), .. Text("d")]);

        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());

        Assert.Equal(["one", "two", "two", null], layout.Pages.Select((p, i) => p.HeaderFor(i + 1, doc.Page)?.Text));
    }

    [Fact]
    public void A_top_margin_changed_partway_moves_its_page()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [.. Text("a"), Element.HPg, new(CodeKind.Margins, 0, new MarginChange(null, null, 2, null, null)), .. Text("b")]);

        var layout = new DocumentLayout(doc, new FixedWidthMeasurer());

        Assert.Equal(0, LineOf(layout, "a").Top, 3);
        Assert.Equal(72, LineOf(layout, "b").Top, 3);
    }

    [Fact]
    public void They_are_kept_in_a_WordPerfect_file()
    {
        var doc = WpDocument.FromText("");
        doc.Page.Header = new HeaderFooter("one", Justification.Left);
        doc.Insert(0, [.. Text("a"), Element.HPg, new(CodeKind.HeaderChange, 0, new HeaderChange(0, new HeaderFooter("two", Justification.Left), null)),
            new(CodeKind.Margins, 0, new MarginChange(2, null, null, null, null)), .. Text("b")]);

        var bytes = Wp6Format.Write(doc);
        var back = Wp6Format.Read(bytes);

        var codes = Enumerable.Range(0, back.Count).Select(i => back[i].Data).ToList();
        Assert.Equal("two", Assert.Single(codes.OfType<HeaderChange>()).Value?.Text);
        Assert.Equal(2, Assert.Single(codes.OfType<MarginChange>()).Left);
        Assert.Equal("one", back.Page.Header?.Text);
        Assert.Equal(bytes, Wp6Format.Write(back));
    }

    [Fact]
    public void Redaction_reaches_the_text_of_a_later_header()
    {
        var doc = WpDocument.FromText("");
        doc.Insert(0, [.. Text("a"), Element.HPg, new(CodeKind.HeaderChange, 0, new HeaderChange(0, new HeaderFooter("Secret name", Justification.Left), null))]);

        var (copy, _) = Redaction.Apply(doc, new RedactionOptions { Words = ["Secret"] });

        var header = Enumerable.Range(0, copy.Count).Select(i => copy[i].Data).OfType<HeaderChange>().Single();
        Assert.DoesNotContain("Secret", header.Value!.Text, StringComparison.Ordinal);
    }
}
