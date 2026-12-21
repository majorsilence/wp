using System.Text;
using Majorsilence.WP.Document.Formats;

namespace Majorsilence.WP.Document;

/// <summary>Fills a letter with the rows of a data file: each <c>{{Field}}</c> is replaced by that row's value, one copy of the letter per row.</summary>
public static class MailMerge
{
    /// <summary>The records of a delimited text file: a header row of field names, then one row per record.</summary>
    public sealed record DataFile(IReadOnlyList<string> Fields, IReadOnlyList<IReadOnlyList<string>> Rows);

    private static readonly char[] Separators = [',', ';', '\t'];

    /// <summary>Reads comma, semicolon or tab separated text (the separator is the commonest of the three on the first line); quotes hold separators and line breaks.</summary>
    public static DataFile? ReadDelimited(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.TrimStart('\uFEFF');
        var firstLine = text.Split('\n')[0];
        var separator = Separators.OrderByDescending(c => firstLine.Count(x => x == c)).First();
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
            }
            else if (c == '"' && cell.Length == 0) quoted = true;
            else if (c == separator) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString());
                cell.Clear();
                if (row.Count > 1 || row[0].Length > 0) rows.Add(row);
                row = [];
            }
            else cell.Append(c);
        }

        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
        if (rows.Count == 0) return null;
        var fields = rows[0].Select(f => f.Trim()).ToList();
        return new DataFile(fields, [.. rows.Skip(1).Select(r => (IReadOnlyList<string>)r)]);
    }

    /// <summary>The field names a document asks for, in order of first use.</summary>
    public static IReadOnlyList<string> FieldsIn(WpDocument template)
    {
        var names = new List<string>();
        foreach (var span in Placeholders(template.Slice(0, template.Count))) if (!names.Contains(span.Name, StringComparer.OrdinalIgnoreCase)) names.Add(span.Name);
        return names;
    }

    private readonly record struct Span(int Start, int Length, string Name);

    // {{Name}} written as plain characters, with no code inside it.
    private static List<Span> Placeholders(Element[] items)
    {
        var found = new List<Span>();
        for (var i = 0; i + 4 < items.Length; i++)
        {
            if (!IsChar(items[i], '{') || !IsChar(items[i + 1], '{')) continue;
            var name = new StringBuilder();
            var k = i + 2;
            while (k + 1 < items.Length && items[k].Kind == CodeKind.Char && !(IsChar(items[k], '}') && IsChar(items[k + 1], '}')) && name.Length < 64) name.Append(char.ConvertFromUtf32(items[k++].Value));
            if (k + 1 < items.Length && IsChar(items[k], '}') && IsChar(items[k + 1], '}') && name.ToString().Trim() is { Length: > 0 } trimmed)
            {
                found.Add(new Span(i, k + 2 - i, trimmed));
                i = k + 1;
            }
        }

        return found;
    }

    private static bool IsChar(Element e, char c) => e.Kind == CodeKind.Char && e.Value == c;

    /// <summary>Makes one document holding a filled copy of the template for each row, a page break between them. Fields the data file lacks are left as written, and listed.</summary>
    public static (WpDocument Merged, IReadOnlyList<string> MissingFields) Run(WpDocument template, DataFile data)
    {
        var merged = new WpDocument();
        merged.Page = template.Page.Clone();
        merged.InitialFontName = template.InitialFontName;
        merged.InitialFontSize = template.InitialFontSize;
        merged.Styles.Clear();
        foreach (var (name, style) in template.Styles) merged.Styles[name] = style;
        var source = template.Slice(0, template.Count);
        var spans = Placeholders(source);
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var f = 0; f < data.Fields.Count; f++) index.TryAdd(data.Fields[f], f);
        var missing = spans.Select(s => s.Name).Where(n => !index.ContainsKey(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var initial = new TextState(template.InitialFontName, template.InitialFontSize);
        var end = template.StateAt(template.Count);
        var items = new List<Element>();
        for (var r = 0; r < data.Rows.Count; r++)
        {
            if (r > 0)
            {
                items.AddRange(ClipboardFormats.Transition(end, initial));
                items.Add(Element.HPg);
            }

            var at = 0;
            foreach (var span in spans)
            {
                items.AddRange(source.AsSpan(at, span.Start - at).ToArray());
                if (index.TryGetValue(span.Name, out var column))
                    items.AddRange(WpDocument.ToElements(column < data.Rows[r].Count ? data.Rows[r][column] : ""));
                else
                    items.AddRange(source.AsSpan(span.Start, span.Length).ToArray());
                at = span.Start + span.Length;
            }

            items.AddRange(source.AsSpan(at).ToArray());
        }

        merged.Load(items);
        return (merged, missing);
    }
}
