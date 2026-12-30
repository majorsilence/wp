using System.Text.RegularExpressions;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6StyleTests
{
    private static TextState Callout()
    {
        var style = new TextState("Arial", 14) { Justification = Justification.Right, LineSpacing = 1.5, Color = 0x336699 };
        style.Apply(Element.On(Attr.Bold));
        style.Apply(Element.On(Attr.Underline));
        return style;
    }

    private static void Same(TextState want, TextState got)
        => Assert.Equal((want.FontName, want.FontSize, want.Justification, want.LineSpacing, want.Color, want.Attributes),
            (got.FontName, got.FontSize, got.Justification, got.LineSpacing, got.Color, got.Attributes));

    private static WpDocument Reopen(WpDocument doc) => Wp6Format.Read(Wp6Format.Write(doc));

    [Fact]
    public void New_and_changed_styles_come_back_with_their_names()
    {
        var doc = WpDocument.FromText("x");
        doc.SetStyle("Callout", Callout());
        doc.SetStyle("Heading 1", Callout());
        doc.SetStyle("A much longer style name – one", Callout());
        doc.SetStyle("A much longer style name – two", new TextState("Courier New", 9));
        Assert.True(doc.Modified);

        var back = Reopen(doc);

        Same(Callout(), back.Styles["Callout"]);
        Same(Callout(), back.Styles["Heading 1"]);
        Same(Callout(), back.Styles["A much longer style name – one"]);
        Same(new TextState("Courier New", 9), back.Styles["A much longer style name – two"]);
        Assert.Equal(StyleSheet.Defaults().Count + 3, back.Styles.Count);
        Assert.Equal("x", back.GetText().TrimEnd());
    }

    [Fact]
    public void A_file_whose_styles_are_unchanged_is_written_as_it_was()
    {
        var doc = WpDocument.FromText("x");
        doc.SetStyle("Callout", Callout());
        var once = Wp6Format.Write(Reopen(doc));

        Assert.Equal(once, Wp6Format.Write(Wp6Format.Read(once)));
    }

    [Fact]
    public void A_style_can_be_changed_and_deleted_in_a_file_that_has_it()
    {
        var doc = WpDocument.FromText("x");
        doc.SetStyle("Callout", Callout());
        doc.SetStyle("Aside", Callout());

        var second = Reopen(doc);
        second.SetStyle("Callout", new TextState("Courier New", 9));
        second.SetStyle("Aside", null);
        var third = Reopen(second);

        Same(new TextState("Courier New", 9), third.Styles["Callout"]);
        Assert.DoesNotContain("Aside", third.Styles.Keys);
        Assert.Equal("x", third.GetText().TrimEnd());
    }

    [Fact]
    public void A_document_without_styles_of_its_own_gets_no_style_packets()
    {
        var back = Reopen(WpDocument.FromText("x"));

        Assert.Equal(StyleSheet.Defaults().Keys, back.Styles.Keys);
    }
}
