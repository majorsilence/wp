using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>One line of a header or footer, positioned on its page in points from the page's top-left corner.</summary>
internal readonly record struct PlacedLine(string Text, double X, double Baseline);

/// <summary>
/// Works out where a header or footer is drawn. The block is centred in the top or bottom margin, so it takes no room
/// from the text and pagination is unchanged (WordPerfect instead shrinks the text area by the header's height). A picture
/// is different: it does take room, see <see cref="Picture"/>.
/// </summary>
internal static class HeaderFooterPlacement
{
    public const double FontSize = 10;
    public const double LineHeight = 12;

    /// <summary>Gets where the picture of a header or footer is drawn, in points from the page's top-left corner: at the
    /// start or the end of the text area, in the room the layout left for it.</summary>
    public static (double X, double Y, double Width, double Height) Picture(HeaderFooter hf, bool header, PageSetup page, Majorsilence.WP.Layout.PageLayout layout)
    {
        var (width, height) = hf.PictureSize(page);
        var spare = page.TextWidth * 72 - width;
        var x = page.Left * 72 + hf.Alignment switch { Justification.Center => spare / 2, Justification.Right => spare, _ => 0 };
        var y = header ? page.Top * 72 + layout.TopShift - height : (page.Height - page.Bottom) * 72 - layout.BottomShift;
        return (x, y, width, height);
    }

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

/// <summary>Works out where a page's footnotes are drawn: at the bottom of the text area, under a short rule.</summary>
internal static class FootnotePlacement
{
    /// <summary>Gets the y of the separator rule and the baselines of the footnote lines, in points from the page's top.</summary>
    public static (double Rule, List<double> Baselines) Place(Majorsilence.WP.Layout.PageLayout page, PageSetup setup)
    {
        var top = (setup.Height - setup.Bottom) * 72 - page.BottomShift - page.FootnoteHeight;
        var baselines = new List<double>(page.FootnoteLines.Count);
        // A formatted note's place in the list holds where its block ends, as a line's holds its baseline, 3 above its end.
        var y = top + Majorsilence.WP.Layout.DocumentLayout.NoteSeparator;
        for (var i = 0; i < page.FootnoteLines.Count; i++)
        {
            y += page.FootnoteEntryHeight(i);
            baselines.Add(y - 3);
        }
        return (top + 4, baselines);
    }
}
