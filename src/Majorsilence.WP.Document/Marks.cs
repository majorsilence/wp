using System.Globalization;
using System.Text;

namespace Majorsilence.WP.Document;

/// <summary>What a [Mark] code is for.</summary>
public enum MarkKind
{
    /// <summary>What follows is listed in the table of contents, at a level.</summary>
    Contents,
    /// <summary>What follows cites an authority, in a category.</summary>
    Authority,
    /// <summary>A generated table starts here; the category says which.</summary>
    TableStart,
    /// <summary>A generated table ends here.</summary>
    TableEnd,
}

/// <summary>The data of a [Mark] code. It has no width and does not print.</summary>
/// <param name="Kind">What it is for.</param>
/// <param name="Text">The entry as the table shows it.</param>
/// <param name="ShortForm">For an authority, the short form it is also cited by, or empty.</param>
/// <param name="Category">The level (contents, from 1), category (authority, from 1) or table (0 contents, 1 authorities).</param>
public sealed record MarkData(MarkKind Kind, string Text = "", string ShortForm = "", int Category = 1)
{
    internal string Label => Kind switch
    {
        MarkKind.Contents => "Mrk ToC:" + Category.ToString(CultureInfo.InvariantCulture),
        MarkKind.Authority => "Mrk ToA:" + (ShortForm.Length > 0 ? ShortForm : Text),
        MarkKind.TableStart => Category == 0 ? "Def Mark:ToC" : "Def Mark:ToA",
        _ => "End Def",
    };
}

/// <summary>Something a table of contents lists.</summary>
/// <param name="Index">Where its text starts in the document.</param>
/// <param name="Level">Its level, from 1.</param>
/// <param name="Text">Its text.</param>
public readonly record struct ContentsEntry(int Index, int Level, string Text);

/// <summary>Finds and makes marks for tables of contents and authorities.</summary>
public static class Marks
{
    /// <summary>The categories of authorities, in the order the table lists them; the first is number 1. Word numbers its own the same way.</summary>
    public static IReadOnlyList<string> Categories { get; } =
        ["Cases", "Statutes", "Other Authorities", "Rules", "Treatises", "Regulations", "Constitutional Provisions"];

    /// <summary>Gets the element range of a generated table with its two marks (0 contents, 1 authorities), or null when there is none.</summary>
    public static (int Start, int End)? Table(WpDocument doc, int table)
    {
        for (var i = 0; i < doc.Count; i++)
        {
            if (doc[i].Data is not MarkData { Kind: MarkKind.TableStart } start || start.Category != table) continue;
            for (var j = i + 1; j < doc.Count; j++)
                if (doc[j].Data is MarkData { Kind: MarkKind.TableStart or MarkKind.TableEnd } other)
                    return other.Kind == MarkKind.TableEnd && other.Category == table ? (i, j + 1) : (i, i + 1);
            return (i, i + 1);   // the end was deleted: what follows may be the user's own text
        }

        return null;
    }

    /// <summary>Gets what a table of contents lists: paragraphs that look like the styles Heading 1 to Heading 6, and marked text.</summary>
    public static List<ContentsEntry> Contents(WpDocument doc)
    {
        var result = new List<ContentsEntry>();
        var state = new TextState(doc.InitialFontName, doc.InitialFontSize);
        var outline = new Outline();
        var text = new StringBuilder();
        var first = -1;
        var marked = false;
        var number = "";
        // 0 is not a heading; -1 is no letter seen yet.
        var level = -1;
        var skip = new[] { Table(doc, 0), Table(doc, 1) };
        for (var i = 0; i <= doc.Count; i++)
        {
            var e = i < doc.Count ? doc[i] : Element.HRt;
            if (skip.Any(s => s is var (a, b) && i >= a && i < b)) { state.Apply(e); continue; }
            if (e.IsChar || e.Kind is CodeKind.Tab or CodeKind.SoftReturn)
            {
                text.Append(e.IsChar && Rune.IsValid(e.Value) ? new Rune(e.Value).ToString() : " ");
                if (e.IsChar && !Rune.IsWhiteSpace(Rune.IsValid(e.Value) ? new Rune(e.Value) : Rune.ReplacementChar))
                {
                    if (first < 0) first = i;
                    var now = LevelOf(doc, state);
                    level = level < 0 || level == now ? now : 0;
                }
            }
            else if (e.Data is MarkData { Kind: MarkKind.Contents } mark)
            {
                marked = true;
                result.Add(new ContentsEntry(Math.Min(i + 1, doc.Count), Math.Clamp(mark.Category, 1, 6), Tidy(mark.Text)));
            }
            else if (e.Kind == CodeKind.ParaNumber) number = outline.Next(e.Value) + " ";
            else if (e.EndsParagraph || e.Kind == CodeKind.HardPage)
            {
                if (level > 0 && !marked) result.Add(new ContentsEntry(first, level, number + Tidy(text.ToString())));
                text.Clear();
                first = -1;
                level = -1;
                marked = false;
                number = "";
            }

            state.Apply(e);
        }

        return result;
    }

