using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>A word or short phrase in the document, as element indices.</summary>
/// <param name="Start">The index of its first letter.</param>
/// <param name="End">The index after its last letter.</param>
/// <param name="Text">The text.</param>
public readonly record struct WordSpan(int Start, int End, string Text);

/// <summary>Finds the word at a position, reading through formatting codes so a word that is half bold is still one word.</summary>
public static class WordFinder
{
    /// <summary>Returns the word that holds or touches a position, without a possessive 's, or null when there is none.</summary>
    public static WordSpan? At(WpDocument doc, int index)
    {
        var start = index;
        for (var i = index - 1; i >= 0 && (IsWordPart(doc[i]) || IsFormatting(doc[i])); i--)
            if (IsWordPart(doc[i])) start = i;
        var end = index;
        for (var i = index; i < doc.Count && (IsWordPart(doc[i]) || IsFormatting(doc[i])); i++)
            if (IsWordPart(doc[i])) end = i + 1;
        return Trim(doc, start, end, true);
    }

    /// <summary>Returns the selected word or phrase without the spaces and punctuation around it; null when it holds no letters or more than one line.</summary>
    public static WordSpan? In(WpDocument doc, int start, int end)
    {
        for (var i = start; i < end; i++)
            if (!doc[i].IsChar && !IsFormatting(doc[i])) return null;
        return Trim(doc, start, end, false);
    }

    private static WordSpan? Trim(WpDocument doc, int start, int end, bool dropPossessive)
    {
        while (start < end && !IsLetterOrDigit(doc[start])) start++;
        while (end > start && !IsLetterOrDigit(doc[end - 1])) end--;
        if (end == start) return null;
        var text = doc.GetText(start, end - start);
        if (dropPossessive && text.Length > 2 && text[^1] is 's' or 'S' && text[^2] is '\'' or '\u2019')
        {
            while (doc[end - 1] is not { IsChar: true, Value: '\'' or 0x2019 }) end--;
            return Trim(doc, start, end - 1, false);
        }

        return new WordSpan(start, end, text);
    }

    private static bool IsLetterOrDigit(Element e) => e.IsChar && e.Value <= 0xFFFF && char.IsLetterOrDigit((char)e.Value);

    private static bool IsWordPart(Element e) => IsLetterOrDigit(e) || e is { IsChar: true, Value: '\'' or 0x2019 or '-' };

    private static bool IsFormatting(Element e)
        => e.Kind is CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.Font or CodeKind.FontSize or CodeKind.Color or CodeKind.Unknown or CodeKind.Mark;
}
