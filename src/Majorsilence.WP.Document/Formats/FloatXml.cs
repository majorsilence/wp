using System.Globalization;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Where floating pictures and text boxes sit, as the office formats say it.</summary>
internal static class FloatXml
{
    private static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace Style = "urn:oasis:names:tc:opendocument:xmlns:style:1.0";
    private const double Emu = 12700;

    /// <summary>Gets where the left edge of a floating object is, in points from the left of its column, or null when its alignment says it.</summary>
    private static double? Across(IFloating item, double itemWidth, int side, ExportParagraph p, PageSetup page)
    {
        if (item.FloatOffset == 0) return null;
        var width = 72 * (p.ColumnSettings?.Widths[0] ?? (page.TextWidth - Math.Clamp(page.ColumnGap, 0, 2) * (p.Columns - 1)) / Math.Max(1, p.Columns));
        var x = (side == 1 ? 0 : side == 3 ? width - itemWidth : (width - itemWidth) / 2) + item.FloatOffset;
        return Math.Clamp(x, 0, Math.Max(0, width - itemWidth));
    }

    /// <summary>Turns Word's drawing of a picture or text box in the line into one that floats.</summary>
    public static void Anchor(XElement run, IFloating item, double width, int side, ExportParagraph p, PageSetup page)
    {
        if (run.Descendants(Wp + "inline").FirstOrDefault() is not { } inline) return;
        static string Units(double points) => ((long)Math.Round(points * Emu)).ToString(CultureInfo.InvariantCulture);
        var x = Across(item, width, side, p, page);
        var anchor = new XElement(Wp + "anchor", new XAttribute("distT", 0), new XAttribute("distB", 0), new XAttribute("distL", Units(9)), new XAttribute("distR", Units(9)),
            new XAttribute("simplePos", 0), new XAttribute("relativeHeight", 1), new XAttribute("behindDoc", 0), new XAttribute("locked", 0), new XAttribute("layoutInCell", 1), new XAttribute("allowOverlap", 1),
            new XElement(Wp + "simplePos", new XAttribute("x", 0), new XAttribute("y", 0)),
            new XElement(Wp + "positionH", new XAttribute("relativeFrom", p.Columns > 1 ? "column" : "margin"),   // LibreOffice adds the paragraph's indent to a column
                x is { } at ? new XElement(Wp + "posOffset", Units(at)) : new XElement(Wp + "align", side == 1 ? "left" : side == 3 ? "right" : "center")),
            new XElement(Wp + "positionV", new XAttribute("relativeFrom", item.PageTop is null ? "paragraph" : "margin"), new XElement(Wp + "posOffset", Units(item.PageTop ?? item.FloatDrop))),
            inline.Element(Wp + "extent"),
            new XElement(Wp + "wrapSquare", new XAttribute("wrapText", "largest")),
            inline.Elements().Where(e => e.Name != Wp + "extent"));
        inline.ReplaceWith(anchor);
    }

    /// <summary>Gets where Word's drawing says that something of a height (in points) sits: beside the text when it is anchored.</summary>
    public static FloatPlace FromWord(XElement run, double height, PageSetup page)
    {
        if (run.Descendants(Wp + "anchor").FirstOrDefault() is not { } anchor || anchor.Element(Wp + "wrapTopAndBottom") is not null) return default;
        static double? Offset(XElement? e) => double.TryParse(e?.Element(Wp + "posOffset")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var units) ? units / Emu : null;
        var (h, v) = (anchor.Element(Wp + "positionH"), anchor.Element(Wp + "positionV"));
        var side = h?.Element(Wp + "align")?.Value switch { "center" => 2, "right" or "outside" => 3, _ => 1 };
        var x = Offset(h) is { } across ? across + h?.Attribute("relativeFrom")?.Value switch
        {
            "page" or "leftMargin" or "insideMargin" => -page.Left * 72,
            "rightMargin" or "outsideMargin" => page.TextWidth * 72,
            _ => 0,
        } : 0;
        var y = Offset(v) ?? 0;
        var align = v?.Element(Wp + "align")?.Value switch { "center" => 0.5, "bottom" or "outside" => 1, _ => 0.0 };
        var (area, start) = v?.Attribute("relativeFrom")?.Value switch
        {
            "margin" => (page.TextHeight, 0.0),
            "page" => (page.Height, -page.Top),
            "topMargin" or "insideMargin" => (page.Top, -page.Top),
            "bottomMargin" or "outsideMargin" => (page.Bottom, page.TextHeight),
            _ => (0.0, double.NaN),
        };
        return Placed(side, height, x, y, align, area, start);
    }

