using System.Globalization;
using Majorsilence.WP.Document;

namespace Majorsilence.WP.Layout;

/// <summary>
/// Writes a table of contents or of authorities into the document as ordinary text between two marks, so it can be written again
/// after the text changed.
/// </summary>
public static class GeneratedTables
{
    /// <summary>The table of contents.</summary>
    public const int Contents = 0;

    /// <summary>The table of authorities.</summary>
    public const int Authorities = 1;

    /// <summary>
    /// Writes a table in place of the one there is, or else at the start of the paragraph at an index. Returns the number of entries;
    /// with none, the document is not changed.
    /// </summary>
    public static int Generate(WpDocument doc, DocumentLayout layout, int table, int index)
    {
        if (Lines(doc, layout, table).Count == 0) return 0;
        var at = Marks.Table(doc, table)?.Start ?? StartOfLine(doc, index);
        var count = 0;
        doc.BeginGroup(table == Contents ? "Table of Contents" : "Table of Authorities");
        try
        {
            // The table takes room itself, which can move what it lists to other pages: write it until its page numbers hold.
            for (var round = 0; round < 8; round++)
            {
                var lines = Lines(doc, layout, table);
                count = lines.Count(l => l.Pages.Length > 0);
                var (start, end) = Marks.Table(doc, table) ?? (at, at);
                var items = Build(doc, table, lines, start, end);
                if (doc.Slice(start, end - start).SequenceEqual(items)) break;
                doc.Replace(start, end - start, items, "Table");
            }
        }
        finally { doc.EndGroup(); }
        return count;
    }

    // The start of the paragraph, or what follows a page break in it.
    private static int StartOfLine(WpDocument doc, int index)
    {
        var start = Math.Min(index, doc.Count);
        while (start > 0 && !doc[start - 1].EndsParagraph && doc[start - 1].Kind != CodeKind.HardPage) start--;
        return start;
    }

    private readonly record struct TableLine(int Level, string Text, string Pages);

    private static int PageOf(DocumentLayout layout, int index) => layout.Locate(index).Page + 1;

    private static List<TableLine> Lines(WpDocument doc, DocumentLayout layout, int table)
    {
        if (table == Contents)
            return [.. Marks.Contents(doc).Select(e => new TableLine(e.Level, e.Text, PageOf(layout, e.Index).ToString(CultureInfo.InvariantCulture)))];

        var lines = new List<TableLine>();
        foreach (var category in Marks.Authorities(doc).GroupBy(a => Math.Clamp(a.Mark.Category, 1, Marks.Categories.Count)).OrderBy(g => g.Key))
        {
            lines.Add(new TableLine(0, Marks.Categories[category.Key - 1], ""));
            foreach (var authority in category.GroupBy(a => Marks.Tidy(a.Mark.Text)).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
                lines.Add(new TableLine(1, authority.Key, string.Join(", ", authority.Select(a => PageOf(layout, a.Index)).Distinct().Order())));
        }

        return lines;
    }

    private static Element[] Build(WpDocument doc, int table, List<TableLine> lines, int start, int end)
    {
        var items = new List<Element> { new(CodeKind.Mark, 0, new MarkData(MarkKind.TableStart, Category: table)) };
        // The table is plain text whatever is around it, and what follows it looks as it did.
        var before = doc.StateAt(start);
        var after = doc.StateAt(end);
        var plain = new TextState(doc.InitialFontName, doc.InitialFontSize);
        if (doc.Page.PleadingLines > 0)
        {
            // Stay beside the numbers: spaced as the text after the table, whose spacing code may come after this place.
            var text = end;
            while (text < doc.Count && !doc[text].IsChar) text++;
            plain.LineSpacing = doc.StateAt(text).LineSpacing;
        }

        Change(items, before, plain);
        void Bold(string text) { items.Add(Element.On(Attr.Bold)); items.AddRange(WpDocument.ToElements(text)); items.Add(Element.Off(Attr.Bold)); }
        items.Add(new Element(CodeKind.Center));
        Bold(table == Contents ? "Table of Contents" : "Table of Authorities");
        items.Add(Element.HRt);
        items.Add(Element.HRt);
        foreach (var line in lines)
        {
            if (line.Level == 0)
            {
                if (items[^2].Kind != CodeKind.HardReturn) items.Add(Element.HRt);
                Bold(line.Text);
                items.Add(Element.HRt);
                continue;
            }

            for (var k = 1; k < line.Level; k++) items.Add(new Element(CodeKind.Indent));
            items.AddRange(WpDocument.ToElements(line.Text));
            items.Add(new Element(CodeKind.FlushRight));
            items.AddRange(WpDocument.ToElements(line.Pages));
            items.Add(Element.HRt);
        }

        items.Add(Element.HRt);
        Change(items, plain, end > start ? after : before);
        items.Add(new Element(CodeKind.Mark, 0, new MarkData(MarkKind.TableEnd, Category: table)));
        return [.. items];
    }

    private static void Change(List<Element> items, TextState from, TextState to)
    {
        for (var a = 0; a <= Attr.Redact; a++)
            if (from.Has(a) != to.Has(a)) items.Add(to.Has(a) ? Element.On(a) : Element.Off(a));
        if (from.FontName != to.FontName) items.Add(new Element(CodeKind.Font, 0, to.FontName));
        if (Math.Abs(from.FontSize - to.FontSize) > 0.001) items.Add(new Element(CodeKind.FontSize, (int)Math.Round(to.FontSize * 100)));
        if (from.Color != to.Color) items.Add(new Element(CodeKind.Color, to.Color));
        if (from.Justification != to.Justification) items.Add(new Element(CodeKind.Justification, (int)to.Justification));
        if (Math.Abs(from.LineSpacing - to.LineSpacing) > 0.001) items.Add(new Element(CodeKind.LineSpacing, (int)Math.Round(to.LineSpacing * 100)));
    }
}
