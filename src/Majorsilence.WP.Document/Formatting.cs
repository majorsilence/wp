namespace Majorsilence.WP.Document;

/// <summary>Formatting commands. Each inserts codes the way WordPerfect does, so Reveal Codes shows them.</summary>
public static class Formatting
{
    /// <summary>
    /// Toggles a character attribute over a selection. If the whole selection already has it, it is turned off; otherwise
    /// it is turned on throughout (codes for that attribute inside the selection are removed, as WordPerfect does). Codes
    /// are only added where the state actually changes. With no selection, inserts an on/off pair at the caret to type
    /// inside. Returns the selection, still around the same text.
    /// </summary>
    public static (int Start, int End) ToggleAttribute(WpDocument doc, int start, int end, int attribute)
    {
        if (start > end) (start, end) = (end, start);
        doc.BeginGroup(Attr.Name(attribute));
        try
        {
            if (start == end)
            {
                var on = !doc.StateAt(start).Has(attribute);
                doc.Insert(start, on ? [Element.On(attribute), Element.Off(attribute)] : [Element.Off(attribute), Element.On(attribute)]);
                return (start + 1, start + 1);
            }

            var value = !AllHave(doc, start, end, attribute);
            var before = doc.StateAt(start).Has(attribute);
            var after = doc.StateAt(end).Has(attribute);

            for (var i = end - 1; i >= start; i--)
            {
                if (doc[i].Kind is CodeKind.AttrOn or CodeKind.AttrOff && doc[i].Value == attribute)
                {
                    doc.Delete(i, 1);
                    end--;
                }
            }

            if (after != value) doc.Insert(end, after ? Element.On(attribute) : Element.Off(attribute));
            if (before != value)
            {
                doc.Insert(start, value ? Element.On(attribute) : Element.Off(attribute));
                start++;
                end++;
            }

            Tidy(doc, attribute, ref start, ref end);
            return (start, end);
        }
        finally { doc.EndGroup(); }
    }

    private static bool AllHave(WpDocument doc, int start, int end, int attribute)
    {
        var s = doc.StateAt(start);
        for (var i = start; i < end; i++)
        {
            var e = doc[i];
            if (e.IsChar && !s.Has(attribute)) return false;
            s.Apply(e);
        }

        return true;
    }

    // Removes adjacent on/off or off/on pairs of one attribute, which cancel out, keeping the selection on its text.
    private static void Tidy(WpDocument doc, int attribute, ref int start, ref int end)
    {
        for (var i = 0; i < doc.Count - 1; i++)
        {
            var a = doc[i];
            var b = doc[i + 1];
            if (a.Value != attribute || b.Value != attribute) continue;
            if (!((a.Kind == CodeKind.AttrOff && b.Kind == CodeKind.AttrOn) || (a.Kind == CodeKind.AttrOn && b.Kind == CodeKind.AttrOff))) continue;
            doc.Delete(i, 2);
            start -= Math.Clamp(start - i, 0, 2);
            end -= Math.Clamp(end - i, 0, 2);
            i = Math.Max(-1, i - 2);
        }
    }

    /// <summary>Sets the justification of the paragraphs touched by a selection, by putting one [Just] code at the start of each.</summary>
    public static void SetJustification(WpDocument doc, int start, int end, Justification justification)
        => SetParagraphCode(doc, start, end, new Element(CodeKind.Justification, (int)justification), "Justification");

    /// <summary>Sets the line spacing (1 = single, 1.5, 2...) of the paragraphs touched by a selection.</summary>
    public static void SetLineSpacing(WpDocument doc, int start, int end, double spacing)
        => SetParagraphCode(doc, start, end, new Element(CodeKind.LineSpacing, (int)Math.Round(spacing * 100)), "Line spacing");

    // Puts one code of a kind at the start of every paragraph the range touches, replacing any of that kind already there.
    private static void SetParagraphCode(WpDocument doc, int start, int end, Element code, string label)
    {
        if (start > end) (start, end) = (end, start);
        doc.BeginGroup(label);
        try
        {
            var p = doc.ParagraphStart(start);
            var last = doc.ParagraphStart(end);
            var starts = new List<int>();
            for (; ; p = doc.ParagraphStart(doc.ParagraphEnd(p) + 1))
            {
                starts.Add(p);
                if (p >= last || doc.ParagraphEnd(p) >= doc.Count) break;
            }

            // Work from the end so earlier positions stay valid.
            for (var k = starts.Count - 1; k >= 0; k--)
            {
                var at = starts[k];
                var j = at;
                while (j < doc.Count && doc[j].Kind == code.Kind) j++;
                if (j > at) doc.Delete(at, j - at);
                doc.Insert(at, code);
            }
        }
        finally { doc.EndGroup(); }
    }

    /// <summary>Applies a code over a selection and restores the previous value after it: [Font]x ... [Font]old.</summary>
    public static void SetOver(WpDocument doc, int start, int end, Func<TextState, Element> make, Func<TextState, Element> restore, string label)
    {
        if (start > end) (start, end) = (end, start);
        doc.BeginGroup(label);
        try
        {
            var before = doc.StateAt(start);
            var after = doc.StateAt(end);
            // The state at the end of the selection is what to restore, in case a code inside changes it.
            if (start != end) doc.Insert(end, restore(after));
            var wanted = make(before);
            for (var i = end - 1; i >= start; i--)
            {
                // A code of the same kind inside the selection would win over the new one. A font code can carry a size as well.
                var inside = doc[i];
                if (inside.Kind == wanted.Kind)
                {
                    if (inside is { Kind: CodeKind.Font, Value: > 0 }) doc.Replace(i, 1, [new Element(CodeKind.FontSize, inside.Value)], label);
                    else doc.Delete(i, 1);
                }
                else if (wanted.Kind == CodeKind.FontSize && inside is { Kind: CodeKind.Font, Value: > 0 })
                    doc.Replace(i, 1, [new Element(CodeKind.Font, 0, (inside.Data as RawCode)?.Label ?? inside.Data)], label);
            }

            doc.Insert(start, wanted);
        }
        finally { doc.EndGroup(); }
    }

    /// <summary>Sets the typeface over a selection.</summary>
    public static void SetFont(WpDocument doc, int start, int end, string name)
        => SetOver(doc, start, end, _ => new Element(CodeKind.Font, 0, name), s => new Element(CodeKind.Font, 0, s.FontName), "Font");

    /// <summary>Sets the size, in points, over a selection.</summary>
    public static void SetFontSize(WpDocument doc, int start, int end, double points)
        => SetOver(doc, start, end, _ => new Element(CodeKind.FontSize, (int)Math.Round(points * 100)),
            s => new Element(CodeKind.FontSize, (int)Math.Round(s.FontSize * 100)), "Font size");

    /// <summary>Sets the colour (0xRRGGBB) over a selection.</summary>
    public static void SetColor(WpDocument doc, int start, int end, int rgb)
        => SetOver(doc, start, end, _ => new Element(CodeKind.Color, rgb), s => new Element(CodeKind.Color, s.Color), "Color");
}
