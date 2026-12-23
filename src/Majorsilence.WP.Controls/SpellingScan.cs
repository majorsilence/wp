using System.Text;
using Majorsilence.Forms.SpellCheck;
using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>A word the spell checker does not know, as element indices into the document.</summary>
/// <param name="Start">The index of its first letter.</param>
/// <param name="End">The index after its last letter.</param>
/// <param name="Word">The word.</param>
public readonly record struct MisspelledWord(int Start, int End, string Word);

/// <summary>Finds misspelled words in a document, reading through attribute codes so a word that is half bold is still one word.</summary>
public static class SpellingScan
{
    /// <summary>Returns the misspelled words in order. Words with digits, single letters and ALL-CAPS words are not checked.</summary>
    public static List<MisspelledWord> Find(WpDocument doc, SpellChecker checker, ISet<string>? ignored = null)
    {
        var result = new List<MisspelledWord>();
        var cache = new Dictionary<(string, bool), bool>();
        var sb = new StringBuilder();
        var start = -1;
        var last = -1;
        var sentenceStart = true;
        var lastSignificant = '.';

        void Flush()
        {
            if (sb.Length > 0)
            {
                var word = sb.ToString();
                var s = start;
                var e = last + 1;
                // A leading or trailing apostrophe or hyphen is punctuation, not part of the word.
                while (word.Length > 0 && word[0] is '\'' or '-') { word = word[1..]; s++; }
                while (word.Length > 0 && word[^1] is '\'' or '-') { word = word[..^1]; e--; }
                if (word.Length >= 2 && !word.Any(char.IsDigit) && !(word.All(c => !char.IsLower(c)) && word.Length > 1) && ignored?.Contains(word) != true)
                {
                    if (!cache.TryGetValue((word, sentenceStart), out var bad)) cache[(word, sentenceStart)] = bad = checker.IsMisspelled(word, sentenceStart);
                    if (bad) result.Add(new MisspelledWord(s, e, word));
                }

                lastSignificant = word.Length > 0 ? word[^1] : lastSignificant;
            }

            sb.Clear();
            start = -1;
        }

        for (var i = 0; i < doc.Count; i++)
        {
            var el = doc[i];
            if (el.Kind == CodeKind.Char)
            {
                var c = (char)Math.Min(el.Value, 0xFFFF);
                if (c == '\u2019') c = '\'';
                if (char.IsLetterOrDigit(c) || (c is '\'' or '-' && sb.Length > 0))
                {
                    if (sb.Length == 0)
                    {
                        start = i;
                        sentenceStart = lastSignificant is '.' or '!' or '?' or '\n';
                    }

                    sb.Append(c);
                    last = i;
                    continue;
                }

                Flush();
                if (!char.IsWhiteSpace(c)) lastSignificant = c;
                continue;
            }

            if (el.Kind is CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.Font or CodeKind.FontSize or CodeKind.Color or CodeKind.Unknown or CodeKind.Mark) continue;   // formatting does not end a word
            Flush();
            if (el.Kind is CodeKind.HardReturn or CodeKind.HardPage or CodeKind.ColumnBreak) lastSignificant = '\n';
        }

        Flush();
        return result;
    }
}
