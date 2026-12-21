using System.Globalization;
using System.Net;
using System.Text;

namespace Majorsilence.WP.Document.Formats;

/// <summary>
/// Writes a stretch of a document as HTML and as Rich Text Format for the clipboard, and reads both back (from this program or
/// another) into codes. Text, character formatting, fonts, sizes, colours, justification and line breaks are carried; tables,
/// pictures and notes are not.
/// </summary>
public static class ClipboardFormats
{
    // ---- state changes --------------------------------------------------------------------------------------------

    /// <summary>The codes that take formatting from one state to another.</summary>
    public static List<Element> Transition(TextState from, TextState to)
    {
        var items = new List<Element>();
        var state = from.Clone();
        DocxFormat.SwitchAttributes(items, state, to.Attributes);
        if (state.FontName != to.FontName) items.Add(new Element(CodeKind.Font, 0, to.FontName));
        if (Math.Abs(state.FontSize - to.FontSize) > 0.001) items.Add(new Element(CodeKind.FontSize, (int)Math.Round(to.FontSize * 100)));
        if (state.Color != to.Color) items.Add(new Element(CodeKind.Color, to.Color));
        if (state.Justification != to.Justification) items.Add(new Element(CodeKind.Justification, (int)to.Justification));
        if (Math.Abs(state.LineSpacing - to.LineSpacing) > 0.001) items.Add(new Element(CodeKind.LineSpacing, (int)Math.Round(to.LineSpacing * 100)));
        return items;
    }

    // Collects text and state as a reader meets them, and writes the codes that tie them together.
    private sealed class Builder(TextState start)
    {
        public readonly List<Element> Items = [];
        private TextState cur = start.Clone();
        private readonly TextState origin = start.Clone();

        public void Text(string text, TextState wanted)
        {
            if (text.Length == 0) return;
            Items.AddRange(Transition(cur, wanted));
            cur = wanted.Clone();
            foreach (var e in Elements(text)) Items.Add(e);
        }

        public void Return(TextState wanted)
        {
            Items.AddRange(Transition(cur, wanted));
            cur = wanted.Clone();
            Items.Add(Element.HRt);
        }

        public void LineBreak() => Items.Add(new Element(CodeKind.SoftReturn));

        public List<Element> Finish()
        {
            Items.AddRange(Transition(cur, origin));
            return Items;
        }

        private static IEnumerable<Element> Elements(string text)
        {
            foreach (var e in WpDocument.ToElements(text)) yield return e;
        }
    }

    // ---- writing --------------------------------------------------------------------------------------------------

    private static List<ExportParagraph> Paragraphs(WpDocument doc, int start, int end)
    {
        var sub = new WpDocument();
        var items = Transition(new TextState(sub.InitialFontName, sub.InitialFontSize), doc.StateAt(start));
        items.AddRange(doc.Slice(start, Math.Max(0, end - start)));
        sub.Load(items);
        return ExportModel.Build(sub);
    }

