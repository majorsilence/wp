using System.Globalization;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Where floating pictures sit, as the office formats say it.</summary>
internal static class FloatXml
{
    private static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace Style = "urn:oasis:names:tc:opendocument:xmlns:style:1.0";
    private const double Emu = 12700;

    /// <summary>Gets where the left edge of a picture is, in points from the left of its column, or null when its alignment says it.</summary>
    private static double? Across(PictureData picture, int side, ExportParagraph p, PageSetup page)
    {
        if (picture.FloatOffset == 0) return null;
        var width = 72 * (p.ColumnSettings?.Widths[0] ?? (page.TextWidth - Math.Clamp(page.ColumnGap, 0, 2) * (p.Columns - 1)) / Math.Max(1, p.Columns));
        var x = (side == 1 ? 0 : side == 3 ? width - picture.Width : (width - picture.Width) / 2) + picture.FloatOffset;
        return Math.Clamp(x, 0, Math.Max(0, width - picture.Width));
    }

    /// <summary>Turns Word's drawing of a picture in the line into one that floats.</summary>
    public static void Anchor(XElement run, PictureData picture, int side, ExportParagraph p, PageSetup page)
    {
        if (run.Descendants(Wp + "inline").FirstOrDefault() is not { } inline) return;
        static string Units(double points) => ((long)Math.Round(points * Emu)).ToString(CultureInfo.InvariantCulture);
        var x = Across(picture, side, p, page);
        var anchor = new XElement(Wp + "anchor", new XAttribute("distT", 0), new XAttribute("distB", 0), new XAttribute("distL", Units(9)), new XAttribute("distR", Units(9)),
            new XAttribute("simplePos", 0), new XAttribute("relativeHeight", 1), new XAttribute("behindDoc", 0), new XAttribute("locked", 0), new XAttribute("layoutInCell", 1), new XAttribute("allowOverlap", 1),
            new XElement(Wp + "simplePos", new XAttribute("x", 0), new XAttribute("y", 0)),
            new XElement(Wp + "positionH", new XAttribute("relativeFrom", p.Columns > 1 ? "column" : "margin"),   // LibreOffice adds the paragraph's indent to a column
                x is { } at ? new XElement(Wp + "posOffset", Units(at)) : new XElement(Wp + "align", side == 1 ? "left" : side == 3 ? "right" : "center")),
            new XElement(Wp + "positionV", new XAttribute("relativeFrom", picture.PageTop is null ? "paragraph" : "margin"), new XElement(Wp + "posOffset", Units(picture.PageTop ?? picture.FloatDrop))),
            inline.Element(Wp + "extent"),
            new XElement(Wp + "wrapSquare", new XAttribute("wrapText", "largest")),
            inline.Elements().Where(e => e.Name != Wp + "extent"));
        inline.ReplaceWith(anchor);
    }

    /// <summary>Gets a picture element from Word's drawing of it, floating when it is anchored with text beside it.</summary>
    public static Element FromWord(XElement run, PictureData picture, PageSetup page)
    {
        var inLine = new Element(CodeKind.Picture, 0, picture);
        if (run.Descendants(Wp + "anchor").FirstOrDefault() is not { } anchor || anchor.Element(Wp + "wrapTopAndBottom") is not null) return inLine;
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
        return new Element(CodeKind.Picture, side, Placed(picture, x, y, align, area, start));
    }

    // Start is where the area the picture is placed in begins, in inches below the top margin; not a number for its paragraph.
    private static PictureData Placed(PictureData picture, double x, double y, double align, double area, double start) => picture with
    {
        FloatOffset = Math.Abs(x) < 0.01 ? 0 : Math.Round(x, 2),
        FloatDrop = double.IsNaN(start) ? Math.Round(Math.Max(0, y), 2) : 0,
        PageTop = double.IsNaN(start) ? null : Math.Round(start * 72 + y + align * (area * 72 - picture.Height), 2),
    };

    /// <summary>Gets the graphic style that places a picture in OpenDocument, and the attributes of its frame.</summary>
    public static (string Properties, string Frame) ToOpenDocument(PictureData picture, int side, ExportParagraph p, PageSetup page)
    {
        static string In(double points) => (points / 72).ToString("0.####", CultureInfo.InvariantCulture) + "in";
        var x = Across(picture, side, p, page);
        return ($"<style:graphic-properties style:wrap=\"biggest\" style:number-wrapped-paragraphs=\"no-limit\" style:run-through=\"foreground\" fo:margin-left=\"{(x is null && side == 1 ? "0in" : "0.125in")}\" fo:margin-right=\"{(x is null && side == 3 ? "0in" : "0.125in")}\" fo:margin-top=\"0in\" fo:margin-bottom=\"0in\" style:horizontal-pos=\"{(x is not null ? "from-left" : side == 1 ? "left" : side == 3 ? "right" : "center")}\" style:horizontal-rel=\"{(p.Columns > 1 ? "paragraph" : "page-content")}\" style:vertical-pos=\"from-top\" style:vertical-rel=\"{(picture.PageTop is null ? "paragraph" : "page-content")}\"/>",
            $"text:anchor-type=\"paragraph\"{(x is { } at ? $" svg:x=\"{In(at)}\"" : "")} svg:y=\"{In(picture.PageTop ?? picture.FloatDrop)}\"");
    }

    /// <summary>Gets a picture element from an OpenDocument frame, floating when it is anchored with text beside it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="picture">The picture in it.</param>
    /// <param name="page">The page setup.</param>
    /// <param name="property">Looks up a property of the frame's style.</param>
    /// <param name="points">Gives a length attribute of the frame in points, or 0.</param>
    public static Element FromOpenDocument(XElement frame, PictureData picture, PageSetup page, Func<XName, string?> property, Func<string, double> points)
    {
        var anchor = frame.Attributes().FirstOrDefault(a => a.Name.LocalName == "anchor-type")?.Value;
        if (anchor is not ("paragraph" or "char") || property(Style + "wrap") is null or "none") return new Element(CodeKind.Picture, 0, picture);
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
        return new Element(CodeKind.Picture, side, Placed(picture, x, down is "from-top" ? points("y") : 0, down switch { "middle" => 0.5, "bottom" => 1, _ => 0 }, area, start));
    }
}
