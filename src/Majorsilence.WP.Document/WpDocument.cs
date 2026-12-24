using System.Globalization;
using System.Text;

namespace Majorsilence.WP.Document;

/// <summary>What happened in a <see cref="WpDocument.Changed"/> notification.</summary>
public readonly record struct DocumentChange(int Index, int Removed, int Inserted);

/// <summary>
/// A document: a flat list of characters and codes plus page setup. All editing goes through <see cref="Insert(int, Element, bool)"/>,
/// <see cref="Delete"/> and <see cref="Replace"/>, which record undo steps and raise <see cref="Changed"/>. A position is an
/// index between elements: 0 is before the first, <see cref="Count"/> after the last.
/// </summary>
public sealed class WpDocument
{
    // A change to the elements, or (with Back and Again) to something beside them, such as the page setup.
    private sealed record Op(int Index, Element[] Removed, Element[] Inserted, Action? Back = null, Action? Again = null);

    private sealed class Step(string label)
    {
        public string Label { get; } = label;
        public List<Op> Ops { get; } = [];
        public bool Typing { get; set; }
    }

    private readonly List<Element> elements = [];
    private readonly List<Step> undo = [];
    private readonly List<Step> redo = [];
    private Step? open;
    private int groupDepth;

    /// <summary>Raised after every change, including undo and redo.</summary>
    public event Action<DocumentChange>? Changed;

    /// <summary>Gets the number of elements (characters and codes).</summary>
    public int Count => elements.Count;

    /// <summary>Gets an element.</summary>
    public Element this[int index] => elements[index];

    /// <summary>Gets or sets the paper size and margins.</summary>
    public PageSetup Page { get; set; } = new();

    /// <summary>Gets or sets the typeface a new paragraph starts with.</summary>
    public string InitialFontName { get; set; } = TextState.DefaultFont;

    /// <summary>Gets or sets the size, in points, text starts with.</summary>
    public double InitialFontSize { get; set; } = TextState.DefaultSize;

    /// <summary>Gets or sets whether the document has changed since it was last saved or loaded.</summary>
    public bool Modified { get; set; }

    /// <summary>Gets or sets the path the document was loaded from or saved to.</summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Gets or sets format-specific bytes kept so a file saves back losslessly (for WordPerfect 6, everything before the
    /// document body: header, index and prefix packets).
    /// </summary>
    public byte[]? Preserved { get; set; }

    /// <summary>Gets whether there is something to undo.</summary>
    public bool CanUndo => undo.Count > 0 || open is { Ops.Count: > 0 };

    /// <summary>Gets whether there is something to redo.</summary>
    public bool CanRedo => redo.Count > 0;

    /// <summary>Gets the label of the step that would be undone, or null.</summary>
    public string? UndoLabel => undo.Count > 0 ? undo[^1].Label : null;

    /// <summary>Creates an empty document.</summary>
    public WpDocument() { }

    /// <summary>Creates a document from text; line breaks become [HRt].</summary>
    public static WpDocument FromText(string text)
    {
        var d = new WpDocument();
        d.elements.AddRange(ToElements(text));
        return d;
    }

