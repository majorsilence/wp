using System.Text;

namespace Majorsilence.WP.Document.Formats;

/// <summary>A stretch of text in one style.</summary>
/// <param name="Text">The text; a tab is <c>\t</c>.</param>
/// <param name="State">The formatting it is in.</param>
public sealed record ExportRun(string Text, TextState State);

/// <summary>A paragraph as the office formats see it.</summary>
public sealed class ExportParagraph
{
    /// <summary>Gets the runs.</summary>
    public List<ExportRun> Runs { get; } = [];

    /// <summary>Gets or sets the justification.</summary>
    public Justification Justification { get; set; }

    /// <summary>Gets or sets the line spacing (1 = single).</summary>
    public double LineSpacing { get; set; } = 1;

    /// <summary>Gets or sets whether a page break comes before the paragraph.</summary>
    public bool PageBreakBefore { get; set; }
}

/// <summary>Turns a document's code stream into paragraphs of styled runs, which DOCX and ODT writers walk.</summary>
public static class ExportModel
{
    /// <summary>Builds the paragraphs. A trailing empty paragraph (after the last [HRt]) is kept only if the document has no text at all.</summary>
    public static List<ExportParagraph> Build(WpDocument doc)
    {
        var paragraphs = new List<ExportParagraph>();
        var state = new TextState(doc.InitialFontName, doc.InitialFontSize);
        var current = new ExportParagraph { Justification = state.Justification, LineSpacing = state.LineSpacing };
        var text = new StringBuilder();
        TextState? runState = null;
        var pendingBreak = false;

        void FlushRun()
        {
            if (text.Length > 0 && runState is not null) current.Runs.Add(new ExportRun(text.ToString(), runState));
            text.Clear();
            runState = null;
        }

        void EndParagraph()
        {
            FlushRun();
            current.Justification = state.Justification;
            current.LineSpacing = state.LineSpacing;
            current.PageBreakBefore = pendingBreak;
            pendingBreak = false;
            paragraphs.Add(current);
            current = new ExportParagraph();
        }

        for (var i = 0; i < doc.Count; i++)
        {
            var e = doc[i];
            switch (e.Kind)
            {
                case CodeKind.Char or CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.SoftReturn:
                    if (runState is not null && !SameStyle(runState, state)) FlushRun();
                    runState ??= state.Clone();
                    if (e.Kind == CodeKind.Char) text.Append(char.ConvertFromUtf32(e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? e.Value : 0xFFFD));
                    else if (e.Kind == CodeKind.SoftReturn) text.Append(' ');
                    else text.Append('\t');
                    break;
                case CodeKind.HardReturn:
                    EndParagraph();
                    break;
                case CodeKind.HardPage:
                    EndParagraph();
                    pendingBreak = true;
                    break;
                default:
                    FlushRun();
                    state.Apply(e);
                    break;
            }
        }

        FlushRun();
        if (current.Runs.Count > 0 || paragraphs.Count == 0 || pendingBreak)
        {
            current.Justification = state.Justification;
            current.LineSpacing = state.LineSpacing;
            current.PageBreakBefore = pendingBreak;
            paragraphs.Add(current);
        }

        return paragraphs;
    }

    private static bool SameStyle(TextState a, TextState b)
        => a.Attributes == b.Attributes && a.FontName == b.FontName && a.FontSize == b.FontSize && a.Color == b.Color;
}
