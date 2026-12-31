using System.Text;

namespace Majorsilence.WP.Document;

/// <summary>A stretch of the document marked for redaction, as element indices.</summary>
/// <param name="Start">The index after the code that starts it.</param>
/// <param name="End">The index of the code that ends it.</param>
/// <param name="Text">What it holds, as plain text.</param>
public sealed record RedactionMark(int Start, int End, string Text);

/// <summary>What a redacted copy leaves out besides the marked text.</summary>
public sealed class RedactionOptions
{
    /// <summary>Gets or sets words and phrases to remove wherever they appear, in any capitals.</summary>
    public IReadOnlyList<string> Words { get; set; } = [];

    /// <summary>Gets or sets whether the text of each mark is also removed everywhere else it appears.</summary>
    public bool EverywhereMarked { get; set; } = true;

    /// <summary>Gets or sets whether only whole words match. Terms of one or two characters always match whole words only.</summary>
    public bool WholeWords { get; set; }

    /// <summary>Gets or sets whether every picture is left out.</summary>
    public bool RemovePictures { get; set; }

    /// <summary>
    /// Gets or sets what turns a picture into a plain bitmap file, which drops comments, thumbnails and drawing text the original
    /// file may hold. A picture is left out when this is not set or returns null.
    /// </summary>
    public Func<PictureData, byte[]?>? Flatten { get; set; }
}

/// <summary>
/// Marks text for redaction and makes redacted copies. A copy is a new document built only from what the editor understands:
/// nothing of the original file's bytes is carried over, since its header packets, unknown codes and undo text can all hold
/// the removed words.
/// </summary>
public static class Redaction
{
    /// <summary>What stands in the place of removed text. Its length is always the same, so it does not give away the length of the text.</summary>
    public const string Block = "\u2588\u2588\u2588\u2588\u2588";

    /// <summary>Gets the marked stretches in order; ones with nothing in them are left out.</summary>
    public static IReadOnlyList<RedactionMark> Marks(WpDocument doc)
    {
        var result = new List<RedactionMark>();
        var start = -1;
        for (var i = 0; i <= doc.Count; i++)
        {
            var ends = i == doc.Count || (doc[i].Kind == CodeKind.AttrOff && doc[i].Value == Attr.Redact);
            if (start < 0 && !ends && doc[i].Kind == CodeKind.AttrOn && doc[i].Value == Attr.Redact) start = i + 1;
            else if (start >= 0 && ends)
            {
                if (HoldsSomething(doc, start, i)) result.Add(new RedactionMark(start, i, doc.GetText(start, i - start)));
                start = -1;
            }
        }

        return result;
    }

    /// <summary>Takes away the codes of one mark, leaving its text.</summary>
    public static void Unmark(WpDocument doc, RedactionMark mark)
    {
        doc.BeginGroup("Remove redaction mark");
        try
        {
            if (mark.End < doc.Count) doc.Delete(mark.End, 1);
            doc.Delete(mark.Start - 1, 1);
        }
        finally { doc.EndGroup(); }
    }

