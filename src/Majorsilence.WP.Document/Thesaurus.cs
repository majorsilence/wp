using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Majorsilence.WP.Document;

/// <summary>How a word in the thesaurus relates to the word looked up.</summary>
public enum WordRelation
{
    /// <summary>It means the same.</summary>
    Synonym,
    /// <summary>It means nearly the same.</summary>
    Similar,
    /// <summary>It is connected in meaning.</summary>
    Related,
    /// <summary>It is a wider term (animal, for dog).</summary>
    Broader,
    /// <summary>It means the opposite.</summary>
    Antonym,
}

/// <summary>A word listed under a meaning.</summary>
/// <param name="Text">The word or phrase.</param>
/// <param name="Relation">How it relates to the word looked up.</param>
public sealed record RelatedWord(string Text, WordRelation Relation);

/// <summary>One meaning of a word.</summary>
/// <param name="PartOfSpeech">noun, verb, adj or adv; empty when the file does not say.</param>
/// <param name="Words">The words with that meaning, in file order.</param>
public sealed record WordMeaning(string PartOfSpeech, IReadOnlyList<RelatedWord> Words);

/// <summary>What <see cref="Thesaurus.LookUp"/> found.</summary>
/// <param name="Word">The entry found: the word asked for, or its base form.</param>
/// <param name="Meanings">Its meanings.</param>
public sealed record ThesaurusEntry(string Word, IReadOnlyList<WordMeaning> Meanings);

/// <summary>
/// A thesaurus in the MyThes text format: the encoding on the first line, then for each word a line <c>word|meanings</c> followed by
/// one line <c>(part of speech)|synonym|synonym (generic term)|...</c> per meaning.
/// </summary>
public sealed class Thesaurus
{
    private readonly byte[] data;
    private readonly Encoding encoding;
    private readonly Dictionary<string, int> index = new(StringComparer.OrdinalIgnoreCase);   // word -> offset of its line

    private Thesaurus(byte[] data)
    {
        this.data = data;
        var pos = 0;
        var name = Encoding.ASCII.GetString(ReadLine(ref pos)).Trim();
        try { encoding = Encoding.GetEncoding(name); }
        catch (ArgumentException e) { throw new InvalidDataException("Not a MyThes thesaurus: unknown encoding \"" + name + "\".", e); }

        while (pos < data.Length)
        {
            var start = pos;
            if (ParseHeading(ReadLine(ref pos)) is not { } heading) continue;
            index.TryAdd(heading.Word, start);
            for (var i = 0; i < heading.Meanings && pos < data.Length; i++) ReadLine(ref pos);
        }
    }

    /// <summary>Gets the number of words that can be looked up.</summary>
    public int Count => index.Count;

