using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>One line of a header or footer, positioned on its page in points from the page's top-left corner.</summary>
internal readonly record struct PlacedLine(string Text, double X, double Baseline);

/// <summary>
/// Works out where a header or footer is drawn. The block is centred in the top or bottom margin, so it takes no room
/// from the text and pagination is unchanged (WordPerfect instead shrinks the text area by the header's height).
/// </summary>
internal static class HeaderFooterPlacement
{
    public const double FontSize = 10;
    public const double LineHeight = 12;

    public static List<PlacedLine> Place(HeaderFooter hf, bool header, PageSetup page, int pageNumber, Func<string, double> widthOf)
    {
        var lines = hf.ForPage(pageNumber).Split('\n');
        var blockHeight = lines.Length * LineHeight;
        var yTop = header
            ? Math.Max(2, (page.Top * 72 - blockHeight) / 2)
            : page.Height * 72 - page.Bottom * 72 + Math.Max(2, (page.Bottom * 72 - blockHeight) / 2);
        var left = page.Left * 72;
        var textWidth = page.TextWidth * 72;
        var result = new List<PlacedLine>(lines.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            var w = widthOf(lines[i]);
            var x = hf.Alignment switch
            {
                Justification.Center => left + (textWidth - w) / 2,
                Justification.Right => left + textWidth - w,
                _ => left,
            };
            result.Add(new PlacedLine(lines[i], x, yTop + i * LineHeight + FontSize * 0.9));
        }

        return result;
    }
}