    /// <summary>Gets the words a copy made with these options removes everywhere.</summary>
    public static IReadOnlyList<string> Terms(WpDocument doc, RedactionOptions options)
    {
        var terms = options.Words.AsEnumerable();
        if (options.EverywhereMarked) terms = terms.Concat(Marks(doc).Select(m => m.Text));
        return [.. terms.Select(Tidy).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// Makes the redacted copy. The original is not changed. The copy keeps text, formatting, tables, notes, headers and page
    /// setup; it has the built-in styles only, and codes the editor does not understand are left out.
    /// </summary>
    /// <returns>The copy, and how many places had something removed.</returns>
    public static (WpDocument Document, int Places) Apply(WpDocument doc, RedactionOptions options)
    {
        var terms = Terms(doc, options);
        var places = 0;
        var hidden = new bool[doc.Count];
        foreach (var mark in Marks(doc)) Array.Fill(hidden, true, mark.Start, mark.End - mark.Start);
        var flat = Flatten(doc);
        foreach (var (from, to) in Find(flat, terms, options.WholeWords))
            for (var k = from; k < to; k++) Array.Fill(hidden, true, flat.Map[k].From, flat.Map[k].To - flat.Map[k].From);

        string Clean(string text, bool all)
        {
            if (text.Length == 0) return text;
            if (all) { places++; return Block; }
            var (result, count) = Replace(text, terms, options.WholeWords);
            places += count;
            return result;
        }

        var items = new List<Element>(doc.Count);
        var inBlock = false;
        void PutBlock()
        {
            if (!inBlock) { items.AddRange(WpDocument.ToElements(Block)); places++; }
            inBlock = true;
        }

        for (var i = 0; i < doc.Count; i++)
        {
            var e = doc[i];
            switch (e.Kind)
            {
                case CodeKind.Char or CodeKind.SoftReturn or CodeKind.Picture or CodeKind.Equation or CodeKind.FormField when hidden[i]:
                    PutBlock();
                    continue;
                // Formatting inside removed text stays, so that what follows looks the same; it does not split the block.
                case CodeKind.AttrOn or CodeKind.AttrOff:
                    if (e.Value != Attr.Redact) items.Add(new Element(e.Kind, e.Value));
                    continue;
                case CodeKind.Font:
                    items.Add(new Element(CodeKind.Font, e.Value, e.Data as string ?? (e.Data as RawCode)?.Label ?? TextState.DefaultFont));
                    continue;
                case CodeKind.FontSize or CodeKind.Color or CodeKind.Justification or CodeKind.LineSpacing:
                    items.Add(new Element(e.Kind, e.Value));
                    continue;
                case CodeKind.Unknown:
                    // A table the editor does not lay out: keep its cells apart now that its codes go.
                    if (SeparatesText(e)) { items.Add(Element.Tab); inBlock = false; }
                    continue;
            }

            inBlock = false;
            switch (e.Kind)
            {
                case CodeKind.Footnote:
                    items.Add(new Element(CodeKind.Footnote, e.Value, Clean(e.NoteText, hidden[i])));
                    break;
                case CodeKind.TextBox when e.Data is TextBoxData box:
                    items.Add(new Element(CodeKind.TextBox, e.Value, box with { Text = Clean(box.Text, hidden[i]), Wp6 = null }));
                    break;
                case CodeKind.Picture:
                    if (options.RemovePictures || e.Data is not PictureData picture) break;
                    if (Holds(picture, terms, options.WholeWords)) { PutBlock(); break; }
                    if (options.Flatten?.Invoke(picture) is { } bitmap)
                        items.Add(new Element(CodeKind.Picture, e.Value, new PictureData(bitmap, picture.Width, picture.Height) { FloatOffset = picture.FloatOffset, FloatDrop = picture.FloatDrop, PageTop = picture.PageTop }));
                    break;
                case CodeKind.Equation when e.Data is EquationData equation:
                    if (Holds(equation, terms, options.WholeWords)) PutBlock();
                    else items.Add(new Element(CodeKind.Equation, 0, new EquationData(equation.Source, equation.Display)));
                    break;
                case CodeKind.FormField when e.Data is FormFieldData field:
                    if (Find(Flatten(string.Join('\n', field.Name, field.Value, field.Choices)), terms, options.WholeWords).Any()) PutBlock();
                    else items.Add(new Element(CodeKind.FormField, 0, field with { Wp6 = null, DrawnAs = null }));
                    break;
                case CodeKind.TableStart:
                    items.Add(new Element(CodeKind.TableStart, e.Value, e.TableDef with { Raw = null }));
                    break;
                case CodeKind.Columns:
                    items.Add(new Element(CodeKind.Columns, e.Value, e.Data is ColumnSettings columns ? columns with { Raw = null } : null));
                    break;
                case CodeKind.Margins when e.Data is MarginChange margins:
                    items.Add(new Element(CodeKind.Margins, 0, margins with { Raw = null }));
                    break;
                // Its text is searched like that of the document's own headers, and the code is written afresh.
                case CodeKind.HeaderChange when e.Data is HeaderChange change:
                    items.Add(new Element(CodeKind.HeaderChange, 0, change with { Value = change.Value is { } old ? new HeaderFooter(Clean(old.Text, false), old.Alignment) : null, Raw = null }));
                    break;
                case CodeKind.TabSet when e.Data is TabSettings tabs:
                    items.Add(new Element(CodeKind.TabSet, e.Value, tabs with { Raw = null }));
                    break;
                case CodeKind.Char or CodeKind.HardReturn or CodeKind.SoftReturn or CodeKind.HardPage or CodeKind.ColumnBreak or CodeKind.Cell
                    or CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.Center or CodeKind.FlushRight or CodeKind.BackTab
                    or CodeKind.HorizontalLine or CodeKind.ParaNumber:
                    items.Add(new Element(e.Kind, e.Value));
                    break;
                // Anything else, including a kind of code added later, is left out until it is known to be safe.
            }
        }

        HeaderFooter? CleanHeader(HeaderFooter? hf) => hf is null ? null : new HeaderFooter(Clean(hf.Text, false), hf.Alignment);
        var page = doc.Page.Clone();
        page.Header = CleanHeader(page.Header);
        page.HeaderB = CleanHeader(page.HeaderB);
        page.Footer = CleanHeader(page.Footer);
        page.FooterB = CleanHeader(page.FooterB);
        // The new file has no codes of its own for these, so the writer must write them all.
        var fresh = new PageSetup();
        page.HeaderFooterEdited = true;
        page.Edited = true;
        page.ColumnsRead = fresh.ColumnsRead;
        page.ColumnGapRead = fresh.ColumnGapRead;
        page.TabsRead = fresh.TabsRead;

        var copy = new WpDocument { Page = page, InitialFontName = doc.InitialFontName, InitialFontSize = doc.InitialFontSize };
        copy.Load(items);
        return (copy, places);
    }

    private static bool HoldsSomething(WpDocument doc, int start, int end)
    {
        for (var i = start; i < end; i++)
            if (doc[i].Kind is CodeKind.Char or CodeKind.Picture or CodeKind.Equation or CodeKind.FormField or CodeKind.Footnote or CodeKind.TextBox) return true;
        return false;
    }

    // Codes of tables the editor does not lay out, and tabs of a kind it does not know.
    private static bool SeparatesText(in Element e) => (e.Data as RawCode)?.Label is "Cell" or "Row" or "Row End" or "Tbl Off" or "Tab?";

    private static bool Holds(EquationData equation, IReadOnlyList<string> terms, bool wholeWords)
        => Find(Flatten(equation.Source), terms, wholeWords).Any() || Find(Flatten(Equation.PlainText(Equation.Parse(equation.Source).Root)), terms, wholeWords).Any();

    private static bool Holds(PictureData picture, IReadOnlyList<string> terms, bool wholeWords)
        => picture.Drawing is { } drawing
           && Find(Flatten(string.Join(' ', drawing.Items.OfType<VectorText>().Select(t => t.Text))), terms, wholeWords).Any();

    // ---- searching -----------------------------------------------------------------------------------------------------

    // Text made easy to search: runs of white space are one space, typographic apostrophes and hyphens are plain, and invisible
    // characters are gone. Map gives, for each character, where it came from.
    private sealed record Flat(string Text, List<(int From, int To)> Map);

    private sealed class Flattener
    {
        private readonly StringBuilder text = new();
        private readonly List<(int From, int To)> map = [];

        public void Add(int codePoint, int from, int to)
        {
            if (codePoint is 0xAD or 0x200B or 0x200C or 0x200D or 0x2060 or 0xFEFF) return;
            if (codePoint <= 0xFFFF && char.IsWhiteSpace((char)codePoint)) { Space(from, to); return; }
            var s = codePoint switch
            {
                0x2018 or 0x2019 => "'",
                0x2010 or 0x2011 => "-",
                _ => char.ConvertFromUtf32(codePoint is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? codePoint : 0xFFFD),
            };
            text.Append(s);
            for (var k = 0; k < s.Length; k++) map.Add((from, to));
        }

        public void Space(int from, int to)
        {
            if (text.Length > 0 && text[^1] == ' ') { map[^1] = (map[^1].From, to); return; }
            text.Append(' ');
            map.Add((from, to));
        }

        // Makes the last character cover elements up to here, so that they go with it.
        public void Extend(int to)
        {
            if (map.Count > 0) map[^1] = (map[^1].From, to);
        }

        public Flat Done() => new(text.ToString(), map);
    }

    private static Flat Flatten(string s)
    {
        var f = new Flattener();
        for (var i = 0; i < s.Length;)
        {
            var pair = char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]);
            var n = pair ? 2 : 1;
            f.Add(pair ? char.ConvertToUtf32(s[i], s[i + 1]) : s[i], i, i + n);
            i += n;
        }

        return f.Done();
    }

