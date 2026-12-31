namespace Majorsilence.WP.Document;

/// <summary>What of a note's codes is kept so that it can be shown formatted.</summary>
internal static class NoteContent
{
    /// <summary>The characters and codes to show a note with, or null when it is plain text and has nothing to show but that.
    /// The note's own font and size are not kept: all notes are set alike.</summary>
    public static IReadOnlyList<Element>? From(IEnumerable<Element> elements)
    {
        var kept = elements.Where(e => e.Kind switch
        {
            CodeKind.Char => e.Value != HeaderFooter.PageNumber,
            CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.HardReturn or CodeKind.SoftReturn or CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.BackTab
                or CodeKind.Center or CodeKind.FlushRight or CodeKind.Justification or CodeKind.Color or CodeKind.TableStart or CodeKind.Cell or CodeKind.Picture => true,
            _ => false,
        }).ToList();

        // Space before the text is that after the note's number, and breaks after it end nothing.
        var first = kept.FindIndex(e => e.Kind is CodeKind.TableStart or CodeKind.Picture || (e.IsChar && e.Value != ' '));
        if (first < 0) return null;
        for (var i = first - 1; i >= 0; i--)
            if (kept[i].IsChar || kept[i].Kind is CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.HardReturn or CodeKind.SoftReturn) kept.RemoveAt(i);
        while (kept.Count > 0 && (kept[^1].Kind is CodeKind.HardReturn or CodeKind.SoftReturn || (kept[^1].IsChar && kept[^1].Value == ' '))) kept.RemoveAt(kept.Count - 1);

        return Formatted(kept) ? kept : null;
    }

    private static bool Formatted(List<Element> elements)
    {
        var state = new TextState();
        foreach (var e in elements)
        {
            if (e.Kind is CodeKind.TableStart or CodeKind.Picture) return true;
            if (e.IsChar && e.Value != ' ' && (state.Attributes != 0 || state.Color != 0 || state.Justification != Justification.Left)) return true;
            state.Apply(e);
        }

        return false;
    }
}
