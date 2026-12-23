using System.Globalization;
using System.Xml.Linq;

namespace Majorsilence.WP.Document.Formats;

/// <summary>Equations as Word keeps them (Office Math) and as OpenDocument and EPUB do (MathML), written and read.</summary>
internal static class EquationXml
{
    public static readonly XNamespace M = "http://schemas.openxmlformats.org/officeDocument/2006/math";
    public static readonly XNamespace Ml = "http://www.w3.org/1998/Math/MathML";

    private const string Nothing = "\u200b";   // Word shows a dotted box for a part that is empty
    private static readonly (char Character, double Width)[] SpaceCharacters = [('\u2009', 0.167), ('\u205f', 0.222), ('\u00a0', 0.25), ('\u2005', 0.25), (' ', 0.25), ('\u2004', 0.278), ('\u2002', 0.5), ('\u2003', 1)];

    private static readonly Dictionary<string, (string Office, string MathMl)> AccentCharacters = new(StringComparer.Ordinal)
    {
        ["hat"] = ("\u0302", "^"), ["bar"] = ("\u0304", "\u00af"), ["vec"] = ("\u20d7", "\u2192"), ["dot"] = ("\u0307", "\u02d9"), ["ddot"] = ("\u0308", "\u00a8"), ["tilde"] = ("\u0303", "~"),
    };

    // ---- Office Math: writing ------------------------------------------------------------------------------------------

    /// <summary>Writes an equation as an m:oMath element; the run properties go on each of its runs.</summary>
    public static XElement ToOffice(EquationNode node, XElement runProperties) => new(M + "oMath", Office(node, runProperties));

    private static IEnumerable<XElement> Office(EquationNode node, XElement rPr)
    {
        XElement Run(string text, string? style) => new(M + "r", style is null ? null : new XElement(M + "rPr", style == "nor" ? new XElement(M + "nor") : new XElement(M + "sty", Val(style))),
            new XElement(rPr), new XElement(M + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), DocxFormat.Clean(text)));
        XElement Part(string name, params IEnumerable<EquationNode> parts)
        {
            var content = parts.SelectMany(p => Office(p, rPr)).ToList();
            return new XElement(M + name, content.Count > 0 ? content : [Run(Nothing, null)]);
        }

        switch (node)
        {
            case EquationRow row:
                for (var i = 0; i < row.Items.Count; i++)
                {
                    if (Operator(row.Items[i]) is null) { foreach (var x in Office(row.Items[i], rPr)) yield return x; continue; }
                    // What a sum or integral is of belongs to it: all up to the next relation.
                    var end = i + 1;
                    while (end < row.Items.Count && row.Items[end] is not EquationSymbol { Class: SymbolClass.Relation or SymbolClass.Punctuation }) end++;
                    yield return Nary(row.Items[i], new EquationRow([.. row.Items.Skip(i + 1).Take(end - i - 1)]));
                    i = end - 1;
                }

                break;
            case var large when Operator(large) is not null: yield return Nary(large, new EquationRow([])); break;
            case EquationSymbol { Text.Length: 0 }: break;
            case EquationSymbol s:
                yield return Run(s.Text, s.Style == SymbolStyle.Bold ? "b" : s.Style == SymbolStyle.Italic ? null : s.Class == SymbolClass.Ordinary && s.Text.Any(char.IsWhiteSpace) ? "nor" : s.Text.Any(char.IsLetter) ? "p" : null);
                break;
            case EquationSpace { Width: > 0 } space: yield return Run(SpaceText(space.Width), null); break;
            case EquationFraction f:
                yield return new XElement(M + "f", f.Line ? null : new XElement(M + "fPr", new XElement(M + "type", Val("noBar"))), Part("num", f.Top), Part("den", f.Bottom));
                break;
            case EquationRoot r:
                yield return new XElement(M + "rad", r.Index is null ? new XElement(M + "radPr", new XElement(M + "degHide", Val("1"))) : null,
                    r.Index is null ? new XElement(M + "deg") : Part("deg", r.Index), Part("e", r.Body));
                break;
            case EquationScripts { Base: EquationSymbol { Class: SymbolClass.LimitFunction } name } s:
            {
                var body = Run(name.Text, "p");
                if (s.Lower is not null) body = new XElement(M + "limLow", new XElement(M + "e", body), Part("lim", s.Lower));
                if (s.Upper is not null) body = new XElement(M + "limUpp", new XElement(M + "e", body), Part("lim", s.Upper));
                yield return body;
                break;
            }
            case EquationScripts s:
                yield return new XElement(M + (s.Lower is null ? "sSup" : s.Upper is null ? "sSub" : "sSubSup"), Part("e", s.Base), s.Lower is null ? null : Part("sub", s.Lower), s.Upper is null ? null : Part("sup", s.Upper));
                break;
            case EquationFence f:
                yield return new XElement(M + "d", new XElement(M + "dPr", new XElement(M + "begChr", Val(f.Left)), new XElement(M + "endChr", Val(f.Right))), Part("e", f.Body));
                break;
            case EquationMatrix m:
            {
                var columns = m.Rows.Max(r => r.Count);
                yield return new XElement(M + "m",
                    new XElement(M + "mPr", new XElement(M + "mcs", Enumerable.Range(0, columns).Select(c => new XElement(M + "mc", new XElement(M + "mcPr", new XElement(M + "count", Val("1")),
                        new XElement(M + "mcJc", Val(m.Alignment == MatrixAlignment.Center ? "center" : m.Alignment == MatrixAlignment.Left || c % 2 == 1 ? "left" : "right"))))))),
                    m.Rows.Select(r => new XElement(M + "mr", Enumerable.Range(0, columns).Select(c => Part("e", c < r.Count ? r[c] : new EquationRow([]))))));
                break;
            }
            case EquationAccent { Name: "overline" or "underline" } a:
                yield return new XElement(M + "bar", new XElement(M + "barPr", new XElement(M + "pos", Val(a.Name == "overline" ? "top" : "bot"))), Part("e", a.Body));
                break;
            case EquationAccent a:
                yield return new XElement(M + "acc", new XElement(M + "accPr", new XElement(M + "chr", Val(AccentCharacters[a.Name].Office))), Part("e", a.Body));
                break;
        }

