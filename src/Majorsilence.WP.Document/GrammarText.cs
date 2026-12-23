using System.Text;

namespace Majorsilence.WP.Document;

/// <summary>
/// The body text of a document as a grammar checker should see it, and where each character is in the document.
/// Formatting codes and note references are left out, so a sentence that is half bold is still one sentence; anything that ends
/// a paragraph is a blank line. The words inside notes, text boxes, headers and footers are not part of it.
/// </summary>
public sealed class GrammarText
{
    private readonly int[] positions;   // the element each UTF-16 unit of the text came from

    private GrammarText(string text, int[] positions)
    {
        Text = text;
        this.positions = positions;
    }

    /// <summary>Gets the text.</summary>
    public string Text { get; }

    /// <summary>Reads the text of a document.</summary>
    public static GrammarText Read(WpDocument doc)
    {
        var sb = new StringBuilder();
        var positions = new List<int>();
        for (var i = 0; i < doc.Count; i++)
        {
            var e = doc[i];
            var part = e.Kind switch
            {
                CodeKind.Char when Rune.IsValid(e.Value) => new Rune(e.Value).ToString(),
                CodeKind.HardReturn or CodeKind.HardPage or CodeKind.ColumnBreak or CodeKind.Cell => "\n\n",
                CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.Center or CodeKind.FlushRight => "\t",
                // The line break of an old file may or may not have kept its space.
                CodeKind.SoftReturn when sb.Length > 0 && !char.IsWhiteSpace(sb[^1]) => " ",
                _ => "",
            };
            sb.Append(part);
            for (var k = 0; k < part.Length; k++) positions.Add(i);
        }

        return new GrammarText(sb.ToString(), [.. positions]);
    }

    /// <summary>Gets the element range that a stretch of the text covers, or null when it is not in the text.</summary>
    public (int Start, int End)? Range(int offset, int length)
        => offset < 0 || length <= 0 || offset > Text.Length - length ? null : (positions[offset], positions[offset + length - 1] + 1);

    /// <summary>Splits the text into parts of about a size, between paragraphs only; a longer paragraph is a part of its own.</summary>
    internal IEnumerable<(int Offset, string Text)> Parts(int size)
    {
        var start = 0;
        while (start < Text.Length)
        {
            var end = Text.Length;
            if (end - start > size)
            {
                var cut = Text.LastIndexOf("\n\n", start + size - 1, size, StringComparison.Ordinal);
                if (cut <= start) cut = Text.IndexOf("\n\n", start + size - 1, StringComparison.Ordinal);
                if (cut > start) end = cut + 2;
            }

            var part = Text[start..end];
            if (!string.IsNullOrWhiteSpace(part)) yield return (start, part);
            start = end;
        }
    }
}
