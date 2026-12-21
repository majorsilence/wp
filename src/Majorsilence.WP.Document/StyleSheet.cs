namespace Majorsilence.WP.Document;

/// <summary>The styles every new document starts with.</summary>
public static class StyleSheet
{
    /// <summary>Creates the built-in styles: Body, Title, Heading 1, Heading 2 and Quotation.</summary>
    public static SortedDictionary<string, TextState> Defaults()
    {
        TextState Make(double size, Justification j, double spacing, params int[] attributes)
        {
            var s = new TextState(TextState.DefaultFont, size) { Justification = j, LineSpacing = spacing };
            foreach (var a in attributes) s.Apply(Element.On(a));
            return s;
        }

        return new SortedDictionary<string, TextState>(StringComparer.OrdinalIgnoreCase)
        {
            ["Body"] = Make(12, Justification.Left, 1.0),
            ["Title"] = Make(20, Justification.Center, 1.0, Attr.Bold),
            ["Heading 1"] = Make(16, Justification.Left, 1.0, Attr.Bold),
            ["Heading 2"] = Make(13, Justification.Left, 1.0, Attr.Bold, Attr.Italic),
            ["Quotation"] = Make(11, Justification.Full, 1.0, Attr.Italic),
        };
    }
}