    /// <summary>Converts text to elements; <c>\n</c> (and <c>\r\n</c>) become [HRt] and tabs become [Tab].</summary>
    public static IEnumerable<Element> ToElements(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                yield return Element.HRt;
            }
            else if (c == '\n') yield return Element.HRt;
            else if (c == '\t') yield return Element.Tab;
            else if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                yield return Element.Char(char.ConvertToUtf32(c, text[++i]));
            }
            else if (c >= ' ' || c == '\u00a0') yield return Element.Char(c);
        }
    }

    /// <summary>Loads elements without recording undo or marking the document modified (for file readers).</summary>
    public void Load(IEnumerable<Element> items)
    {
        elements.Clear();
        elements.AddRange(items);
        undo.Clear();
        redo.Clear();
        Modified = false;
        Changed?.Invoke(new DocumentChange(0, 0, elements.Count));
    }

    /// <summary>Gets a copy of a range.</summary>
    public Element[] Slice(int index, int count) => elements.GetRange(index, count).ToArray();

    /// <summary>Gets the document as plain text: characters as themselves, [HRt] as newline, [Tab] as tab, other codes dropped.</summary>
    public string GetText() => GetText(0, Count);

    /// <summary>Gets a range as plain text (see <see cref="GetText()"/>).</summary>
    public string GetText(int index, int count)
    {
        var sb = new StringBuilder();
        for (var i = index; i < index + count && i < elements.Count; i++)
        {
            var e = elements[i];
            switch (e.Kind)
            {
                case CodeKind.Char when e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF):
                    sb.Append(char.ConvertFromUtf32(e.Value));
                    break;
                case CodeKind.HardReturn: sb.Append('\n'); break;
                case CodeKind.Cell: sb.Append('\t'); break;
                case CodeKind.HardPage: sb.Append('\f'); break;
                case CodeKind.ColumnBreak: sb.Append('\n'); break;
                case CodeKind.Tab or CodeKind.Center or CodeKind.FlushRight: sb.Append('\t'); break;
                case CodeKind.SoftReturn: sb.Append(' '); break;
            }
        }

        return sb.ToString();
    }

    // ---- editing ---------------------------------------------------------------------------------------------------

    /// <summary>Starts a group: every edit until the matching <see cref="EndGroup"/> is one undo step.</summary>
    public void BeginGroup(string label)
    {
        if (groupDepth++ == 0) open = new Step(label);
    }

    /// <summary>Ends a group started with <see cref="BeginGroup"/>.</summary>
    public void EndGroup()
    {
        if (--groupDepth > 0) return;
        groupDepth = 0;
        if (open is { Ops.Count: > 0 } step) undo.Add(step);
        open = null;
    }

    /// <summary>Inserts elements at a position. <paramref name="typing"/> lets consecutive typing share one undo step.</summary>
    public void Insert(int index, IEnumerable<Element> items, bool typing = false)
        => Replace(index, 0, items as Element[] ?? items.ToArray(), typing ? "Typing" : "Insert", typing);

    /// <summary>Inserts one element.</summary>
    public void Insert(int index, Element item, bool typing = false) => Insert(index, [item], typing);

    /// <summary>Inserts text (see <see cref="ToElements"/>).</summary>
    public void InsertText(int index, string text, bool typing = false) => Insert(index, ToElements(text).ToArray(), typing);

    /// <summary>Deletes a range.</summary>
    public void Delete(int index, int count) => Replace(index, count, [], "Delete", false);

    /// <summary>Replaces a range with new elements as one edit.</summary>
    public void Replace(int index, int count, Element[] items, string label = "Replace", bool typing = false)
    {
        if (index < 0 || count < 0 || index + count > elements.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (count == 0 && items.Length == 0) return;

        var removed = elements.GetRange(index, count).ToArray();
        elements.RemoveRange(index, count);
        elements.InsertRange(index, items);
        Modified = true;

        var op = new Op(index, removed, items);
        if (open is not null) open.Ops.Add(op);
        else
        {
            if (typing && undo.Count > 0 && undo[^1] is { Typing: true } last && last.Ops[^1] is { Removed.Length: 0 } prev
                && prev.Index + prev.Inserted.Length == index && count == 0 && redo.Count == 0)
            {
                last.Ops.Add(op);   // keep typing in one undo step
            }
            else
            {
                var step = new Step(label) { Typing = typing && count == 0 };
                step.Ops.Add(op);
                undo.Add(step);
            }
        }

        redo.Clear();
        Changed?.Invoke(new DocumentChange(index, count, items.Length));
    }

    /// <summary>Changes the paper, margins, columns or tab stops as one undo step. Returns false when nothing would differ.</summary>
    /// <param name="label">What the step is called.</param>
    /// <param name="change">The change, made to a copy of the setup.</param>
    public bool ChangePage(string label, Action<PageSetup> change)
    {
        var before = PageLook.Of(Page);
        var draft = Page.Clone();
        change(draft);
        var after = PageLook.Of(draft) with { Edited = true };
        if (after with { Edited = before.Edited } == before) return false;
        Record(label, () => after.Apply(Page), () => before.Apply(Page), true);
        return true;
    }

    /// <summary>Adds, changes or (with null) removes a named style as one undo step.</summary>
    public void SetStyle(string name, TextState? style)
    {
        var before = Styles.GetValueOrDefault(name);
        if (before is null && style is null) return;
        var after = style?.Clone();
        void Put(TextState? value)
        {
            if (value is null) Styles.Remove(name);
            else Styles[name] = value;
        }

        // Styles are not saved in any file, so this alone leaves nothing to save.
        Record(after is null ? "Delete style" : "Save style", () => Put(after), () => Put(before), false);
    }

    private void Record(string label, Action again, Action back, bool modifies)
    {
        again();
        if (modifies) Modified = true;
        var op = new Op(0, [], [], back, again);
        if (open is not null) open.Ops.Add(op);
        else
        {
            var step = new Step(label);
            step.Ops.Add(op);
            undo.Add(step);
        }

        redo.Clear();
        Changed?.Invoke(new DocumentChange(0, Count, Count));
    }

    // The parts of the page setup that are changed by steps that can be undone. Headers and footers are not among them,
    // so undoing a margin leaves them alone.
    private sealed record PageLook(double Width, double Height, double Left, double Right, double Top, double Bottom,
        int Columns, double ColumnGap, double TabInterval, string Stops, int PleadingLines, bool Edited)
    {
        public static PageLook Of(PageSetup p) => new(p.Width, p.Height, p.Left, p.Right, p.Top, p.Bottom, p.Columns, p.ColumnGap,
            p.TabInterval, string.Join(';', p.TabStops.Select(t => t.ToString("R", CultureInfo.InvariantCulture))), p.PleadingLines, p.Edited);

        public void Apply(PageSetup p)
        {
            (p.Width, p.Height, p.Left, p.Right, p.Top, p.Bottom) = (Width, Height, Left, Right, Top, Bottom);
            (p.Columns, p.ColumnGap, p.TabInterval, p.PleadingLines, p.Edited) = (Columns, ColumnGap, TabInterval, PleadingLines, Edited);
            p.TabStops.Clear();
            p.TabStops.AddRange(Stops.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(t => double.Parse(t, CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>Undoes the last step. Returns the position the caret should go to, or -1 when there was nothing to undo.</summary>
    public int Undo()
    {
        if (undo.Count == 0) return -1;
        var step = undo[^1];
        undo.RemoveAt(undo.Count - 1);
        var caret = 0;
        for (var i = step.Ops.Count - 1; i >= 0; i--)
        {
            var op = step.Ops[i];
            if (op.Back is { } back)
            {
                back();
                caret = -1;
                Changed?.Invoke(new DocumentChange(0, Count, Count));
                continue;
            }

            elements.RemoveRange(op.Index, op.Inserted.Length);
            elements.InsertRange(op.Index, op.Removed);
            caret = op.Index + op.Removed.Length;
            Changed?.Invoke(new DocumentChange(op.Index, op.Inserted.Length, op.Removed.Length));
        }

        redo.Add(step);
        Modified = true;
        return caret;
    }

    /// <summary>Redoes the last undone step. Returns the caret position, or -1 when there was nothing to redo.</summary>
    public int Redo()
    {
        if (redo.Count == 0) return -1;
        var step = redo[^1];
        redo.RemoveAt(redo.Count - 1);
        var caret = 0;
        foreach (var op in step.Ops)
        {
            if (op.Again is { } again)
            {
                again();
                caret = -1;
                Changed?.Invoke(new DocumentChange(0, Count, Count));
                continue;
            }

            elements.RemoveRange(op.Index, op.Removed.Length);
            elements.InsertRange(op.Index, op.Inserted);
            caret = op.Index + op.Inserted.Length;
            Changed?.Invoke(new DocumentChange(op.Index, op.Removed.Length, op.Inserted.Length));
        }

        undo.Add(step);
        Modified = true;
        return caret;
    }

    // ---- structure -------------------------------------------------------------------------------------------------

    /// <summary>
    /// Gets the named paragraph styles: a name and the formatting it sets. Applying one copies its formatting onto the paragraphs
    /// (it is not a live link), and the styles are not saved in any file format yet.
    /// </summary>
    public SortedDictionary<string, TextState> Styles { get; } = StyleSheet.Defaults();

    /// <summary>Gets the formatting in force at a position: everything before it, replayed.</summary>
    public TextState StateAt(int index)
    {
        var s = new TextState(InitialFontName, InitialFontSize);
        for (var i = 0; i < index && i < elements.Count; i++) s.Apply(elements[i]);
        return s;
    }

    /// <summary>Gets the position just after the [HRt] before <paramref name="index"/>: where its paragraph starts.</summary>
    public int ParagraphStart(int index)
    {
        for (var i = Math.Min(index, elements.Count) - 1; i >= 0; i--)
            if (elements[i].EndsParagraph) return i + 1;
        return 0;
    }

    /// <summary>Gets the position of the [HRt] that ends the paragraph holding <paramref name="index"/>, or <see cref="Count"/>.</summary>
    public int ParagraphEnd(int index)
    {
        for (var i = Math.Max(index, 0); i < elements.Count; i++)
            if (elements[i].EndsParagraph) return i;
        return elements.Count;
    }

    /// <summary>
    /// Finds the code that pairs with the attribute code at <paramref name="index"/> (the matching off for an on, and the
    /// reverse), or -1 when unmatched.
    /// </summary>
    public int FindPair(int index)
    {
        var e = elements[index];
        if (e.Kind == CodeKind.AttrOn)
        {
            var depth = 0;
            for (var i = index + 1; i < elements.Count; i++)
            {
                if (elements[i].Kind == CodeKind.AttrOn && elements[i].Value == e.Value) depth++;
                else if (elements[i].Kind == CodeKind.AttrOff && elements[i].Value == e.Value && depth-- == 0) return i;
            }
        }
        else if (e.Kind == CodeKind.AttrOff)
        {
            var depth = 0;
            for (var i = index - 1; i >= 0; i--)
            {
                if (elements[i].Kind == CodeKind.AttrOff && elements[i].Value == e.Value) depth++;
                else if (elements[i].Kind == CodeKind.AttrOn && elements[i].Value == e.Value && depth-- == 0) return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Deletes the code at <paramref name="index"/> and, for an attribute code, its partner too, as WordPerfect does when a
    /// code is dragged out of Reveal Codes.
    /// </summary>
    public void DeleteCode(int index)
    {
        BeginGroup("Delete code");
        try
        {
            var pair = elements[index].Kind is CodeKind.AttrOn or CodeKind.AttrOff ? FindPair(index) : -1;
            if (pair > index) { Delete(pair, 1); Delete(index, 1); }
            else
            {
                Delete(index, 1);
                if (pair >= 0) Delete(pair, 1);
            }
        }
        finally { EndGroup(); }
    }
}
