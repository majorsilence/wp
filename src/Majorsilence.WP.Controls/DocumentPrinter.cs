using System.Drawing;
using Majorsilence.Forms.Printing;
using Majorsilence.Forms.Drawing;
using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;
using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.WP.Controls;

/// <summary>
/// Draws a document's pages for printing, print preview and PDF. It uses the same layout as the screen, so what prints is what
/// the Page view shows. Forms hands a print handler hundredths of an inch.
/// </summary>
public static class DocumentPrinter
{
    private const double Hundredths = 100.0 / 72.0;   // print units per point
    private const double PixelsPerPoint = 96.0 / 72.0;

    /// <summary>Makes a print document for a laid-out document.</summary>
    public static PrintDocument Create(WpDocument document, DocumentLayout layout, string name)
    {
        var printDoc = new PrintDocument { DocumentName = name };
        var page = document.Page;
        printDoc.DefaultPageSettings.PaperSize = new PaperSize("Custom", (int)Math.Round(page.Width * 100), (int)Math.Round(page.Height * 100));
        printDoc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
        var index = 0;
        var fonts = new Dictionary<(string, int, FontStyle), Font>();
        printDoc.BeginPrint += (_, _) => index = 0;
        printDoc.PrintPage += (_, e) =>
        {
            var pages = layout.Pages;
            DrawPage(e.Graphics!, document, pages[Math.Min(index, pages.Count - 1)], fonts);
            index++;
            e.HasMorePages = index < pages.Count;
        };
        printDoc.EndPrint += (_, _) =>
        {
            foreach (var f in fonts.Values) f.Dispose();
            fonts.Clear();
        };
        return printDoc;
    }

    private static void DrawPage(Graphics g, WpDocument doc, PageLayout page, Dictionary<(string, int, FontStyle), Font> fonts)
    {
        var left = doc.Page.Left * 72;
        var top = doc.Page.Top * 72;
        foreach (var line in page.Lines)
        {
            foreach (var a in line.Atoms)
            {
                var x = (left + line.Offset + a.X) * Hundredths;
                var baseline = (top + line.Top + line.Baseline + a.BaselineShift) * Hundredths;
                var style = (a.Font.Bold ? FontStyle.Bold : FontStyle.Regular) | (a.Font.Italic ? FontStyle.Italic : FontStyle.Regular);
                var color = a.State.Has(Attr.Redline) ? Color.FromArgb(0xC0, 0, 0) : a.State.Color != 0 ? Color.FromArgb(a.State.Color | unchecked((int)0xFF000000)) : Color.Black;
                using var brush = new SolidBrush(color);
                if (a.Kind == AtomKind.Word)
                {
                    var key = (a.Font.Name, (int)Math.Round(a.Font.Size * 4), style);
                    if (!fonts.TryGetValue(key, out var font))
                        fonts[key] = font = new Font(a.Font.Name, (float)(a.Font.Size * PixelsPerPoint), style, GraphicsUnit.Pixel);
                    g.DrawRun(a.Text, font, brush, (float)x, (float)baseline);
                }

                var w = (float)(a.Width * Hundredths);
                using var pen = new Pen(color, 1);
                if (a.State.Has(Attr.Underline) || a.State.Has(Attr.DoubleUnderline))
                {
                    var uy = (float)(baseline + a.Font.Size * Hundredths * 0.12);
                    g.DrawLine(pen, (float)x, uy, (float)x + w, uy);
                    if (a.State.Has(Attr.DoubleUnderline)) g.DrawLine(pen, (float)x, uy + 2, (float)x + w, uy + 2);
                }

                if (a.State.Has(Attr.Strikeout))
                {
                    var sy = (float)(baseline - a.Font.Size * Hundredths * 0.3);
                    g.DrawLine(pen, (float)x, sy, (float)x + w, sy);
                }
            }
        }
    }
}