    // Start is where the area the object is placed in begins, in inches below the top margin; not a number for its paragraph.
    private static FloatPlace Placed(int side, double height, double x, double y, double align, double area, double start) => new(
        side,
        Math.Abs(x) < 0.01 ? 0 : Math.Round(x, 2),
        double.IsNaN(start) ? Math.Round(Math.Max(0, y), 2) : 0,
        double.IsNaN(start) ? null : Math.Round(start * 72 + y + align * (area * 72 - height), 2));

    /// <summary>Gets the graphic style that places something in OpenDocument, and the attributes of its frame.</summary>
    public static (string Properties, string Frame) ToOpenDocument(IFloating item, double width, int side, ExportParagraph p, PageSetup page)
    {
        static string In(double points) => (points / 72).ToString("0.####", CultureInfo.InvariantCulture) + "in";
        var x = Across(item, width, side, p, page);
        return ($"<style:graphic-properties style:wrap=\"biggest\" style:number-wrapped-paragraphs=\"no-limit\" style:run-through=\"foreground\" fo:margin-left=\"{(x is null && side == 1 ? "0in" : "0.125in")}\" fo:margin-right=\"{(x is null && side == 3 ? "0in" : "0.125in")}\" fo:margin-top=\"0in\" fo:margin-bottom=\"0in\" style:horizontal-pos=\"{(x is not null ? "from-left" : side == 1 ? "left" : side == 3 ? "right" : "center")}\" style:horizontal-rel=\"{(p.Columns > 1 ? "paragraph" : "page-content")}\" style:vertical-pos=\"from-top\" style:vertical-rel=\"{(item.PageTop is null ? "paragraph" : "page-content")}\"/>",
            $"text:anchor-type=\"paragraph\"{(x is { } at ? $" svg:x=\"{In(at)}\"" : "")} svg:y=\"{In(item.PageTop ?? item.FloatDrop)}\"");
    }

    /// <summary>Gets where an OpenDocument frame sits: beside the text when it is anchored.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="height">The height of what is in it, in points.</param>
    /// <param name="page">The page setup.</param>
    /// <param name="property">Looks up a property of the frame's style.</param>
    /// <param name="points">Gives a length attribute of the frame in points, or 0.</param>
    public static FloatPlace FromOpenDocument(XElement frame, double height, PageSetup page, Func<XName, string?> property, Func<string, double> points)
    {
        var anchor = frame.Attributes().FirstOrDefault(a => a.Name.LocalName == "anchor-type")?.Value;
        if (anchor is not ("paragraph" or "char") || property(Style + "wrap") is null or "none") return default;
        var across = property(Style + "horizontal-pos");
        var side = across switch { "center" => 2, "right" or "outside" => 3, _ => 1 };
        var x = across is not ("from-left" or "from-inside") ? 0 : points("x") + property(Style + "horizontal-rel") switch
        {
            "page" or "page-start-margin" => -page.Left * 72,
            "page-end-margin" => page.TextWidth * 72,
            _ => 0,
        };
        var down = property(Style + "vertical-pos");
        var (area, start) = property(Style + "vertical-rel") switch { "page" => (page.Height, -page.Top), "page-content" => (page.TextHeight, 0.0), _ => (0.0, double.NaN) };
        return Placed(side, height, x, down is "from-top" ? points("y") : 0, down switch { "middle" => 0.5, "bottom" => 1, _ => 0 }, area, start);
    }
}