    private static Flat Flatten(WpDocument doc)
    {
        var f = new Flattener();
        var hyphenated = false;
        for (var i = 0; i < doc.Count; i++)
        {
            var e = doc[i];
            switch (e.Kind)
            {
                case CodeKind.Char:
                    f.Add(e.Value, i, i + 1);
                    break;
                // A word broken at the end of a line is a soft hyphen and a soft return: still one word.
                case CodeKind.SoftReturn when hyphenated:
                    f.Extend(i + 1);
                    break;
                case CodeKind.SoftReturn or CodeKind.HardReturn or CodeKind.HardPage or CodeKind.ColumnBreak or CodeKind.Cell or CodeKind.TableStart
                    or CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.Center or CodeKind.FlushRight or CodeKind.BackTab
                    or CodeKind.HorizontalLine or CodeKind.ParaNumber or CodeKind.TextBox:
                case CodeKind.Unknown when SeparatesText(e):
                    f.Space(i, i + 1);
                    break;
                // Every other code takes no room, so a word with one inside still reads as one word.
                default:
                    if ((e.Data as RawCode)?.Label == "SHyph") hyphenated = true;
                    continue;
            }

            hyphenated = false;
        }

        return f.Done();
    }

    private static string Tidy(string term)
    {
        var text = Flatten(term).Text;
        var start = 0;
        var end = text.Length;
        while (start < end && !char.IsLetterOrDigit(text[start]) && !char.IsSurrogate(text[start])) start++;
        while (end > start && !char.IsLetterOrDigit(text[end - 1]) && !char.IsSurrogate(text[end - 1])) end--;
        return text[start..end];
    }

