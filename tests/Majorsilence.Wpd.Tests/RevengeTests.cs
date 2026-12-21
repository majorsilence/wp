using Majorsilence.Wpd.Revenge;
using Xunit;

namespace Majorsilence.Wpd.Tests;

public class RevengeTests
{
    private static string Print(RvngPropertyList p) => p.GetPropString();

    [Fact]
    public void Units_print_as_librevenge_prints_them()
    {
        var p = new RvngPropertyList();
        p.Insert("a", 0.71667, RvngUnit.Inch);
        p.Insert("b", 1.0, RvngUnit.Percent);
        p.Insert("c", 8.0, RvngUnit.Point);
        p.Insert("d", 1440.0, RvngUnit.Twip);
        p.Insert("e", 0.00001, RvngUnit.Inch);
        p.Insert("f", true);
        p.Insert("g", 7);
        Assert.Equal("a: 0.7167in, b: 100.0000%, c: 8.0000pt, d: 1440*, e: 0.0000in, f: true, g: 7", Print(p));
    }

    [Fact]
    public void Keys_sort_by_ordinal_value_not_culture()
    {
        var p = new RvngPropertyList();
        p.Insert("style:name", "x");
        p.Insert("fo:color", "#000000");
        p.Insert("Fo:upper", "y");
        p.Insert("librevenge:a", "z");
        // 'F' (0x46) sorts before 'f' (0x66) and 'l' before 's'.
        Assert.Equal(["Fo:upper", "fo:color", "librevenge:a", "style:name"], p.Keys);
    }

    [Theory]
    [InlineData("12", "12")]
    [InlineData(" -3 ", "-3")]
    [InlineData("1.5", "1.5000")]
    [InlineData("2in", "2.0000in")]
    [InlineData("2.54cm", "1.0000in")]
    [InlineData("25.4mm", "1.0000in")]
    [InlineData("50%", "50.0000%")]
    [InlineData("12pt", "12.0000pt")]
    [InlineData("720*", "720*")]
    [InlineData("TRUE", "true")]
    [InlineData("false", "false")]
    [InlineData("#000000", "#000000")]
    [InlineData("1,062", "1,062")]
    [InlineData("", "")]
    [InlineData("12abc", "12abc")]
    [InlineData("1.5.2", "1.5.2")]
    [InlineData("99999999999", "99999999999.0000")]
    public void String_insert_guesses_the_type_as_librevenge_does(string input, string expected)
    {
        var p = new RvngPropertyList();
        p.Insert("k", input);
        Assert.Equal("k: " + expected, Print(p));
    }

    [Fact]
    public void Nested_vector_prints_in_parentheses_and_replaces_a_value()
    {
        var stop1 = new RvngPropertyList();
        stop1.Insert("style:position", 0.0, RvngUnit.Inch);
        var stop2 = new RvngPropertyList();
        stop2.Insert("style:position", 0.3933, RvngUnit.Inch);
        stop2.Insert("style:type", "right");
        var v = new RvngPropertyListVector();
        v.Append(stop1);
        v.Append(stop2);

        var p = new RvngPropertyList();
        p.Insert("style:tab-stops", 1);
        p.Insert("style:tab-stops", v);

        Assert.Equal("style:tab-stops: ((style:position: 0.0000in), (style:position: 0.3933in, style:type: right))", Print(p));
        Assert.Null(p["style:tab-stops"]);
        Assert.Equal("()", new RvngPropertyListVector().GetPropString());
    }

    [Fact]
    public void Copies_do_not_share_nested_vectors()
    {
        var v = new RvngPropertyListVector();
        v.Append(new RvngPropertyList());
        var p = new RvngPropertyList();
        p.Insert("v", v);
        var copy = p.Clone();
        p.Child("v")!.Clear();
        Assert.Equal(1, copy.Child("v")!.Count);
    }

    [Fact]
    public void Binary_data_prints_as_base64()
    {
        var p = new RvngPropertyList();
        p.Insert("d", new RvngBinaryData([0xFF, 0xD7, 0x50]));
        Assert.Equal("d: /9dQ", Print(p));
    }

    [Fact]
    public void Raw_generator_indents_and_closes_like_the_regression_files()
    {
        var w = new StringWriter();
        var g = new RvngRawTextGenerator(w);
        g.StartDocument(new RvngPropertyList());
        var span = new RvngPropertyList();
        span.Insert("fo:font-size", 8.0, RvngUnit.Point);
        g.OpenParagraph(new RvngPropertyList());
        g.OpenSpan(span);
        g.InsertText("hi");
        g.InsertTab();
        g.CloseSpan();
        g.CloseParagraph();
        g.EndDocument();

        Assert.Equal(
            "startDocument()\n  openParagraph()\n    openSpan(fo:font-size: 8.0000pt)\n      insertText(text: hi)\n      insertTab()\n    closeSpan()\n  closeParagraph()\nendDocument()\n",
            w.ToString());
    }

    [Fact]
    public void Callgraph_score_counts_unclosed_and_mismatched_calls()
    {
        var w = new StringWriter();
        using (var g = new RvngRawTextGenerator(w, printCallgraphScore: true))
        {
            g.StartDocument(new RvngPropertyList());
            g.OpenParagraph(new RvngPropertyList());
            g.CloseSpan();       // wrong label: a miss, and it pops the paragraph
            g.InsertText("x");   // prints nothing and does not count
        }

        Assert.Equal("2\n", w.ToString());   // one open document left on the stack + one miss
    }

    [Fact]
    public void Callgraph_score_is_minus_one_when_nothing_was_called()
    {
        var w = new StringWriter();
        using (new RvngRawTextGenerator(w, true)) { }
        Assert.Equal("-1\n", w.ToString());
    }
}
