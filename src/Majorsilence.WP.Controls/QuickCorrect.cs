using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>
/// Fixes typing as it happens, as WordPerfect's QuickCorrect does: a replacement list for common typos, a capital at the start of
/// a sentence, TWo INitial CApitals, and curly quotes. It runs when a space or punctuation mark ends a word.
/// </summary>
public static class QuickCorrect
{
    /// <summary>The built-in replacements (lower case in, replacement out; the first letter's case is kept).</summary>
    public static readonly IReadOnlyDictionary<string, string> Replacements = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["teh"] = "the", ["adn"] = "and", ["taht"] = "that", ["thier"] = "their", ["recieve"] = "receive", ["wich"] = "which",
        ["seperate"] = "separate", ["definately"] = "definitely", ["occured"] = "occurred", ["becuase"] = "because",
        ["freind"] = "friend", ["alot"] = "a lot", ["dont"] = "don't", ["cant"] = "can't", ["wont"] = "won't", ["im"] = "I'm",
        ["i"] = "I", ["youre"] = "you're", ["didnt"] = "didn't", ["doesnt"] = "doesn't", ["isnt"] = "isn't",
    };

    /// <summary>Returns the curly form of a straight quote typed after <paramref name="previous"/> (null at the start of the text).</summary>
    public static string Quote(char typed, char? previous)
    {
        var opening = previous is null || char.IsWhiteSpace(previous.Value) || previous is '(' or '[' or '{' or '\u2014' or '\u201C' or '\u2018';
        return typed == '"' ? (opening ? "\u201C" : "\u201D") : (opening ? "\u2018" : "\u2019");
    }

    /// <summary>
    /// Works out the correction for the word that ends just before <paramref name="end"/>, or null for none.
    /// </summary>
    /// <param name="doc">The document (the delimiter is already typed at <paramref name="end"/>).</param>
    /// <param name="end">The index of the delimiter.</param>
    /// <returns>The start of the word, its length and its replacement.</returns>
    public static (int Start, int Length, string Replacement)? Correct(WpDocument doc, int end)
    {
        var start = end;
        while (start > 0 && doc[start - 1].IsChar && IsWordChar(Char(doc, start - 1))) start--;
        if (start == end) return null;
        var word = string.Create(end - start, (doc, start), static (span, st) => { for (var i = 0; i < span.Length; i++) span[i] = Char(st.doc, st.start + i); });
        var replacement = word;
        if (Replacements.TryGetValue(word.ToLowerInvariant(), out var fix) && (word == word.ToLowerInvariant() || char.IsUpper(word[0]) && word[1..] == word[1..].ToLowerInvariant()))
            replacement = char.IsUpper(word[0]) ? char.ToUpperInvariant(fix[0]) + fix[1..] : fix;
        else if (word.Length >= 3 && char.IsUpper(word[0]) && char.IsUpper(word[1]) && word[2..].All(char.IsLower))
            replacement = word[0] + word[1..].ToLowerInvariant();   // TWo -> Two
        if (char.IsLower(replacement[0]) && StartsSentence(doc, start)) replacement = char.ToUpperInvariant(replacement[0]) + replacement[1..];
        return replacement == word ? null : (start, end - start, replacement);
    }

    private static char Char(WpDocument doc, int i) => (char)Math.Min(doc[i].Value, 0xFFFF);

    private static bool IsWordChar(char c) => char.IsLetter(c) || c == '\'';

    private static bool StartsSentence(WpDocument doc, int start)
    {
        var i = start - 1;
        while (i >= 0 && doc[i].IsChar && Char(doc, i) == ' ') i--;
        if (i < 0) return true;
        if (!doc[i].IsChar) return doc[i].Kind is CodeKind.HardReturn or CodeKind.HardPage && i < start;
        var c = Char(doc, i);
        return c is '.' or '!' or '?' && i < start - 1;
    }
}