    private static IEnumerable<(int From, int To)> Find(Flat flat, IReadOnlyList<string> terms, bool wholeWords)
    {
        foreach (var term in terms)
        {
            var whole = wholeWords || term.Length < 3;
            for (var at = flat.Text.IndexOf(term, StringComparison.OrdinalIgnoreCase); at >= 0; at = flat.Text.IndexOf(term, at + 1, StringComparison.OrdinalIgnoreCase))
            {
                var end = at + term.Length;
                if (whole && ((at > 0 && char.IsLetterOrDigit(flat.Text[at - 1])) || (end < flat.Text.Length && char.IsLetterOrDigit(flat.Text[end])))) continue;
                yield return (at, end);
            }
        }
    }

    private static (string Text, int Count) Replace(string text, IReadOnlyList<string> terms, bool wholeWords)
    {
        var flat = Flatten(text);
        var hidden = new bool[text.Length];
        foreach (var (from, to) in Find(flat, terms, wholeWords))
            Array.Fill(hidden, true, flat.Map[from].From, flat.Map[to - 1].To - flat.Map[from].From);
        var sb = new StringBuilder();
        var count = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (!hidden[i]) sb.Append(text[i]);
            else if (i == 0 || !hidden[i - 1]) { sb.Append(Block); count++; }
        }

        return (sb.ToString(), count);
    }
}
