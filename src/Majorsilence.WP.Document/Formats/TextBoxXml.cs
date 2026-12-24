using System.Globalization;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Text boxes that text runs beside, as DOCX and ODT hold them.</summary>
internal static class TextBoxXml
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace Wps = "http://schemas.microsoft.com/office/word/2010/wordprocessingShape";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace Mc = "http://schemas.openxmlformats.org/markup-compatibility/2006";
    private static readonly XNamespace Text = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
    private static readonly XNamespace Draw = "urn:oasis:names:tc:opendocument:xmlns:drawing:1.0";

    /// <summary>Makes the run that holds a box, in the line; <see cref="FloatXml.Anchor"/> makes it float.</summary>
    /// <param name="box">The box.</param>
    /// <param name="id">A number no other drawing has.</param>
    /// <param name="fontSize">The size of its text, in points.</param>
    /// <param name="paragraph">Makes the paragraph for a line of the text.</param>
    public static XElement ToWord(TextBoxData box, int id, double fontSize, Func<string, XElement> paragraph)
    {
        var cx = (long)Math.Round(box.Width * 914400);
        var cy = (long)Math.Round(box.EstimateHeight(fontSize) * 12700);
        var shape = new XElement(Wps + "wsp",
            new XElement(Wps + "cNvSpPr", new XAttribute("txBox", 1)),
            new XElement(Wps + "spPr",
                new XElement(A + "xfrm", new XElement(A + "off", new XAttribute("x", 0), new XAttribute("y", 0)), new XElement(A + "ext", new XAttribute("cx", cx), new XAttribute("cy", cy))),
                new XElement(A + "prstGeom", new XAttribute("prst", "rect"), new XElement(A + "avLst")),
                new XElement(A + "noFill"),
                new XElement(A + "ln", new XAttribute("w", 9525), new XElement(A + "solidFill", new XElement(A + "srgbClr", new XAttribute("val", "000000"))))),
            new XElement(Wps + "txbx", new XElement(W + "txbxContent", box.Text.Split('\n').Select(paragraph))),
            new XElement(Wps + "bodyPr", new XAttribute("wrap", "square"), new XAttribute("lIns", 50800), new XAttribute("tIns", 50800), new XAttribute("rIns", 50800), new XAttribute("bIns", 50800),
                new XElement(A + "spAutoFit")));
        // Word knows shapes with text since 2010, and wants them marked so that older programs can pass over them.
        return new XElement(W + "r", new XElement(Mc + "AlternateContent", new XAttribute(XNamespace.Xmlns + "mc", Mc),
            new XElement(Mc + "Choice", new XAttribute(XNamespace.Xmlns + "wps", Wps), new XAttribute("Requires", "wps"),
                new XElement(W + "drawing",
                    new XElement(Wp + "inline", new XAttribute(XNamespace.Xmlns + "wp", Wp), new XAttribute("distT", 0), new XAttribute("distB", 0), new XAttribute("distL", 0), new XAttribute("distR", 0),
                        new XElement(Wp + "extent", new XAttribute("cx", cx), new XAttribute("cy", cy)),
                        new XElement(Wp + "docPr", new XAttribute("id", id), new XAttribute("name", "Text Box " + id.ToString(CultureInfo.InvariantCulture))),
                        new XElement(A + "graphic", new XAttribute(XNamespace.Xmlns + "a", A), new XElement(A + "graphicData", new XAttribute("uri", Wps.NamespaceName), shape)))))));
    }

    /// <summary>Reads the text box a run holds, and the properties of its first text. Returns null when there is none, or it has no text.</summary>
    public static (Element Box, XElement? Font)? FromWord(XElement run, PageSetup page, bool inCell)
    {
        // A box is there twice when the file also has it for programs older than Word 2010.
        var drawing = run.Element(Mc + "AlternateContent")?.Element(Mc + "Choice") ?? run;
        var contents = drawing.Descendants(W + "txbxContent").Where(c => !c.Ancestors(W + "txbxContent").Any()).ToList();
        if (contents.Count == 0) return null;
        static string Line(XElement p) => string.Concat(p.Descendants(W + "r").Elements().Select(e => e.Name == W + "t" ? e.Value : e.Name == W + "tab" ? " " : e.Name == W + "br" ? "\n" : ""));
        var text = string.Join('\n', contents.SelectMany(c => c.Descendants(W + "p")).Select(Line)).Trim('\n', ' ');
        if (text.Length == 0) return null;
        var font = contents.Descendants(W + "r").FirstOrDefault(r => r.Element(W + "t") is not null)?.Element(W + "rPr");
        var extent = drawing.Descendants(Wp + "extent").FirstOrDefault();
        double Points(string name) => double.TryParse(extent?.Attribute(name)?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var units) ? units / 12700 : 0;
        var (width, place) = extent is null ? FromVml(drawing, page) : (Points("cx"), FloatXml.FromWord(drawing, Points("cy"), page));
        return (Make(text, width, inCell ? default : place), font);
    }

    private static Element Make(string text, double width, FloatPlace place)
        => new(CodeKind.TextBox, Math.Max(0, place.Side - 1), new TextBoxData(text, width > 18 ? Math.Round(width / 72, 3) : 2).At(place));

    // Word 2007 and before place a box with a list of settings, as a web page would.
    private static (double Width, FloatPlace Place) FromVml(XElement drawing, PageSetup page)
    {
        var settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var shape = drawing.Descendants(W + "txbxContent").First().Ancestors().FirstOrDefault(e => e.Attribute("style")?.Value.Contains("width", StringComparison.OrdinalIgnoreCase) == true);
        foreach (var setting in shape?.Attribute("style")?.Value.Split(';') ?? [])
            if (setting.Split(':', 2) is [var name, var value]) settings[name.Trim()] = value.Trim();
        double Points(string name)
        {
            if (!settings.TryGetValue(name, out var value)) return 0;
            var unit = value.EndsWith("in", StringComparison.Ordinal) ? 72 : value.EndsWith("pt", StringComparison.Ordinal) ? 1 : 0;
            return unit > 0 && double.TryParse(value[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number * unit : 0;
        }

        if (settings.GetValueOrDefault("position") != "absolute") return (Points("width"), default);
        var across = settings.GetValueOrDefault("mso-position-horizontal");
        var side = across switch { "center" => 2, "right" or "outside" => 3, _ => 1 };
        var offset = across is null or "absolute" ? Points("margin-left") - (settings.GetValueOrDefault("mso-position-horizontal-relative") == "page" ? page.Left * 72 : 0) : 0;
        var down = Points("margin-top");
        return (Points("width"), settings.GetValueOrDefault("mso-position-vertical-relative") switch
        {
            "page" => new FloatPlace(side, offset, 0, down - page.Top * 72),
            "margin" => new FloatPlace(side, offset, 0, down),
            _ => new FloatPlace(side, offset, Math.Max(0, down)),
        });
    }

    /// <summary>Gets whether an OpenDocument element is a box of text: a frame or shape with text and no picture.</summary>
    public static bool IsOpenDocumentBox(XElement e)
        => e.Name.Namespace == Draw && e.Name.LocalName is "frame" or "custom-shape" or "rect"
           && (e.Name.LocalName != "frame" || e.Element(Draw + "text-box") is not null)
           && !e.Descendants(Draw + "image").Any() && e.Descendants(Text + "p").Any(p => p.Value.Trim().Length > 0);

    /// <summary>Reads a box of text.</summary>
    /// <param name="frame">The frame or shape.</param>
    /// <param name="page">The page setup.</param>
    /// <param name="inCell">Whether it is in a table cell, where nothing floats.</param>
    /// <param name="property">Looks up a property of the frame's style.</param>
    /// <param name="points">Gives a length attribute of the frame in points, or 0.</param>
    public static Element FromOpenDocument(XElement frame, PageSetup page, bool inCell, Func<XName, string?> property, Func<string, double> points)
    {
        static string Line(XNode node) => node switch
        {
            XText t => t.Value.Replace("\n", " ", StringComparison.Ordinal),
            XElement e when e.Name == Text + "tab" => " ",
            XElement e when e.Name == Text + "line-break" => "\n",
            XElement e when e.Name == Text + "s" => new string(' ', int.TryParse(e.Attribute(Text + "c")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? Math.Clamp(n, 1, 100) : 1),
            XElement e => string.Concat(e.Nodes().Select(Line)),
            _ => "",
        };
        var text = string.Join('\n', frame.Descendants(Text + "p").Select(Line)).Trim('\n', ' ');
        return Make(text, points("width"), inCell ? default : FloatXml.FromOpenDocument(frame, points("height"), page, property, points));
    }
}
