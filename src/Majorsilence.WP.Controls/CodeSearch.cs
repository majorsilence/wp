using Majorsilence.WP.Document;

namespace Majorsilence.WP.Controls;

/// <summary>A kind of code that can be searched for: an attribute (both its on and off codes) or a single kind of code.</summary>
/// <param name="Label">What the user sees.</param>
/// <param name="Kind">The code kind, ignored for attributes.</param>
/// <param name="Attribute">For an attribute, its number (see <see cref="Attr"/>); otherwise null.</param>
public sealed record CodeSpec(string Label, CodeKind Kind, int? Attribute = null)
{
    /// <summary>Gets whether the element is a code of this kind.</summary>
    public bool Matches(Element e) => Attribute is { } a ? e.Kind is CodeKind.AttrOn or CodeKind.AttrOff && e.Value == a : e.Kind == Kind;

    /// <summary>Returns the element that should stand where <paramref name="old"/> (a match of this spec) was, for <paramref name="with"/>.</summary>
    public static Element ReplacementFor(Element old, CodeSpec with)
        => with.Attribute is { } b ? new Element(old.Kind, b) : new Element(with.Kind, old.Value, old.Data);

    /// <summary>Gets whether this code can be replaced by <paramref name="other"/>: attribute for attribute, or [Tab] for [-&gt;Indent] and back.</summary>
    public bool CanReplaceWith(CodeSpec other)
        => this != other && ((Attribute is not null && other.Attribute is not null)
            || (Kind is CodeKind.Tab or CodeKind.Indent && other.Attribute is null && other.Kind is CodeKind.Tab or CodeKind.Indent));
}

/// <summary>The codes Find Code offers, in the order of the Reveal Codes names.</summary>
public static class CodeSearch
{
    /// <summary>The searchable codes. Table structure codes are left out: they cannot be removed one by one.</summary>
    public static readonly IReadOnlyList<CodeSpec> Codes =
    [
        new("Bold", CodeKind.AttrOn, Attr.Bold),
        new("Italic", CodeKind.AttrOn, Attr.Italic),
        new("Underline", CodeKind.AttrOn, Attr.Underline),
        new("Double Underline", CodeKind.AttrOn, Attr.DoubleUnderline),
        new("Strikeout", CodeKind.AttrOn, Attr.Strikeout),
        new("Superscript", CodeKind.AttrOn, Attr.Superscript),
        new("Subscript", CodeKind.AttrOn, Attr.Subscript),
        new("Small Caps", CodeKind.AttrOn, Attr.SmallCaps),
        new("Redline", CodeKind.AttrOn, Attr.Redline),
        new("Tab", CodeKind.Tab),
        new("Indent", CodeKind.Indent),
        new("Back Tab", CodeKind.BackTab),
        new("Center", CodeKind.Center),
        new("Flush Right", CodeKind.FlushRight),
        new("Hard Page", CodeKind.HardPage),
        new("Column Break", CodeKind.ColumnBreak),
        new("Columns", CodeKind.Columns),
        new("Justification", CodeKind.Justification),
        new("Line Spacing", CodeKind.LineSpacing),
        new("Font", CodeKind.Font),
        new("Font Size", CodeKind.FontSize),
        new("Color", CodeKind.Color),
        new("Footnote / Endnote", CodeKind.Footnote),
        new("Image", CodeKind.Picture),
        new("Equation", CodeKind.Equation),
        new("Form Field", CodeKind.FormField),
        new("Horizontal Line", CodeKind.HorizontalLine),
        new("Outline Number", CodeKind.ParaNumber),
        new("Mark (contents, citation)", CodeKind.Mark),
    ];

    /// <summary>Finds the next element matching the spec at or after <paramref name="from"/> (wrapping once), or before it going backwards. Returns -1 for none.</summary>
    public static int Find(WpDocument doc, CodeSpec spec, int from, bool backwards)
    {
        var n = doc.Count;
        if (n == 0) return -1;
        for (var k = 0; k < n; k++)
        {
            var i = backwards ? ((from - 1 - k) % n + n) % n : (from + k) % n;
            if (spec.Matches(doc[i])) return i;
        }

        return -1;
    }

    /// <summary>Removes (with null) or replaces every match of the spec. Returns how many codes changed.</summary>
    public static int ReplaceAll(WpDocument doc, CodeSpec find, CodeSpec? with)
    {
        if (with is not null && !find.CanReplaceWith(with)) return 0;
        var count = 0;
        doc.BeginGroup(with is null ? "Delete codes" : "Replace codes");
        try
        {
            for (var i = doc.Count - 1; i >= 0; i--)
            {
                if (!find.Matches(doc[i])) continue;
                if (with is null) doc.Delete(i, 1);
                else doc.Replace(i, 1, [CodeSpec.ReplacementFor(doc[i], with)], "Replace code", false);
                count++;
            }
        }
        finally { doc.EndGroup(); }
        return count;
    }
}
