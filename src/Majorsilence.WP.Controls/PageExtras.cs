using System.Drawing;
using System.Globalization;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>A number stamped on each page of a print or PDF, one higher on every page; the document itself is not changed.</summary>
/// <param name="Prefix">What stands before the number.</param>
/// <param name="Start">The number of the first page.</param>
/// <param name="Digits">The fewest digits, filled up with zeros (1 to 12).</param>
/// <param name="Position">Where at the foot of the page.</param>
public sealed record BatesStamp(string Prefix, long Start = 1, int Digits = 6, Justification Position = Justification.Right)
{
    /// <summary>Gets the stamp of a page, counted from 0.</summary>
    public string For(int page) => Prefix + (Start + page).ToString("D" + Math.Clamp(Digits, 1, 12).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
}

/// <summary>Draws what is on the paper rather than in the text, for the screen and for printing.</summary>
internal static class PageExtras
{
    /// <summary>Draws the line numbers and rules of pleading paper.</summary>
    /// <param name="g">Where to draw.</param>
    /// <param name="layout">The layout, which knows where the lines are.</param>
    /// <param name="left">The left edge of the page.</param>
    /// <param name="top">The top edge of the page.</param>
    /// <param name="scale">Units per point.</param>
    /// <param name="ink">The colour.</param>
    public static void DrawPleading(Graphics g, DocumentLayout layout, double left, double top, double scale, Color ink)
    {
        if (layout.Pleading() is not { } paper) return;
        using var brush = new SolidBrush(ink);
        using var pen = new Pen(ink, 1);
        foreach (var number in paper.Numbers)
            ExactText.Draw(g, number.Text, paper.Font.Name, FontStyle.Regular, paper.Font.Size * scale, brush, left + number.X * scale, top + number.Baseline * scale);
        foreach (var x in paper.Rules) g.DrawLine(pen, (float)(left + x * scale), (float)top, (float)(left + x * scale), (float)(top + paper.Height * scale));
    }

    /// <summary>Draws a Bates number near the bottom edge, below where a footer goes.</summary>
    public static void DrawBates(Graphics g, PageSetup page, BatesStamp stamp, int index, double scale)
    {
        const double size = 10, fromBottom = 14;
        using var font = new Font("Arial", (float)(size * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.Black);
        var text = stamp.For(index);
        var width = g.MeasureRunWidth(text, font);
        var paper = page.Width * 72 * scale;
        var x = stamp.Position switch { Justification.Left => page.Left * 72 * scale, Justification.Center => (paper - width) / 2, _ => paper - page.Right * 72 * scale - width };
        g.DrawRun(text, font, brush, (float)x, (float)((page.Height * 72 - fromBottom) * scale));
    }
}
