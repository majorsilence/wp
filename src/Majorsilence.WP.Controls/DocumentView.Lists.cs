using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>
/// Bulleted and numbered lists are typed text (a marker and an [-&gt;Indent] at the start of each paragraph), so that they
/// save in every format. These keep them in order as they are edited.
/// </summary>
public partial class DocumentView
{
    // The number typed at the start of a numbered list paragraph, or null.
    private int? ListNumber(int paragraphStart)
    {
        var length = MarkerLength(paragraphStart);
        if (length == 0 || document[paragraphStart].Value == '\u2022') return null;
        var number = 0;
        for (var i = paragraphStart; i < paragraphStart + length - 2; i++)
            number = (int)Math.Min(int.MaxValue / 2, (number * 10L) + (document[i].Value - '0'));
        return number;
    }

    // The first paragraph of the run of numbered paragraphs that a numbered paragraph is in.
    private int ListStart(int paragraphStart)
    {
        while (paragraphStart > 0 && document[paragraphStart - 1].Kind == CodeKind.HardReturn)
        {
            var before = document.ParagraphStart(paragraphStart - 1);
            if (ListNumber(before) is null) break;
            paragraphStart = before;
        }

        return paragraphStart;
    }

    // The start of the paragraph after one, or -1.
    private int NextParagraph(int paragraphStart)
    {
        var end = document.ParagraphEnd(paragraphStart);
        return end < document.Count && document[end].Kind == CodeKind.HardReturn ? end + 1 : -1;
    }

    // Numbers the run of numbered paragraphs that starts here, from the number given.
    private void Renumber(int paragraphStart, int number)
    {
        for (var ps = paragraphStart; ps >= 0 && ps < document.Count && ListNumber(ps) is { } old; ps = NextParagraph(ps), number++)
        {
            if (old == number) continue;
            var digits = MarkerLength(ps) - 2;
            var changed = WpDocument.ToElements(number.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var at = caret;
            var mark = anchor;
            document.Replace(ps, digits, changed, "Numbering", false);
            var shift = changed.Length - digits;
            caret = at > ps ? Math.Max(ps, at + shift) : at;
            anchor = mark > ps ? Math.Max(ps, mark + shift) : mark;
        }
    }

    // Runs an edit that adds, removes or moves paragraphs between from and to, then numbers the list there again from the
    // number it started with. One step to undo.
    private void KeepingNumbers(string label, int from, int to, Action edit)
    {
        var (start, first) = (-1, 0);
        var last = document.ParagraphStart(Math.Min(to, document.Count));
        if (NextParagraph(last) is >= 0 and var after) last = after;
        for (var ps = document.ParagraphStart(from); ps >= 0 && ps <= last; ps = NextParagraph(ps))
        {
            if (ListNumber(ps) is null) continue;
            start = ListStart(ps);
            first = ListNumber(start)!.Value;
            break;
        }

        if (start < 0) { edit(); return; }
        document.BeginGroup(label);
        try
        {
            edit();
            var ps = document.ParagraphStart(Math.Min(Math.Min(start, from), document.Count));
            while (ps >= 0 && ps < document.Count && ListNumber(ps) is null) ps = NextParagraph(ps);
            if (ps >= 0 && ps < document.Count) Renumber(ListStart(ps), first);
        }
        finally { document.EndGroup(); }
        Invalidate();
    }

    // Takes a paragraph out of its list; the numbered paragraphs after it carry on from the number it had.
    private void LeaveList(int paragraphStart)
    {
        var number = ListNumber(paragraphStart);
        document.BeginGroup("Leave list");
        try
        {
            document.Delete(paragraphStart, MarkerLength(paragraphStart));
            MoveCaret(paragraphStart, false);
            if (number is { } n && NextParagraph(paragraphStart) is >= 0 and var next) Renumber(next, n);
        }
        finally { document.EndGroup(); }
    }

    // Enter in a list: a new item after this one, or on an empty item the end of the list. False outside lists.
    private bool EnterInList()
    {
        var (s, e) = Selection;
        var ps = document.ParagraphStart(s);
        var marker = MarkerLength(ps);
        if (e != s || marker == 0 || s < ps + marker) return false;
        if (s == ps + marker && document.ParagraphEnd(ps) == s) { LeaveList(ps); return true; }

        var next = ListNumber(ps) is { } n ? (n + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "." : "\u2022";
        Element[] items = [Element.HRt, .. WpDocument.ToElements(next), new Element(CodeKind.Indent)];
        document.BeginGroup("Enter");
        try
        {
            KeepingNumbers("Enter", s, s, () =>
            {
                document.Insert(s, items);
                MoveCaret(s + items.Length, false);
            });
        }
        finally { document.EndGroup(); }
        return true;
    }
}