    /// <summary>Reads a thesaurus file; one whose name ends in .gz is decompressed.</summary>
    /// <exception cref="InvalidDataException">The file is not a thesaurus or is damaged.</exception>
    public static Thesaurus Load(string path)
    {
        using var file = File.OpenRead(path);
        if (!path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)) return Load(file);
        using var unzipped = new GZipStream(file, CompressionMode.Decompress);
        return Load(unzipped);
    }

    /// <summary>Reads a thesaurus from an uncompressed stream.</summary>
    /// <exception cref="InvalidDataException">The data is not a thesaurus.</exception>
    public static Thesaurus Load(Stream stream)
    {
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return new Thesaurus(copy.ToArray());
    }

    /// <summary>Finds a word, or failing that its likely base form (dogs: dog, hoping: hope). Returns null when neither is listed.</summary>
    public ThesaurusEntry? LookUp(string word)
    {
        word = Normalise(word);
        if (word.Length == 0) return null;
        if (Read(word) is { } exact) return exact;
        foreach (var (form, parts) in BaseForms(word.ToLowerInvariant()))
        {
            // "hoped" can only come from a verb: meanings of another kind do not belong to it.
            if (Read(form) is not { } entry) continue;
            var fitting = entry.Meanings.Where(m => m.PartOfSpeech.Length == 0 || parts.Contains(m.PartOfSpeech)).ToList();
            if (fitting.Count > 0) return entry with { Meanings = fitting };
        }

        return null;
    }

    /// <summary>Gives a replacement the capitals of the word it replaces: Happy gives Glad, HAPPY gives GLAD.</summary>
    public static string MatchCase(string original, string replacement)
    {
        var letters = original.Where(char.IsLetter).ToArray();
        if (letters.Length == 0 || replacement.Length == 0 || !char.IsUpper(letters[0])) return replacement;
        if (letters.Length > 1 && letters.All(char.IsUpper)) return replacement.ToUpper(CultureInfo.CurrentCulture);
        return char.ToUpper(replacement[0], CultureInfo.CurrentCulture) + replacement[1..];
    }

    private static string Normalise(string word)
        => string.Join(' ', word.Replace('\u2019', '\'').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private ThesaurusEntry? Read(string word)
    {
        if (!index.TryGetValue(word, out var pos)) return null;
        if (ParseHeading(ReadLine(ref pos)) is not { } heading) return null;
        var meanings = new List<WordMeaning>();
        for (var i = 0; i < heading.Meanings && pos < data.Length; i++)
        {
            var fields = encoding.GetString(ReadLine(ref pos)).Split('|');
            var part = fields[0].Trim() is ['(', .. var inner, ')'] ? inner : "";
            var words = new List<RelatedWord>();
            foreach (var field in fields.Skip(1))
            {
                var related = ParseWord(field.Trim());
                if (related.Text.Length > 0 && !string.Equals(related.Text, heading.Word, StringComparison.OrdinalIgnoreCase)) words.Add(related);
            }

            if (words.Count > 0) meanings.Add(new WordMeaning(part, words));
        }

        return meanings.Count > 0 ? new ThesaurusEntry(heading.Word, meanings) : null;
    }

    private static RelatedWord ParseWord(string text)
    {
        foreach (var (suffix, relation) in new[]
                 {
                     (" (generic term)", WordRelation.Broader), (" (similar term)", WordRelation.Similar),
                     (" (related term)", WordRelation.Related), (" (antonym)", WordRelation.Antonym),
                 })
        {
            if (text.EndsWith(suffix, StringComparison.Ordinal)) return new RelatedWord(text[..^suffix.Length].TrimEnd(), relation);
        }

        return new RelatedWord(text, WordRelation.Synonym);
    }

    private (string Word, int Meanings)? ParseHeading(ReadOnlySpan<byte> line)
    {
        var bar = line.LastIndexOf((byte)'|');
        if (bar <= 0 || !int.TryParse(line[(bar + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var count)) return null;
        return (encoding.GetString(line[..bar]), count);
    }

    private ReadOnlySpan<byte> ReadLine(ref int pos)
    {
        var rest = data.AsSpan(pos);
        var end = rest.IndexOf((byte)'\n');
        var line = end < 0 ? rest : rest[..end];
        pos += end < 0 ? rest.Length : end + 1;
        return line is [.. var text, (byte)'\r'] ? text : line;
    }

    // ---- base forms --------------------------------------------------------------------------------------------------

    private static readonly string[] NounOrVerb = ["noun", "verb"];
    private static readonly string[] Noun = ["noun"];
    private static readonly string[] Verb = ["verb"];
    private static readonly string[] Comparable = ["adj", "adv"];

    // Regular English endings only, likeliest first. Irregular forms (went, mice) are not known.
    private static IEnumerable<(string Form, string[] Parts)> BaseForms(string w)
    {
        if (w.EndsWith("'s", StringComparison.Ordinal)) { yield return (w[..^2], Noun); yield break; }
        if (w.Length < 4) yield break;

        if (w.EndsWith('s') && !w.EndsWith("ss", StringComparison.Ordinal))
        {
            if (w.EndsWith("ies", StringComparison.Ordinal)) yield return (w[..^3] + "y", NounOrVerb);
            yield return (w[..^1], NounOrVerb);
            if (w.EndsWith("es", StringComparison.Ordinal)) yield return (w[..^2], NounOrVerb);
            if (w.EndsWith("ves", StringComparison.Ordinal))
            {
                yield return (w[..^3] + "f", Noun);
                yield return (w[..^3] + "fe", Noun);
            }
        }

        foreach (var (ending, parts) in new[] { ("ing", Verb), ("ed", Verb), ("er", Comparable), ("est", Comparable) })
        {
            if (!w.EndsWith(ending, StringComparison.Ordinal)) continue;
            var stem = w[..^ending.Length];
            if (stem.Length < 2) continue;
            if (ending != "ing" && stem.EndsWith('i')) yield return (stem[..^1] + "y", parts);
            // A short stem such as "hop" would have doubled its consonant (hopping), so "hoping" comes from "hope".
            var droppedE = IsShortStem(stem);
            if (droppedE) yield return (stem + "e", parts);
            yield return (stem, parts);
            if (!droppedE) yield return (stem + "e", parts);
            if (stem.Length > 2 && stem[^1] == stem[^2]) yield return (stem[..^1], parts);
        }
    }

    private static bool IsShortStem(string stem)
        => !IsVowel(stem[^1]) && stem[^1] is not ('w' or 'x' or 'y') && IsVowel(stem[^2]) && stem.Count(IsVowel) == 1;

    private static bool IsVowel(char c) => c is 'a' or 'e' or 'i' or 'o' or 'u';
}
