using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class OutlineSaveTests
{
    private static WpDocument Outlined()
    {
        var doc = WpDocument.FromText("");
        Element[] Text(string text) => [.. text.Select(c => Element.Char(c))];
        doc.Insert(0, [new(CodeKind.ParaNumber, 1), .. Text("First"), Element.HRt, new(CodeKind.ParaNumber, 2), .. Text("Under"), Element.HRt,
            new(CodeKind.ParaNumber, 1), .. Text("Second"), Element.HRt, .. Text("After")]);
        return doc;
    }

    private static List<int> Levels(WpDocument doc) => [.. Enumerable.Range(0, doc.Count).Where(i => doc[i].Kind == CodeKind.ParaNumber).Select(i => doc[i].Value)];

    [Fact]
    public void Outline_numbers_come_back_as_outline_numbers()
    {
        var bytes = Wp6Format.Write(Outlined());

        var back = Wp6Format.Read(bytes);

        Assert.Equal([1, 2, 1], Levels(back));
        Assert.DoesNotContain(Enumerable.Range(0, back.Count), i => back[i].Kind == CodeKind.Tab);
        Assert.Equal(Outlined().GetText(), back.GetText());
        // Saving again adds nothing more.
        var again = Wp6Format.Write(back);
        Assert.Equal(again, Wp6Format.Write(Wp6Format.Read(again)));
        Assert.Equal(bytes.Length, again.Length);
    }
}
