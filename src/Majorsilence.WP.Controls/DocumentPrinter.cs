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

    /// <summary>Makes a print document for a laid-out document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="layout">Its layout.</param>
    /// <param name="name">The name of the job or file.</param>
    /// <param name="bates">Numbers for the pages, or null.</param>
    /// <param name="formFields">Whether to draw what is in form fields; false when a PDF gets them as fields to fill in.</param>
    public static PrintDocument Create(WpDocument document, DocumentLayout layout, string name, BatesStamp? bates = null, bool formFields = true)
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
            DrawPage(e.Graphics!, document, pages[Math.Min(index, pages.Count - 1)], fonts, index + 1, formFields);
            PageExtras.DrawPleading(e.Graphics!, layout, 0, 0, Hundredths, Color.Black);
            if (bates is not null) PageExtras.DrawBates(e.Graphics!, page, bates, index, Hundredths);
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

    private static void DrawPage(Graphics g, WpDocument doc, PageLayout page, Dictionary<(string, int, FontStyle), Font> fonts, int pageNumber, bool formFields)
    {
        DrawHeaderFooters(g, doc, fonts, pageNumber);
        DrawFootnotes(g, doc, page, fonts);
        if (page.EndnoteLines.Count > 0)
        {
            var nkey = ("Times New Roman", (int)(DocumentLayout.NoteFont.Size * 4), FontStyle.Regular);
            if (!fonts.TryGetValue(nkey, out var nfont))
                fonts[nkey] = nfont = ExactText.FontFor(g, "Times New Roman", DocumentLayout.NoteFont.Size * Hundredths);
            using var nbrush = new SolidBrush(Color.Black);
            foreach (var l in page.EndnoteLines)
                g.DrawRun(l.Text, nfont, nbrush, (float)(doc.Page.Left * 72 * Hundredths), (float)((doc.Page.Top * 72 + l.Top + 9) * Hundredths));
        }
        using (var borderPen = new Pen(Color.Black, 1))
        {
            foreach (var r in page.TableRows)
            {
                if (r.Fill is { } fills)
                    for (var c = 0; c < r.Cols; c++)
                        if (fills[c] >= 0)
                        {
                            var span = Math.Max(1, r.Spans?[c] ?? 1);
                            using var fillBrush = new SolidBrush(Color.FromArgb(fills[c] | unchecked((int)0xFF000000)));
                            g.FillRectangle(fillBrush, (float)((doc.Page.Left * 72 + r.ColumnX(c)) * Hundredths), (float)((doc.Page.Top * 72 + r.Top) * Hundredths), (float)((r.ColumnX(Math.Min(r.Cols, c + span)) - r.ColumnX(c)) * Hundredths), (float)(r.Height * Hundredths));
                        }

                if (r.Borders == TableBorders.None) continue;
                var x0 = (float)((doc.Page.Left * 72 + r.X) * Hundredths);
                var x1 = (float)((doc.Page.Left * 72 + r.ColumnX(r.Cols)) * Hundredths);
                var y0 = (float)((doc.Page.Top * 72 + r.Top) * Hundredths);
                var y1 = (float)((doc.Page.Top * 72 + r.Top + r.Height) * Hundredths);
                if (r.HasLineAbove) g.DrawLine(borderPen, x0, y0, x1, y0);
                if (r.HasLineBelow) g.DrawLine(borderPen, x0, y1, x1, y1);
                for (var c = 0; c <= r.Cols; c++)
                {
                    if (c != 0 && c != r.Cols && !r.HasLineBefore(c)) continue;
                    var x = (float)((doc.Page.Left * 72 + r.ColumnX(c)) * Hundredths);
                    g.DrawLine(borderPen, x, y0, x, y1);
                }
            }
        }
        var left = doc.Page.Left * 72;
        var top = doc.Page.Top * 72;
        foreach (var (line, repeated) in page.RepeatedLines.Select(l => (l, true)).Concat(page.Lines.Select(l => (l, false))))
        {
            foreach (var f in line.Floats)
            {
                var at = new RectangleF((float)((doc.Page.Left * 72 + line.BlockX + f.X) * Hundredths), (float)((doc.Page.Top * 72 + line.Top + f.Drop) * Hundredths), (float)(f.Width * Hundredths), (float)(f.Height * Hundredths));
                if (f.Picture.Drawing is { } shapes) DrawingRenderer.Draw(g, shapes, at);
                else if (Picture(f.Picture) is { } floating) g.DrawImage(floating, at);
            }

            foreach (var a in line.Atoms)
            {
                var x = (left + line.Left + a.X) * Hundredths;
                var baseline = (top + line.Top + line.Baseline + a.BaselineShift) * Hundredths;
                if (a.Kind == AtomKind.Rule)
                {
                    using var rulePen = new Pen(Color.Black, 1);
                    var ry = (float)(baseline - a.PictureHeight / 2 * Hundredths);
                    g.DrawLine(rulePen, (float)x, ry, (float)(x + a.Width * Hundredths), ry);
                    continue;
                }

                if (a.Kind == AtomKind.Box)
                {
                    var bx = (float)(x + a.BoxOffset * Hundredths);
                    var bh = (float)(a.PictureHeight * Hundredths);
                    var by = (float)(baseline - bh);
                    using (var boxPen = new Pen(Color.Black, 1)) g.DrawRectangle(boxPen, bx, by, (float)(a.BoxWidth * Hundredths), bh);
                    using var boxBrush = new SolidBrush(Color.Black);
                    var lh = a.Font.Size * 1.2;
                    for (var k = 0; k < a.BoxLines!.Count; k++)
                        ExactText.Draw(g, a.BoxLines[k], a.Font.Name, FontStyle.Regular, a.Font.Size * Hundredths, boxBrush, bx + Atom.BoxPad * Hundredths, by + (Atom.BoxPad + k * lh + a.Font.Size) * Hundredths);
                    continue;
                }

                if (a.Kind == AtomKind.Picture)
                {
                    if (a.Picture?.Drawing is { } shapes)
                        DrawingRenderer.Draw(g, shapes, new RectangleF((float)x, (float)(baseline - a.PictureHeight * Hundredths), (float)(a.Width * Hundredths), (float)(a.PictureHeight * Hundredths)));
                    else if (a.Picture is not null && Picture(a.Picture) is { } img)
                        g.DrawImage(img, new RectangleF((float)x, (float)(baseline - a.PictureHeight * Hundredths), (float)(a.Width * Hundredths), (float)(a.PictureHeight * Hundredths)));
                    continue;
                }

                var style = (a.Font.Bold ? FontStyle.Bold : FontStyle.Regular) | (a.Font.Italic ? FontStyle.Italic : FontStyle.Regular);
                var color = a.State.Has(Attr.Redline) ? Color.FromArgb(0xC0, 0, 0) : a.State.Color != 0 ? Color.FromArgb(a.State.Color | unchecked((int)0xFF000000)) : Color.Black;
                if (a.Equation is { } equation) EquationPainter.Draw(g, equation, x, baseline, Hundredths, color);
                if (a.Field is { } field) FormFieldPainter.Draw(g, field, x, baseline, Hundredths, color, formFields || repeated);
                using var brush = new SolidBrush(color);
                if (a.Kind == AtomKind.Word)
                {
                    ExactText.Draw(g, a.Text, a.Font.Name, style, a.Font.Size * Hundredths, brush, x, baseline);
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

    private static Majorsilence.Forms.Drawing.Image? Picture(PictureData pic)
    {
        try { return Majorsilence.Forms.Drawing.Image.FromStream(new MemoryStream(pic.Bytes)); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or NotSupportedException or IOException) { return null; }
    }

    private static void DrawFootnotes(Graphics g, WpDocument doc, PageLayout page, Dictionary<(string, int, FontStyle), Font> fonts)
    {
        if (page.FootnoteLines.Count == 0) return;
        var key = ("Times New Roman", (int)(DocumentLayout.NoteFont.Size * 4), FontStyle.Regular);
        if (!fonts.TryGetValue(key, out var font))
            fonts[key] = font = ExactText.FontFor(g, "Times New Roman", DocumentLayout.NoteFont.Size * Hundredths);
        using var brush = new SolidBrush(Color.Black);
        using var pen = new Pen(Color.Black, 1);
        var (rule, baselines) = FootnotePlacement.Place(page, doc.Page);
        var x = (float)(doc.Page.Left * 72 * Hundredths);
        g.DrawLine(pen, x, (float)(rule * Hundredths), x + (float)(144 * Hundredths), (float)(rule * Hundredths));
        for (var i = 0; i < baselines.Count; i++) g.DrawRun(page.FootnoteLines[i], font, brush, x, (float)(baselines[i] * Hundredths));
    }

    private static void DrawHeaderFooters(Graphics g, WpDocument doc, Dictionary<(string, int, FontStyle), Font> fonts, int pageNumber)
    {
        var key = ("Times New Roman", (int)(HeaderFooterPlacement.FontSize * 4), FontStyle.Regular);
        if (!fonts.TryGetValue(key, out var font))
            fonts[key] = font = ExactText.FontFor(g, "Times New Roman", HeaderFooterPlacement.FontSize * Hundredths);
        using var brush = new SolidBrush(Color.Black);
        double Width(string t) => g.MeasureRunWidth(t, font) / Hundredths;
        foreach (var (hf, isHeader) in new[] { (doc.Page.HeaderFor(pageNumber), true), (doc.Page.FooterFor(pageNumber), false) })
        {
            if (hf is null) continue;
            foreach (var l in HeaderFooterPlacement.Place(hf, isHeader, doc.Page, pageNumber, Width))
                g.DrawRun(l.Text, font, brush, (float)(l.X * Hundredths), (float)(l.Baseline * Hundredths));
        }
    }
}