    /// <summary>Writes part of a document as an HTML fragment.</summary>
    public static string ToHtml(WpDocument doc, int start, int end)
    {
        var sb = new StringBuilder();
        foreach (var p in Paragraphs(doc, start, end))
        {
            var align = p.Justification switch { Justification.Center => "center", Justification.Right => "right", Justification.Full => "justify", _ => "left" };
            sb.Append(CultureInfo.InvariantCulture, $"<p style=\"text-align:{align};line-height:{p.LineSpacing.ToString("0.##", CultureInfo.InvariantCulture)};margin:0\">");
            foreach (var r in p.Runs)
            {
                if (r.Text.Length == 0) continue;
                var s = r.State;
                var css = new StringBuilder($"font-family:'{s.FontName.Replace("'", "", StringComparison.Ordinal)}';font-size:{s.FontSize.ToString("0.##", CultureInfo.InvariantCulture)}pt");
                if (s.Color != 0) css.Append(CultureInfo.InvariantCulture, $";color:#{s.Color & 0xFFFFFF:X6}");
                if (s.Has(Attr.SmallCaps)) css.Append(";font-variant:small-caps");
                var tags = new List<string>();
                if (s.Has(Attr.Bold)) tags.Add("b");
                if (s.Has(Attr.Italic)) tags.Add("i");
                if (s.Has(Attr.Underline) || s.Has(Attr.DoubleUnderline)) tags.Add("u");
                if (s.Has(Attr.Strikeout)) tags.Add("s");
                if (s.Has(Attr.Superscript)) tags.Add("sup");
                else if (s.Has(Attr.Subscript)) tags.Add("sub");
                sb.Append(CultureInfo.InvariantCulture, $"<span style=\"{css}\">");
                foreach (var t in tags) sb.Append('<').Append(t).Append('>');
                sb.Append(WebUtility.HtmlEncode(r.Text).Replace("\t", "&#9;", StringComparison.Ordinal).Replace("\n", "<br>", StringComparison.Ordinal));
                for (var k = tags.Count - 1; k >= 0; k--) sb.Append("</").Append(tags[k]).Append('>');
                sb.Append("</span>");
            }

            sb.Append("</p>");
        }

        return sb.ToString();
    }

    /// <summary>Writes part of a document as Rich Text Format.</summary>
    public static string ToRtf(WpDocument doc, int start, int end)
    {
        var paragraphs = Paragraphs(doc, start, end);
        var fonts = paragraphs.SelectMany(p => p.Runs).Select(r => r.State.FontName).Distinct().ToList();
        if (fonts.Count == 0) fonts.Add(TextState.DefaultFont);
        var colors = paragraphs.SelectMany(p => p.Runs).Select(r => r.State.Color & 0xFFFFFF).Where(c => c != 0).Distinct().ToList();
        var sb = new StringBuilder(@"{\rtf1\ansi\deff0{\fonttbl");
        for (var i = 0; i < fonts.Count; i++) sb.Append(CultureInfo.InvariantCulture, $"{{\\f{i} {Rtf(fonts[i]).Replace(";", "", StringComparison.Ordinal)};}}");
        sb.Append('}');
        if (colors.Count > 0)
        {
            sb.Append(@"{\colortbl;");
            foreach (var c in colors) sb.Append(CultureInfo.InvariantCulture, $"\\red{(c >> 16) & 255}\\green{(c >> 8) & 255}\\blue{c & 255};");
            sb.Append('}');
        }

        sb.Append('\n');
        foreach (var p in paragraphs)
        {
            var align = p.Justification switch { Justification.Center => "\\qc", Justification.Right => "\\qr", Justification.Full => "\\qj", _ => "\\ql" };
            sb.Append(CultureInfo.InvariantCulture, $"\\pard{align}\\sl{(int)Math.Round(240 * p.LineSpacing)}\\slmult1 ");
            foreach (var r in p.Runs)
            {
                if (r.Text.Length == 0) continue;
                var s = r.State;
                sb.Append(CultureInfo.InvariantCulture, $"{{\\f{fonts.IndexOf(s.FontName)}\\fs{(int)Math.Round(s.FontSize * 2)}");
                if (s.Color != 0) sb.Append(CultureInfo.InvariantCulture, $"\\cf{colors.IndexOf(s.Color & 0xFFFFFF) + 1}");
                if (s.Has(Attr.Bold)) sb.Append("\\b");
                if (s.Has(Attr.Italic)) sb.Append("\\i");
                if (s.Has(Attr.DoubleUnderline)) sb.Append("\\uldb");
                else if (s.Has(Attr.Underline)) sb.Append("\\ul");
                if (s.Has(Attr.Strikeout)) sb.Append("\\strike");
                if (s.Has(Attr.SmallCaps)) sb.Append("\\scaps");
                if (s.Has(Attr.Superscript)) sb.Append("\\super");
                else if (s.Has(Attr.Subscript)) sb.Append("\\sub");
                sb.Append(' ').Append(Rtf(r.Text)).Append('}');
            }

            sb.Append("\\par\n");
        }

        return sb.Append('}').ToString();
    }

    private static string Rtf(string text)
    {
        var sb = new StringBuilder();
        foreach (var ch in text)
        {
            if (ch is '\\' or '{' or '}') sb.Append('\\').Append(ch);
            else if (ch == '\t') sb.Append("\\tab ");
            else if (ch == '\n') sb.Append("\\line ");
            else if (ch is < ' ') continue;
            else if (ch > 126) sb.Append(CultureInfo.InvariantCulture, $"\\u{(short)ch}?");
            else sb.Append(ch);
        }

        return sb.ToString();
    }

    // ---- reading HTML ---------------------------------------------------------------------------------------------

    /// <summary>Reads an HTML fragment (or a document, or Windows' clipboard HTML) as codes that continue from <paramref name="from"/> and end in that state.</summary>
    public static List<Element> FromHtml(string html, TextState from)
    {
        var startMark = html.IndexOf("<!--StartFragment-->", StringComparison.OrdinalIgnoreCase);
        var endMark = html.IndexOf("<!--EndFragment-->", StringComparison.OrdinalIgnoreCase);
        if (startMark >= 0 && endMark > startMark) html = html[(startMark + 20)..endMark];
        else if (html.IndexOf("<body", StringComparison.OrdinalIgnoreCase) is var body and >= 0 && html.IndexOf('>', body) is var close and > 0) html = html[(close + 1)..];

        var builder = new Builder(from);
        var stack = new Stack<(string Tag, TextState State, Justification Align)>();
        var state = from.Clone();
        var align = from.Justification;
        var pending = new StringBuilder();
        var skipDepth = 0;
        var atParagraphStart = true;
        var pre = false;

        void FlushText()
        {
            if (pending.Length == 0) return;
            var text = pending.ToString();
            pending.Clear();
            if (skipDepth > 0) return;
            if (!pre)
            {
                text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");
                if (atParagraphStart) text = text.TrimStart();
            }

            if (text.Length == 0) return;
            state.Justification = align;
            builder.Text(text, state);
            atParagraphStart = false;
        }

        void EndParagraph()
        {
            FlushText();
            if (atParagraphStart && (builder.Items.Count == 0 || builder.Items[^1].Kind == CodeKind.HardReturn)) return;
            state.Justification = align;
            builder.Return(state);
            atParagraphStart = true;
        }

        var i = 0;
        while (i < html.Length)
        {
            if (html[i] != '<')
            {
                var next = html.IndexOf('<', i);
                if (next < 0) next = html.Length;
                pending.Append(WebUtility.HtmlDecode(html[i..next]));
                i = next;
                continue;
            }

            if (string.CompareOrdinal(html, i, "<!--", 0, 4) == 0)
            {
                var endComment = html.IndexOf("-->", i + 4, StringComparison.Ordinal);
                i = endComment < 0 ? html.Length : endComment + 3;
                continue;
            }

            var gt = html.IndexOf('>', i);
            if (gt < 0) break;
            var tagText = html[(i + 1)..gt].Trim();
            i = gt + 1;
            if (tagText.Length == 0 || tagText[0] == '!' || tagText[0] == '?') continue;
            var closing = tagText[0] == '/';
            if (closing) tagText = tagText[1..];
            var nameEnd = tagText.IndexOfAny([' ', '\t', '\n', '\r', '/']);
            var name = (nameEnd < 0 ? tagText : tagText[..nameEnd]).ToLowerInvariant();
            var attrs = nameEnd < 0 ? "" : tagText[nameEnd..];
            var block = name is "p" or "div" or "li" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "tr" or "ul" or "ol" or "table" or "pre" or "blockquote";

            if (name is "script" or "style" or "head" or "title")
            {
                FlushText();
                skipDepth += closing ? -1 : 1;
                skipDepth = Math.Max(0, skipDepth);
                continue;
            }

            if (name == "br") { FlushText(); if (skipDepth == 0) { builder.LineBreak(); atParagraphStart = false; } continue; }

            if (!closing)
            {
                if (block) EndParagraph();
                else FlushText();
                stack.Push((name, state.Clone(), align));
                state = state.Clone();
                ApplyTag(name, attrs, state, ref align);
                if (name == "pre") pre = true;
                if (name is "br" or "img" or "hr" or "input" or "meta" or "link" || tagText.EndsWith('/')) { var top = stack.Pop(); state = top.State; align = top.Align; }
            }
            else
            {
                FlushText();
                // Close back to the matching open tag; stray closing tags change nothing.
                if (stack.Any(s => s.Tag == name))
                {
                    while (stack.Count > 0)
                    {
                        var top = stack.Pop();
                        state = top.State;
                        align = top.Align;
                        if (top.Tag == name) break;
                    }
                }

                if (name == "pre") pre = false;
                if (block) EndParagraph();
            }
        }

        FlushText();
        // The last paragraph's own end is not a return: drop the one we added after it.
        if (builder.Items.Count > 0 && builder.Items[^1].Kind == CodeKind.HardReturn && atParagraphStart) builder.Items.RemoveAt(builder.Items.Count - 1);
        return builder.Finish();
    }

    private static void ApplyTag(string name, string attrs, TextState s, ref Justification align)
    {
        void On(int a) => s.Attributes |= 1u << a;
        switch (name)
        {
            case "b" or "strong": On(Attr.Bold); break;
            case "i" or "em" or "cite": On(Attr.Italic); break;
            case "u" or "ins": On(Attr.Underline); break;
            case "s" or "strike" or "del": On(Attr.Strikeout); break;
            case "sup": On(Attr.Superscript); break;
            case "sub": On(Attr.Subscript); break;
            case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                On(Attr.Bold);
                s.FontSize = name switch { "h1" => 24, "h2" => 18, "h3" => 14, "h4" => 12, _ => 11 };
                break;
            case "pre" or "code" or "tt": s.FontName = "Courier New"; break;
            case "center": align = Justification.Center; break;
        }

        var style = Attribute(attrs, "style");
        if (Attribute(attrs, "align") is { } alignAttr) align = Align(alignAttr, align);
        if (style is null) return;
        foreach (var part in style.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = part.IndexOf(':', StringComparison.Ordinal);
            if (colon < 0) continue;
            var key = part[..colon].Trim().ToLowerInvariant();
            var value = part[(colon + 1)..].Trim().ToLowerInvariant();
            switch (key)
            {
                case "font-weight": if (value is "bold" or "bolder" || int.TryParse(value, out var w) && w >= 600) On(Attr.Bold); else if (value is "normal" or "400") s.Attributes &= ~(1u << Attr.Bold); break;
                case "font-style": if (value is "italic" or "oblique") On(Attr.Italic); else if (value == "normal") s.Attributes &= ~(1u << Attr.Italic); break;
                case "text-decoration" or "text-decoration-line":
                    if (value.Contains("underline", StringComparison.Ordinal)) On(Attr.Underline);
                    if (value.Contains("line-through", StringComparison.Ordinal)) On(Attr.Strikeout);
                    if (value == "none") s.Attributes &= ~((1u << Attr.Underline) | (1u << Attr.Strikeout));
                    break;
                case "font-variant": if (value.Contains("small-caps", StringComparison.Ordinal)) On(Attr.SmallCaps); break;
                case "vertical-align": if (value == "super") On(Attr.Superscript); else if (value == "sub") On(Attr.Subscript); break;
                case "font-family":
                    var first = part[(colon + 1)..].Split(',')[0].Trim().Trim('\'', '"');
                    if (first.Length > 0 && !first.Equals("inherit", StringComparison.OrdinalIgnoreCase)) s.FontName = first;
                    break;
                case "font-size":
                    if (value.EndsWith("pt", StringComparison.Ordinal) && double.TryParse(value[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var pt) && pt > 0) s.FontSize = pt;
                    else if (value.EndsWith("px", StringComparison.Ordinal) && double.TryParse(value[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var px) && px > 0) s.FontSize = Math.Round(px * 0.75, 1);
                    break;
                case "color": if (ParseColor(value) is { } rgb) s.Color = rgb; break;
                case "text-align": align = Align(value, align); break;
            }
        }
    }

    private static Justification Align(string value, Justification dflt) => value.Trim().ToLowerInvariant() switch
    {
        "center" => Justification.Center, "right" or "end" => Justification.Right, "justify" => Justification.Full, "left" or "start" => Justification.Left, _ => dflt,
    };

    private static string? Attribute(string attrs, string name)
    {
        var m = System.Text.RegularExpressions.Regex.Match(attrs, name + @"\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return !m.Success ? null : WebUtility.HtmlDecode(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value);
    }

    private static int? ParseColor(string value)
    {
        if (value.StartsWith('#') && value.Length == 7 && int.TryParse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex)) return hex;
        if (value.StartsWith("rgb(", StringComparison.Ordinal) && value.EndsWith(')'))
        {
            var parts = value[4..^1].Split(',');
            if (parts.Length == 3 && parts.All(p => int.TryParse(p.Trim(), out _)))
                return (Math.Clamp(int.Parse(parts[0].Trim(), CultureInfo.InvariantCulture), 0, 255) << 16) | (Math.Clamp(int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture), 0, 255) << 8) | Math.Clamp(int.Parse(parts[2].Trim(), CultureInfo.InvariantCulture), 0, 255);
        }

        return value switch { "red" => 0xFF0000, "green" => 0x008000, "blue" => 0x0000FF, "black" => 0, "white" => 0xFFFFFF, "gray" or "grey" => 0x808080, _ => null };
    }

    // ---- reading RTF ----------------------------------------------------------------------------------------------

    private sealed class RtfFormat
    {
        public bool Bold, Italic, Underline, DoubleUnderline, Strike, SmallCaps, Super, Sub;
        public int Font = -1, Color;
        public double Size;
        public Justification Align;
        public RtfFormat Copy() => (RtfFormat)MemberwiseClone();
    }

    /// <summary>Reads Rich Text Format as codes that continue from <paramref name="from"/> and end in that state; null when the text is not RTF.</summary>
    public static List<Element>? FromRtf(string rtf, TextState from)
    {
        if (!rtf.StartsWith("{\\rtf", StringComparison.Ordinal)) return null;
        var fonts = new Dictionary<int, string>();
        var colors = new List<int>();
        var builder = new Builder(from);
        var stack = new Stack<(RtfFormat Format, bool Skip, int Uc)>();
        var fmt = new RtfFormat { Align = from.Justification };
        var skip = false;
        var uc = 1;
        var unicodeSkip = 0;
        var text = new StringBuilder();
        var inFontTable = false;
        var fontNumber = -1;
        var fontName = new StringBuilder();
        var inColorTable = false;
        int red = 0, green = 0, blue = 0;
        var atStart = true;

        TextState Wanted()
        {
            var s = from.Clone();
            s.Attributes = 0;
            if (fmt.Bold) s.Attributes |= 1u << Attr.Bold;
            if (fmt.Italic) s.Attributes |= 1u << Attr.Italic;
            if (fmt.DoubleUnderline) s.Attributes |= 1u << Attr.DoubleUnderline;
            else if (fmt.Underline) s.Attributes |= 1u << Attr.Underline;
            if (fmt.Strike) s.Attributes |= 1u << Attr.Strikeout;
            if (fmt.SmallCaps) s.Attributes |= 1u << Attr.SmallCaps;
            if (fmt.Super) s.Attributes |= 1u << Attr.Superscript;
            else if (fmt.Sub) s.Attributes |= 1u << Attr.Subscript;
            if (fmt.Font >= 0 && fonts.TryGetValue(fmt.Font, out var f)) s.FontName = f;
            if (fmt.Size > 0) s.FontSize = fmt.Size;
            s.Color = fmt.Color > 0 && fmt.Color < colors.Count ? colors[fmt.Color] : 0;
            s.Justification = fmt.Align;
            return s;
        }

        void Flush()
        {
            if (text.Length == 0) return;
            if (!skip && !inFontTable && !inColorTable) { builder.Text(text.ToString(), Wanted()); atStart = false; }
            text.Clear();
        }

        var i = 0;
        while (i < rtf.Length)
        {
            var c = rtf[i];
            switch (c)
            {
                case '{': Flush(); stack.Push((fmt.Copy(), skip, uc)); i++; break;
                case '}':
                    Flush();
                    if (inFontTable && fontNumber >= 0 && stack.Count <= 2) { fonts[fontNumber] = fontName.ToString().Trim().TrimEnd(';').Trim(); fontNumber = -1; fontName.Clear(); }
                    if (stack.Count > 0) { var top = stack.Pop(); fmt = top.Format; skip = top.Skip; uc = top.Uc; }
                    if (stack.Count <= 1) { inFontTable &= stack.Count > 1; inColorTable &= stack.Count > 1; }
                    i++;
                    break;
                case '\\':
                {
                    i++;
                    if (i >= rtf.Length) break;
                    var n = rtf[i];
                    if (!char.IsAsciiLetter(n))
                    {
                        i++;
                        switch (n)
                        {
                            case '\'':
                                if (i + 2 <= rtf.Length && byte.TryParse(rtf.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
                                {
                                    if (unicodeSkip > 0) unicodeSkip--;
                                    else if (!inFontTable) text.Append(Encoding.Latin1.GetString([b]));
                                    i += 2;
                                }
                                break;
                            case '\\' or '{' or '}': if (unicodeSkip > 0) unicodeSkip--; else text.Append(n); break;
                            case '~': text.Append('\u00A0'); break;
                            case '_': text.Append('-'); break;
                            case '*': skip = true; break;
                        }

                        break;
                    }

                    var start = i;
                    while (i < rtf.Length && char.IsAsciiLetter(rtf[i])) i++;
                    var word = rtf[start..i];
                    int? param = null;
                    var numStart = i;
                    if (i < rtf.Length && (rtf[i] == '-' || char.IsAsciiDigit(rtf[i]))) { i++; while (i < rtf.Length && char.IsAsciiDigit(rtf[i])) i++; if (int.TryParse(rtf.AsSpan(numStart, i - numStart), out var pv)) param = pv; }
                    if (i < rtf.Length && rtf[i] == ' ') i++;
                    switch (word)
                    {
                        case "fonttbl": inFontTable = true; skip = false; break;
                        case "colortbl": inColorTable = true; break;
                        case "stylesheet" or "info" or "pict" or "header" or "footer" or "footnote" or "object" or "generator" or "themedata" or "latentstyles" or "listtable" or "listoverridetable" or "revtbl" or "rsidtbl" or "xmlnstbl": skip = true; break;
                        case "f":
                            if (inFontTable) { fontNumber = param ?? 0; fontName.Clear(); }
                            else { Flush(); fmt.Font = param ?? -1; }
                            break;
                        case "red": red = param ?? 0; break;
                        case "green": green = param ?? 0; break;
                        case "blue": blue = param ?? 0; break;
                        case "uc": uc = param ?? 1; break;
                        case "u":
                            if (!skip && param is { } code)
                            {
                                text.Append((char)(ushort)(short)code);
                                unicodeSkip = uc;
                            }
                            break;
                        case "par": Flush(); if (!skip) { builder.Return(Wanted()); atStart = true; } break;
                        case "line": Flush(); if (!skip) builder.LineBreak(); break;
                        case "tab": if (!skip) text.Append('\t'); break;
                        case "emdash": text.Append('\u2014'); break;
                        case "endash": text.Append('\u2013'); break;
                        case "bullet": text.Append('\u2022'); break;
                        case "lquote": text.Append('\u2018'); break;
                        case "rquote": text.Append('\u2019'); break;
                        case "ldblquote": text.Append('\u201C'); break;
                        case "rdblquote": text.Append('\u201D'); break;
                        case "b": Flush(); fmt.Bold = param != 0; break;
                        case "i": Flush(); fmt.Italic = param != 0; break;
                        case "ul": Flush(); fmt.Underline = param != 0; break;
                        case "uldb": Flush(); fmt.DoubleUnderline = param != 0; break;
                        case "ulnone": Flush(); fmt.Underline = fmt.DoubleUnderline = false; break;
                        case "strike": Flush(); fmt.Strike = param != 0; break;
                        case "scaps": Flush(); fmt.SmallCaps = param != 0; break;
                        case "super": Flush(); fmt.Super = true; fmt.Sub = false; break;
                        case "sub": Flush(); fmt.Sub = true; fmt.Super = false; break;
                        case "nosupersub": Flush(); fmt.Super = fmt.Sub = false; break;
                        case "fs": Flush(); fmt.Size = (param ?? 24) / 2.0; break;
                        case "cf": Flush(); fmt.Color = param ?? 0; break;
                        case "plain": Flush(); fmt.Bold = fmt.Italic = fmt.Underline = fmt.DoubleUnderline = fmt.Strike = fmt.SmallCaps = fmt.Super = fmt.Sub = false; fmt.Size = 0; fmt.Color = 0; break;
                        case "qc": Flush(); fmt.Align = Justification.Center; break;
                        case "qr": Flush(); fmt.Align = Justification.Right; break;
                        case "qj": Flush(); fmt.Align = Justification.Full; break;
                        case "ql": Flush(); fmt.Align = Justification.Left; break;
                    }

                    break;
                }
                case '\r' or '\n': i++; break;
                default:
                    if (unicodeSkip > 0) { unicodeSkip--; i++; break; }
                    if (inFontTable) { if (c == ';') { /* name ends */ } else fontName.Append(c); i++; break; }
                    if (inColorTable) { if (c == ';') { colors.Add((red << 16) | (green << 8) | blue); red = green = blue = 0; } i++; break; }
                    text.Append(c);
                    i++;
                    break;
            }

            // A font table entry ends at its semicolon, wherever it is.
            if (inFontTable && fontNumber >= 0 && i > 0 && i <= rtf.Length && rtf[i - 1] == ';') { fonts[fontNumber] = fontName.ToString().Trim(); fontNumber = -1; fontName.Clear(); }
        }

        Flush();
        _ = atStart;
        if (builder.Items.Count > 0 && builder.Items[^1].Kind == CodeKind.HardReturn) builder.Items.RemoveAt(builder.Items.Count - 1);
        return builder.Finish();
    }
}