    /// <summary>Gets the authorities marked in a document, with where each is cited.</summary>
    public static List<(MarkData Mark, int Index)> Authorities(WpDocument doc)
        => [.. Enumerable.Range(0, doc.Count).Where(i => doc[i].Data is MarkData { Kind: MarkKind.Authority }).Select(i => ((MarkData)doc[i].Data!, Math.Min(i + 1, doc.Count)))];

    /// <summary>Marks every place in the body where a citation's long or short form stands. Returns how many were new.</summary>
    public static int MarkAll(WpDocument doc, MarkData mark)
    {
        var text = GrammarText.Read(doc);
        var places = new SortedSet<int>();
        var taken = new List<(int From, int To)>();
        // The long form first, so that a short form inside it is not a second citation.
        foreach (var form in new[] { mark.Text, mark.ShortForm }.Where(f => f.Trim().Length > 0))
            for (var at = text.Text.IndexOf(form, StringComparison.Ordinal); at >= 0; at = text.Text.IndexOf(form, at + form.Length, StringComparison.Ordinal))
            {
                if (taken.Any(t => at < t.To && at + form.Length > t.From) || !Whole(text.Text, at, form.Length)) continue;
                taken.Add((at, at + form.Length));
                if (text.Range(at, form.Length) is var (start, _)) places.Add(start);
            }

        var tables = new[] { Table(doc, 0), Table(doc, 1) };
        var added = 0;
        doc.BeginGroup("Mark Citations");
        try
        {
            foreach (var at in places.Reverse())
            {
                if (tables.Any(t => t is var (a, b) && at >= a && at < b)) continue;
                var already = false;
                for (var i = at - 1; i >= 0 && !doc[i].IsChar && !doc[i].EndsParagraph; i--) already |= doc[i].Data is MarkData { Kind: MarkKind.Authority } m && m.Text == mark.Text;
                if (already) continue;
                doc.Insert(at, new Element(CodeKind.Mark, 0, mark));
                added++;
            }
        }
        finally { doc.EndGroup(); }
        return added;
    }

    private static bool Whole(string text, int at, int length)
        => (at == 0 || !char.IsLetterOrDigit(text[at - 1]) || !char.IsLetterOrDigit(text[at])) && (at + length == text.Length || !char.IsLetterOrDigit(text[at + length]) || !char.IsLetterOrDigit(text[at + length - 1]));

    internal static int LevelOf(WpDocument doc, TextState state)
    {
        for (var level = 1; level <= 6; level++)
            if (doc.Styles.TryGetValue("Heading " + level.ToString(CultureInfo.InvariantCulture), out var style) && SameLook(state, style)) return level;
        return 0;
    }

    // A redaction mark is not formatting.
    internal static bool SameLook(TextState a, TextState b)
    {
        const uint formatting = ~(1u << Attr.Redact);
        return a.FontName == b.FontName && Math.Abs(a.FontSize - b.FontSize) < 0.01 && (a.Attributes & formatting) == (b.Attributes & formatting) && a.Color == b.Color;
    }

    /// <summary>Gets text on one line without doubled spaces.</summary>
    public static string Tidy(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
