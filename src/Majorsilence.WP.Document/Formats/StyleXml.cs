using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Writes and reads the document's named styles as DOCX and ODT style definitions (paragraph styles whose ids start with "WP_").</summary>
internal static class StyleXml
{
    private const string Prefix = "WP_";
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace StyleNs = "urn:oasis:names:tc:opendocument:xmlns:style:1.0";
    private static readonly XNamespace FoNs = "urn:oasis:names:tc:opendocument:xmlns:xsl-fo-compatible:1.0";

    private static string Id(string name)
    {
        var sb = new StringBuilder(Prefix);
        foreach (var c in name) sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : '_');
        return sb.ToString();
    }

    private static readonly int[] Attrs = [Attr.Bold, Attr.Italic, Attr.Underline, Attr.DoubleUnderline, Attr.Strikeout, Attr.SmallCaps, Attr.Superscript, Attr.Subscript];

    // ---- DOCX ---------------------------------------------------------------------------------------------------------

    public static string DocxPart(IReadOnlyDictionary<string, TextState> styles)
    {
        var root = new XElement(W + "styles", new XAttribute(XNamespace.Xmlns + "w", W.NamespaceName));
        foreach (var (name, s) in styles)
        {
            var rPr = new XElement(W + "rPr");
            if (s.FontName != TextState.DefaultFont) rPr.Add(new XElement(W + "rFonts", new XAttribute(W + "ascii", s.FontName), new XAttribute(W + "hAnsi", s.FontName)));
            if (s.Has(Attr.Bold)) rPr.Add(new XElement(W + "b"));
            if (s.Has(Attr.Italic)) rPr.Add(new XElement(W + "i"));
            if (s.Has(Attr.Strikeout)) rPr.Add(new XElement(W + "strike"));
            if (s.Has(Attr.SmallCaps)) rPr.Add(new XElement(W + "smallCaps"));
            if (s.Color != 0) rPr.Add(new XElement(W + "color", new XAttribute(W + "val", (s.Color & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture))));
            rPr.Add(new XElement(W + "sz", new XAttribute(W + "val", (int)Math.Round(s.FontSize * 2))));
            if (s.Has(Attr.Underline) || s.Has(Attr.DoubleUnderline)) rPr.Add(new XElement(W + "u", new XAttribute(W + "val", s.Has(Attr.DoubleUnderline) ? "double" : "single")));
            if (s.Has(Attr.Superscript)) rPr.Add(new XElement(W + "vertAlign", new XAttribute(W + "val", "superscript")));
            else if (s.Has(Attr.Subscript)) rPr.Add(new XElement(W + "vertAlign", new XAttribute(W + "val", "subscript")));
            var jc = s.Justification switch { Justification.Center => "center", Justification.Right => "right", Justification.Full => "both", _ => "left" };
            var pPr = new XElement(W + "pPr", new XElement(W + "spacing", new XAttribute(W + "line", (int)Math.Round(s.LineSpacing * 240)), new XAttribute(W + "lineRule", "auto")), new XElement(W + "jc", new XAttribute(W + "val", jc)));
            root.Add(new XElement(W + "style", new XAttribute(W + "type", "paragraph"), new XAttribute(W + "customStyle", "1"), new XAttribute(W + "styleId", Id(name)),
                new XElement(W + "name", new XAttribute(W + "val", name)), pPr, rPr));
        }

        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + root;
    }

    public static SortedDictionary<string, TextState>? ReadDocx(XDocument part)
    {
        var result = new SortedDictionary<string, TextState>(StringComparer.OrdinalIgnoreCase);
        foreach (var st in part.Root?.Elements(W + "style") ?? [])
        {
            if (st.Attribute(W + "styleId")?.Value is not { } id || !id.StartsWith(Prefix, StringComparison.Ordinal)) continue;
            var name = st.Element(W + "name")?.Attribute(W + "val")?.Value;
            if (name is null) continue;
            var s = new TextState(TextState.DefaultFont, TextState.DefaultSize);
            var rPr = st.Element(W + "rPr");
            if (rPr?.Element(W + "rFonts")?.Attribute(W + "ascii")?.Value is { } font) s.FontName = font;
            if (rPr?.Element(W + "sz")?.Attribute(W + "val")?.Value is { } sz && double.TryParse(sz, NumberStyles.Float, CultureInfo.InvariantCulture, out var half)) s.FontSize = half / 2;
            if (rPr?.Element(W + "color")?.Attribute(W + "val")?.Value is { Length: 6 } col && int.TryParse(col, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) s.Color = rgb;
            if (rPr?.Element(W + "b") is not null) s.Apply(Element.On(Attr.Bold));
            if (rPr?.Element(W + "i") is not null) s.Apply(Element.On(Attr.Italic));
            if (rPr?.Element(W + "strike") is not null) s.Apply(Element.On(Attr.Strikeout));
            if (rPr?.Element(W + "smallCaps") is not null) s.Apply(Element.On(Attr.SmallCaps));
            if (rPr?.Element(W + "u")?.Attribute(W + "val")?.Value is { } u and not "none") s.Apply(Element.On(u == "double" ? Attr.DoubleUnderline : Attr.Underline));
            var va = rPr?.Element(W + "vertAlign")?.Attribute(W + "val")?.Value;
            if (va == "superscript") s.Apply(Element.On(Attr.Superscript));
            else if (va == "subscript") s.Apply(Element.On(Attr.Subscript));
            var pPr = st.Element(W + "pPr");
            s.Justification = pPr?.Element(W + "jc")?.Attribute(W + "val")?.Value switch { "center" => Justification.Center, "right" => Justification.Right, "both" => Justification.Full, _ => Justification.Left };
            if (pPr?.Element(W + "spacing")?.Attribute(W + "line")?.Value is { } line && double.TryParse(line, NumberStyles.Float, CultureInfo.InvariantCulture, out var l) && l > 0) s.LineSpacing = l / 240;
            result[name] = s;
        }

        return result.Count == 0 ? null : result;
    }

    // ---- ODT ----------------------------------------------------------------------------------------------------------

    public static string OdtStyles(IReadOnlyDictionary<string, TextState> styles, double tabInterval)
    {
        var sb = new StringBuilder("<office:styles>").Append(CultureInfo.InvariantCulture, $"<style:default-style style:family=\"paragraph\"><style:paragraph-properties style:tab-stop-distance=\"{tabInterval:0.####}in\"/></style:default-style>");
        foreach (var (name, s) in styles)
        {
            var align = s.Justification switch { Justification.Center => "center", Justification.Right => "end", Justification.Full => "justify", _ => "start" };
            var text = new StringBuilder($" fo:font-size=\"{s.FontSize.ToString("0.##", CultureInfo.InvariantCulture)}pt\"");
            if (s.FontName != TextState.DefaultFont) text.Append(CultureInfo.InvariantCulture, $" style:font-name=\"{System.Security.SecurityElement.Escape(s.FontName)}\"");
            if (s.Has(Attr.Bold)) text.Append(" fo:font-weight=\"bold\"");
            if (s.Has(Attr.Italic)) text.Append(" fo:font-style=\"italic\"");
            if (s.Has(Attr.Underline) || s.Has(Attr.DoubleUnderline)) text.Append(s.Has(Attr.DoubleUnderline) ? " style:text-underline-style=\"solid\" style:text-underline-type=\"double\"" : " style:text-underline-style=\"solid\" style:text-underline-type=\"single\"");
            if (s.Has(Attr.Strikeout)) text.Append(" style:text-line-through-style=\"solid\"");
            if (s.Has(Attr.SmallCaps)) text.Append(" fo:font-variant=\"small-caps\"");
            if (s.Has(Attr.Superscript)) text.Append(" style:text-position=\"super 58%\"");
            else if (s.Has(Attr.Subscript)) text.Append(" style:text-position=\"sub 58%\"");
            if (s.Color != 0) text.Append(CultureInfo.InvariantCulture, $" fo:color=\"#{s.Color & 0xFFFFFF:X6}\"");
            sb.Append(CultureInfo.InvariantCulture, $"<style:style style:name=\"{Id(name)}\" style:display-name=\"{System.Security.SecurityElement.Escape(name)}\" style:family=\"paragraph\"><style:paragraph-properties fo:text-align=\"{align}\" fo:line-height=\"{(s.LineSpacing * 100).ToString("0.##", CultureInfo.InvariantCulture)}%\"/><style:text-properties{text}/></style:style>");
        }

        return sb.Append("</office:styles>").ToString();
    }

    public static SortedDictionary<string, TextState>? ReadOdt(XDocument stylesDoc)
    {
        var result = new SortedDictionary<string, TextState>(StringComparer.OrdinalIgnoreCase);
        foreach (var st in stylesDoc.Descendants(StyleNs + "style"))
        {
            if (st.Attribute(StyleNs + "name")?.Value is not { } id || !id.StartsWith(Prefix, StringComparison.Ordinal) || st.Attribute(StyleNs + "display-name")?.Value is not { } name) continue;
            var s = new TextState(TextState.DefaultFont, TextState.DefaultSize);
            if (st.Element(StyleNs + "text-properties") is { } tp)
            {
                var size = tp.Attribute(FoNs + "font-size")?.Value;
                if (size is not null && size.EndsWith("pt", StringComparison.Ordinal) && double.TryParse(size[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var pt)) s.FontSize = pt;
                if (tp.Attribute(StyleNs + "font-name")?.Value is { } font) s.FontName = font;
                if (tp.Attribute(FoNs + "font-weight")?.Value == "bold") s.Apply(Element.On(Attr.Bold));
                if (tp.Attribute(FoNs + "font-style")?.Value == "italic") s.Apply(Element.On(Attr.Italic));
                if (tp.Attribute(StyleNs + "text-underline-style")?.Value is not null and not "none") s.Apply(Element.On(tp.Attribute(StyleNs + "text-underline-type")?.Value == "double" ? Attr.DoubleUnderline : Attr.Underline));
                if (tp.Attribute(StyleNs + "text-line-through-style")?.Value is not null and not "none") s.Apply(Element.On(Attr.Strikeout));
                if (tp.Attribute(FoNs + "font-variant")?.Value == "small-caps") s.Apply(Element.On(Attr.SmallCaps));
                var pos = tp.Attribute(StyleNs + "text-position")?.Value;
                if (pos is not null && pos.StartsWith("super", StringComparison.Ordinal)) s.Apply(Element.On(Attr.Superscript));
                else if (pos is not null && pos.StartsWith("sub", StringComparison.Ordinal)) s.Apply(Element.On(Attr.Subscript));
                if (tp.Attribute(FoNs + "color")?.Value is { Length: 7 } col && col[0] == '#' && int.TryParse(col.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) s.Color = rgb;
            }

            if (st.Element(StyleNs + "paragraph-properties") is { } pp)
            {
                s.Justification = pp.Attribute(FoNs + "text-align")?.Value switch { "center" => Justification.Center, "end" or "right" => Justification.Right, "justify" => Justification.Full, _ => Justification.Left };
                var lh = pp.Attribute(FoNs + "line-height")?.Value;
                if (lh is not null && lh.EndsWith('%') && double.TryParse(lh[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var pct) && pct > 0) s.LineSpacing = pct / 100;
            }

            result[name] = s;
        }

        return result.Count == 0 ? null : result;
    }
}
