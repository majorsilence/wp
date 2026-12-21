using Majorsilence.WP.Document;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class DocumentTests
{
    private static string Codes(WpDocument d) => string.Join(" ", Enumerable.Range(0, d.Count).Select(i => d[i].IsChar ? d[i].RevealName : "[" + d[i].RevealName + "]"));

    [Fact]
    public void Text_round_trips_and_returns_become_hard_returns()
    {
        var d = WpDocument.FromText("ab\r\ncd\te");
        Assert.Equal("a b [HRt] c d [Tab] e", Codes(d));
        Assert.Equal("ab\ncd\te", d.GetText());
    }

    [Fact]
    public void Undo_and_redo_restore_exactly_and_typing_coalesces()
    {
        var d = new WpDocument();
        d.InsertText(0, "a", typing: true);
        d.InsertText(1, "b", typing: true);
        d.InsertText(2, "c", typing: true);
        d.Delete(0, 1);
        Assert.Equal("bc", d.GetText());
        Assert.Equal(1, d.Undo());          // the delete; the caret goes after the restored text
        Assert.Equal("abc", d.GetText());
        d.Undo();                           // all three typed characters in one step
        Assert.Equal("", d.GetText());
        Assert.False(d.CanUndo);
        d.Redo();
        Assert.Equal("abc", d.GetText());
        d.Redo();
        Assert.Equal("bc", d.GetText());
    }

    [Fact]
    public void A_new_edit_clears_redo()
    {
        var d = WpDocument.FromText("x");
        d.InsertText(1, "y");
        d.Undo();
        Assert.True(d.CanRedo);
        d.InsertText(1, "z");
        Assert.False(d.CanRedo);
    }

    [Fact]
    public void Bold_over_a_selection_inserts_a_pair_and_a_second_toggle_removes_it()
    {
        var d = WpDocument.FromText("abcd");
        var (s, e) = Formatting.ToggleAttribute(d, 1, 3, Attr.Bold);
        Assert.Equal("a [Bold] b c [/Bold] d", Codes(d));
        Assert.True(d.StateAt(3).Has(Attr.Bold));
        Assert.False(d.StateAt(5).Has(Attr.Bold));

        Assert.Equal((2, 4), (s, e));   // still around "bc"
        Formatting.ToggleAttribute(d, s, e, Attr.Bold);
        Assert.Equal("a b c d", Codes(d));   // pairs that cancel out are removed
    }

    [Fact]
    public void Formatting_is_one_undo_step()
    {
        var d = WpDocument.FromText("abcd");
        Formatting.ToggleAttribute(d, 1, 3, Attr.Italic);
        d.Undo();
        Assert.Equal("a b c d", Codes(d));
        Assert.False(d.CanUndo);
    }

    [Fact]
    public void Partly_bold_selection_becomes_bold_throughout()
    {
        var d = WpDocument.FromText("abcd");
        Formatting.ToggleAttribute(d, 0, 2, Attr.Bold);          // [Bold] a b [/Bold] c d
        Formatting.ToggleAttribute(d, 0, d.Count, Attr.Bold);    // not all bold -> bold everything
        var s = d.StateAt(d.Count - 1);
        Assert.True(s.Has(Attr.Bold));
        for (var i = 0; i < d.Count; i++)
            if (d[i].IsChar) Assert.True(d.StateAt(i).Has(Attr.Bold), "char " + i);
    }

    [Fact]
    public void Deleting_an_attribute_code_deletes_its_partner()
    {
        var d = WpDocument.FromText("abc");
        Formatting.ToggleAttribute(d, 0, 3, Attr.Underline);
        d.DeleteCode(0);
        Assert.Equal("a b c", Codes(d));
        d.Undo();
        Assert.Equal("[Und] a b c [/Und]", Codes(d));
    }

    [Fact]
    public void Justification_is_one_code_at_the_start_of_each_paragraph_touched()
    {
        var d = WpDocument.FromText("one\ntwo\nthree");
        Formatting.SetJustification(d, 5, 9, Justification.Center);   // touches "two" and "three"
        Assert.Equal("o n e [HRt] [Just:Center] t w o [HRt] [Just:Center] t h r e e", Codes(d));
        Formatting.SetJustification(d, 5, 5, Justification.Right);    // replaces, not stacks
        Assert.Equal("o n e [HRt] [Just:Right] t w o [HRt] [Just:Center] t h r e e", Codes(d));
        Assert.Equal(Justification.Right, d.StateAt(d.ParagraphStart(7) + 3).Justification);
    }

    [Fact]
    public void Font_size_over_a_selection_restores_the_previous_size()
    {
        var d = WpDocument.FromText("abc");
        Formatting.SetFontSize(d, 1, 2, 20);
        Assert.Equal(20, d.StateAt(2).FontSize);
        Assert.Equal(12, d.StateAt(d.Count).FontSize);
    }

    [Fact]
    public void Paragraph_boundaries_and_effective_size()
    {
        var d = WpDocument.FromText("ab\ncd");
        Assert.Equal(0, d.ParagraphStart(1));
        Assert.Equal(2, d.ParagraphEnd(1));
        Assert.Equal(3, d.ParagraphStart(4));
        Assert.Equal(d.Count, d.ParagraphEnd(4));
        var s = new TextState();
        s.Apply(Element.On(Attr.Large));
        Assert.Equal(14.4, s.EffectiveSize, 6);
    }
}