        XElement Nary(EquationNode large, EquationNode body)
        {
            var symbol = Operator(large)!;
            var (lower, upper) = large is EquationScripts s ? (s.Lower, s.Upper) : (null, null);
            return new XElement(M + "nary",
                new XElement(M + "naryPr", new XElement(M + "chr", Val(symbol.Text)), new XElement(M + "limLoc", Val(symbol.Class == SymbolClass.Integral ? "subSup" : "undOvr")),
                    lower is null ? new XElement(M + "subHide", Val("1")) : null, upper is null ? new XElement(M + "supHide", Val("1")) : null),
                lower is null ? new XElement(M + "sub") : Part("sub", lower), upper is null ? new XElement(M + "sup") : Part("sup", upper), Part("e", body));
        }
    }

    private static XAttribute Val(string value) => new(M + "val", value);

    private static EquationSymbol? Operator(EquationNode node)
        => (node is EquationScripts s ? s.Base : node) as EquationSymbol is { Class: SymbolClass.Large or SymbolClass.Integral } large ? large : null;

    private static string SpaceText(double width) => width > 1.5 ? "\u2003\u2003" : SpaceCharacters.MinBy(x => Math.Abs(x.Width - width)).Character.ToString();

    // ---- Office Math: reading ------------------------------------------------------------------------------------------

    /// <summary>Reads an m:oMath element, from this program or another.</summary>
    public static EquationNode FromOffice(XElement math) => Join(FromOffice(math.Elements(), 0));

    private static EquationNode Join(List<EquationNode> items) => items.Count == 1 ? items[0] : new EquationRow(items);

    private static List<EquationNode> FromOffice(IEnumerable<XElement> elements, int depth)
    {
        var result = new List<EquationNode>();
        if (depth > Equation.MaxDepth) return [new EquationSymbol(string.Concat(elements.Select(e => e.Value)))];
        foreach (var e in elements)
        {
            List<EquationNode> Items(string name) => FromOffice(e.Element(M + name)?.Elements() ?? [], depth + 1);
            EquationNode Part(string name) => Join(Items(name));
            string? Property(string name) => e.Element(M + (e.Name.LocalName + "Pr"))?.Element(M + name) is { } p ? p.Attribute(M + "val")?.Value ?? "1" : null;
            bool On(string name) => Property(name) is not (null or "0" or "off" or "false");
            if (e.Name.Namespace != M) continue;
            switch (e.Name.LocalName)
            {
                case "r":
                {
                    var text = string.Concat(e.Elements(M + "t").Select(t => t.Value)).Replace(Nothing, "", StringComparison.Ordinal);
                    var style = Property("sty");
                    if (On("nor")) { if (text.Length > 0) result.Add(new EquationSymbol(text)); }
                    else result.AddRange(FromText(text, style switch { "p" => SymbolStyle.Upright, "b" or "bi" => SymbolStyle.Bold, _ => null }));
                    break;
                }
                case "f": result.Add(new EquationFraction(Part("num"), Part("den"), Property("type") != "noBar")); break;
                case "rad": result.Add(new EquationRoot(Part("e"), !On("degHide") && Items("deg") is { Count: > 0 } index ? Join(index) : null)); break;
                case "sSup": result.Add(new EquationScripts(Part("e"), null, Part("sup"))); break;
                case "sSub": result.Add(new EquationScripts(Part("e"), Part("sub"), null)); break;
                case "sSubSup": result.Add(new EquationScripts(Part("e"), Part("sub"), Part("sup"))); break;
                case "sPre":
                    result.Add(new EquationScripts(new EquationRow([]), Part("sub"), Part("sup")));
                    result.AddRange(Items("e"));
                    break;
                case "limLow": { var body = Part("e"); result.Add(body is EquationScripts { Lower: null } s ? s with { Lower = Part("lim") } : new EquationScripts(body, Part("lim"), null)); break; }
                case "limUpp": { var body = Part("e"); result.Add(body is EquationScripts { Upper: null } u ? u with { Upper = Part("lim") } : new EquationScripts(body, null, Part("lim"))); break; }
                case "nary":
                {
                    EquationNode sign = Equation.Symbol(Property("chr") is { Length: > 0 } chr ? chr : "\u222b");
                    var lower = On("subHide") ? null : Part("sub");
                    var upper = On("supHide") ? null : Part("sup");
                    result.Add(lower is null && upper is null ? sign : new EquationScripts(sign, lower, upper));
                    result.AddRange(Items("e"));
                    break;
                }
                case "d":
                {
                    var body = new List<EquationNode>();
                    foreach (var part in e.Elements(M + "e"))
                    {
                        if (body.Count > 0) body.Add(Equation.Symbol(Property("sepChr") ?? "|"));
                        body.AddRange(FromOffice(part.Elements(), depth + 1));
                    }

                    string Side(string name, string usual) => e.Element(M + "dPr")?.Element(M + name) is { } side ? side.Attribute(M + "val")?.Value ?? "" : usual;
                    var (left, right) = (Side("begChr", "("), Side("endChr", ")"));
                    // Cases: only a brace at the left, around lines that start at the left.
                    if (body is [EquationMatrix { Alignment: MatrixAlignment.Center or MatrixAlignment.Relations } lines] && left == "{" && right == "") body = [lines with { Alignment = MatrixAlignment.Left }];
                    result.Add(new EquationFence(left, Join(body), right));
                    break;
                }
                case "m":
                {
                    var sides = e.Descendants(M + "mcJc").Select(j => j.Attribute(M + "val")?.Value).ToList();
                    var rows = e.Elements(M + "mr").Select(r => (IReadOnlyList<EquationNode>)[.. r.Elements(M + "e").Select(c => Join(FromOffice(c.Elements(), depth + 1)))]).Where(r => r.Count > 0).ToList();
                    if (rows.Count > 0) result.Add(new EquationMatrix(rows, sides.Count > 0 && sides[0] == "right" ? MatrixAlignment.Relations : MatrixAlignment.Center));
                    break;
                }
                case "eqArr":
                {
                    // Lines, each split where an & lines them up.
                    var rows = new List<IReadOnlyList<EquationNode>>();
                    foreach (var line in e.Elements(M + "e"))
                    {
                        var cells = new List<List<EquationNode>> { new() };
                        foreach (var item in FromOffice(line.Elements(), depth + 1))
                            if (item is EquationSymbol { Text: "&" }) cells.Add([]);
                            else cells[^1].Add(item);
                        rows.Add([.. cells.Select(Join)]);
                    }

                    if (rows.Count > 0) result.Add(new EquationMatrix(rows, MatrixAlignment.Relations));
                    break;
                }
                case "acc":
                {
                    var mark = Property("chr") ?? "\u0302";
                    result.Add(new EquationAccent(Part("e"), AccentCharacters.FirstOrDefault(x => x.Value.Office == mark || x.Value.MathMl == mark).Key ?? "hat"));
                    break;
                }
                case "bar": result.Add(new EquationAccent(Part("e"), Property("pos") == "top" ? "overline" : "underline")); break;
                case "func": result.AddRange([.. Items("fName"), .. Items("e")]); break;
                default:
                    // Boxes and the like: what is in them.
                    if (!e.Name.LocalName.EndsWith("Pr", StringComparison.Ordinal)) result.AddRange(FromOffice(e.Elements(), depth + 1));
                    break;
            }
        }

        return result;
    }

    private static List<EquationNode> FromText(string text, SymbolStyle? style)
    {
        var result = new List<EquationNode>();
        for (var i = 0; i < text.Length;)
        {
            var from = i;
            if (char.IsAsciiDigit(text[i]))
            {
                while (i < text.Length && (char.IsAsciiDigit(text[i]) || (text[i] == '.' && i + 1 < text.Length && char.IsAsciiDigit(text[i + 1])))) i++;
                result.Add(new EquationSymbol(text[from..i], Style: style == SymbolStyle.Bold ? SymbolStyle.Bold : SymbolStyle.Upright));
            }
            else if (style is SymbolStyle.Upright && char.IsLetter(text[i]))
            {
                while (i < text.Length && char.IsLetter(text[i])) i++;
                result.Add(i - from > 1 ? Equation.Symbol(text[from..i]) : Equation.Symbol(text[from..i]) with { Style = SymbolStyle.Upright });
            }
            else if (Array.Find(SpaceCharacters, x => x.Character == text[from]) is { Width: > 0 } space)
            {
                i++;
                if (space.Width == 1 && i < text.Length && text[i] == text[from]) { i++; result.Add(new EquationSpace(2)); }
                else result.Add(new EquationSpace(space.Width));
            }
            else
            {
                i += char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]) ? 2 : 1;
                if (char.IsControl(text[from]) || (i - from == 1 && char.IsSurrogate(text[from]))) continue;
                var symbol = Equation.Symbol(Plain(text[from..i], out var bold));
                result.Add(bold || style == SymbolStyle.Bold ? symbol with { Style = SymbolStyle.Bold } : symbol);
            }
        }

        return result;
    }

    // Word may use the slanted and bold letters Unicode has for mathematics.
    private static string Plain(string c, out bool bold)
    {
        bold = false;
        if (c == "\u210e") return "h";
        if (c.Length != 2) return c;
        var code = char.ConvertToUtf32(c, 0);
        if (code is >= 0x1D400 and < 0x1D49C)
        {
            bold = (code - 0x1D400) / 52 != 1;
            var letter = (code - 0x1D400) % 52;
            return ((char)(letter < 26 ? 'A' + letter : 'a' + letter - 26)).ToString();
        }

        return code is >= 0x1D6FC and <= 0x1D714 ? ((char)('\u03b1' + code - 0x1D6FC)).ToString() : c;
    }

    // ---- MathML --------------------------------------------------------------------------------------------------------

    /// <summary>Writes an equation as a MathML math element that also holds its source.</summary>
    public static XElement ToMathMl(EquationData equation) => new(Ml + "math", equation.Display ? new XAttribute("display", "block") : null,
        new XElement(Ml + "semantics", Single(Equation.Parse(equation.Source).Root), new XElement(Ml + "annotation", new XAttribute("encoding", "application/x-tex"), DocxFormat.Clean(equation.Source))));

    private static XElement Single(EquationNode node)
    {
        var parts = MathMl(node).ToList();
        return parts.Count == 1 ? parts[0] : new XElement(Ml + "mrow", parts);
    }

    private static IEnumerable<XElement> MathMl(EquationNode node)
    {
        static XElement Mo(string text, bool? stretchy = null) => new(Ml + "mo", stretchy is { } s ? new XAttribute("stretchy", s ? "true" : "false") : null, text);
        switch (node)
        {
            case EquationRow row: foreach (var x in row.Items.SelectMany(MathMl)) yield return x; break;
            case EquationSymbol { Text.Length: 0 }: break;
            case EquationSymbol s:
            {
                var text = DocxFormat.Clean(s.Text);
                if (s.Class is not (SymbolClass.Ordinary or SymbolClass.Function or SymbolClass.LimitFunction)) yield return Mo(text, s.Class is SymbolClass.Open or SymbolClass.Close ? false : null);
                else if (text.Length > 0 && char.IsAsciiDigit(text[0])) yield return new XElement(Ml + "mn", s.Style == SymbolStyle.Bold ? new XAttribute("mathvariant", "bold") : null, text);
                else if (text.Any(char.IsWhiteSpace)) yield return new XElement(Ml + "mtext", text);
                else yield return new XElement(Ml + "mi", s.Style == SymbolStyle.Bold ? new XAttribute("mathvariant", "bold") : s.Style == SymbolStyle.Upright && text.Length == 1 && char.IsLetter(text[0]) ? new XAttribute("mathvariant", "normal") : null, text);
                break;
            }
            case EquationSpace space: yield return new XElement(Ml + "mspace", new XAttribute("width", space.Width.ToString("0.###", CultureInfo.InvariantCulture) + "em")); break;
            case EquationFraction f: yield return new XElement(Ml + "mfrac", f.Line ? null : new XAttribute("linethickness", "0"), Single(f.Top), Single(f.Bottom)); break;
            case EquationRoot { Index: null } r: yield return new XElement(Ml + "msqrt", Single(r.Body)); break;
            case EquationRoot r: yield return new XElement(Ml + "mroot", Single(r.Body), Single(r.Index)); break;
            case EquationScripts s:
            {
                var limits = s.Base is EquationSymbol { Class: SymbolClass.Large or SymbolClass.LimitFunction };
                yield return new XElement(Ml + (s.Lower is null ? limits ? "mover" : "msup" : s.Upper is null ? limits ? "munder" : "msub" : limits ? "munderover" : "msubsup"),
                    Single(s.Base), s.Lower is null ? null : Single(s.Lower), s.Upper is null ? null : Single(s.Upper));
                break;
            }
            case EquationFence f:
                yield return new XElement(Ml + "mrow", f.Left.Length > 0 ? Mo(f.Left, true) : null, Single(f.Body), f.Right.Length > 0 ? Mo(f.Right, true) : null);
                break;
            case EquationMatrix m:
                yield return new XElement(Ml + "mtable", m.Alignment == MatrixAlignment.Center ? null : new XAttribute("columnalign", m.Alignment == MatrixAlignment.Left ? "left" : "right left"),
                    m.Rows.Select(r => new XElement(Ml + "mtr", r.Select(c => new XElement(Ml + "mtd", Single(c))))));
                break;
            case EquationAccent { Name: "overline" } a: yield return new XElement(Ml + "mover", Single(a.Body), Mo("\u00af", true)); break;
            case EquationAccent { Name: "underline" } a: yield return new XElement(Ml + "munder", Single(a.Body), Mo("_", true)); break;
            case EquationAccent a: yield return new XElement(Ml + "mover", new XAttribute("accent", "true"), Single(a.Body), Mo(AccentCharacters[a.Name].MathMl, false)); break;
        }
    }

    /// <summary>Reads a MathML math element, from this program or another.</summary>
    public static EquationData FromMathMl(XElement math)
    {
        var display = math.Attribute("display")?.Value == "block";
        var source = math.Descendants().FirstOrDefault(a => a.Name.LocalName == "annotation" && a.Attribute("encoding")?.Value == "application/x-tex")?.Value;
        if (source is not null && Equation.Parse(source).Error is null) return new EquationData(source, display);
        return new EquationData(Equation.ToSource(Join(FromMathMl(math.Elements(), 0))), display);
    }

    private static List<EquationNode> FromMathMl(IEnumerable<XElement> elements, int depth)
    {
        var result = new List<EquationNode>();
        if (depth > Equation.MaxDepth) return [new EquationSymbol(string.Concat(elements.Select(e => e.Value)))];
        foreach (var e in elements)
        {
            var children = e.Elements().ToList();
            List<EquationNode> All() => FromMathMl(children, depth + 1);
            EquationNode Part(int i) => i < children.Count ? Join(FromMathMl([children[i]], depth + 1)) : new EquationRow([]);
            var text = Marks.Tidy(e.Value);
            var name = e.Name.LocalName;
            var bold = e.Attribute("mathvariant")?.Value.StartsWith("bold", StringComparison.Ordinal) == true;
            switch (name)
            {
                case "mi" or "mn" or "mo" when text.Length > 0:
                {
                    var symbol = Equation.Symbol(text);
                    if (e.Attribute("mathvariant")?.Value == "normal") symbol = symbol with { Style = SymbolStyle.Upright };
                    result.Add(bold ? symbol with { Style = SymbolStyle.Bold } : symbol);
                    break;
                }
                case "mtext" or "ms" when e.Value.Length > 0: result.Add(new EquationSymbol(e.Value)); break;
                case "mspace":
                    if (e.Attribute("width")?.Value is { } w && w.EndsWith("em", StringComparison.Ordinal) && double.TryParse(w[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var em) && Math.Abs(em) > 0.05) result.Add(new EquationSpace(em));
                    break;
                case "semantics": if (children.Count > 0) result.AddRange(FromMathMl([children[0]], depth + 1)); break;
                case "annotation" or "annotation-xml" or "mphantom" or "none" or "mprescripts": break;
                case "mfrac": result.Add(new EquationFraction(Part(0), Part(1), e.Attribute("linethickness")?.Value is not ("0" or "0pt" or "0px" or "0em"))); break;
                case "msqrt": result.Add(new EquationRoot(Join(All()), null)); break;
                case "mroot": result.Add(new EquationRoot(Part(0), Part(1))); break;
                case "msub" or "munder" when !IsMark(1, "underline", out _): result.Add(new EquationScripts(Part(0), Part(1), null)); break;
                case "msup" or "mover" when !IsMark(1, "overline", out _): result.Add(new EquationScripts(Part(0), null, Part(1))); break;
                case "munder" or "mover": IsMark(1, name == "munder" ? "underline" : "overline", out var accent); result.Add(new EquationAccent(Part(0), accent)); break;
                case "msubsup" or "munderover": result.Add(new EquationScripts(Part(0), Part(1), Part(2))); break;
                case "mfenced": result.Add(new EquationFence(e.Attribute("open")?.Value ?? "(", Join(All()), e.Attribute("close")?.Value ?? ")")); break;
                case "mtable":
                {
                    var rows = children.Where(r => r.Name.LocalName == "mtr").Select(r => (IReadOnlyList<EquationNode>)[.. r.Elements().Select(c => Join(FromMathMl(c.Elements(), depth + 1)))]).Where(r => r.Count > 0).ToList();
                    if (rows.Count > 0) result.Add(new EquationMatrix(rows, e.Attribute("columnalign")?.Value.StartsWith("right", StringComparison.Ordinal) == true ? MatrixAlignment.Relations : MatrixAlignment.Center));
                    break;
                }
                case "mrow" when children.Count > 2 && Stretches(children[0]) && Stretches(children[^1]):
                    result.Add(new EquationFence(children[0].Value.Trim(), Join(FromMathMl(children.Skip(1).SkipLast(1), depth + 1)), children[^1].Value.Trim()));
                    break;
                default: result.AddRange(All()); break;
            }

            bool IsMark(int i, string line, out string accent)
            {
                accent = "";
                if (name is "msub" or "msup" || children.Count <= i || children[i].Name.LocalName != "mo") return false;
                var mark = children[i].Value.Trim();
                accent = name == "munder" ? mark is "_" or "\u0332" or "\u00af" ? line : ""
                    : mark is "\u00af" or "\u203e" or "\u0305" ? children[i].Attribute("stretchy")?.Value == "false" ? "bar" : line
                    : AccentCharacters.FirstOrDefault(x => x.Value.MathMl == mark || x.Value.Office == mark).Key ?? "";
                return accent.Length > 0;
            }
        }

        return result;

        static bool Stretches(XElement e) => e.Name.LocalName == "mo" && e.Attribute("stretchy")?.Value != "false" && e.Value.Trim() is "(" or ")" or "[" or "]" or "{" or "}" or "|" or "‖" or "⟨" or "⟩" or "⌊" or "⌋" or "⌈" or "⌉";
    }
}
