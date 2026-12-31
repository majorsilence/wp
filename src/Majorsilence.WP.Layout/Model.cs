using Majorsilence.WP.Document;

namespace Majorsilence.WP.Layout;

/// <summary>What an <see cref="Atom"/> is.</summary>
public enum AtomKind : byte
{
    /// <summary>A run of non-space characters in one style.</summary>
    Word,
    /// <summary>One or more spaces.</summary>
    Space,
    /// <summary>A [Tab] or [-&gt;Indent] gap.</summary>
    Gap,
    /// <summary>An inline picture; <see cref="Atom.Picture"/> holds it.</summary>
    Picture,
    /// <summary>A horizontal rule.</summary>
    Rule,
    /// <summary>A text box; <see cref="Atom.BoxLines"/> holds its text.</summary>
    Box,
    /// <summary>An equation; <see cref="Atom.Equation"/> holds it.</summary>
    Equation,
    /// <summary>A form field; <see cref="Atom.Field"/> holds it.</summary>
    FormField,
}

/// <summary>The smallest drawn piece of a line: a word fragment, spaces or a tab gap, in one style.</summary>
public sealed class Atom
{
    internal int Shift;

    // For the gap a [Center] or [Flsh Rgt] code leaves: how what follows it on the line is placed.
    internal CodeKind? Pushes;

    /// <summary>Gets the first element index.</summary>
    public int Start { get => start + Shift; init => start = value; }

    private readonly int start;

    /// <summary>Gets the number of elements.</summary>
    public int Count { get; init; }

    /// <summary>Gets the kind.</summary>
    public AtomKind Kind { get; init; }

    /// <summary>Gets the text to draw (empty for gaps).</summary>
    public string Text { get; set; } = "";

    /// <summary>Gets the font.</summary>
    public FontSpec Font { get; init; }

    /// <summary>Gets the formatting state the atom is drawn in.</summary>
    public TextState State { get; init; } = new();

    /// <summary>Gets or sets the left edge from the start of the line, in points.</summary>
    public double X { get; set; }

    /// <summary>Gets or sets the width, in points.</summary>
    public double Width { get; set; }

    /// <summary>Gets the picture shown, for <see cref="AtomKind.Picture"/>.</summary>
    public PictureData? Picture { get; init; }

    /// <summary>Gets the equation shown, for <see cref="AtomKind.Equation"/>.</summary>
    public EquationBox? Equation { get; init; }

    /// <summary>Gets the form field shown, for <see cref="AtomKind.FormField"/>.</summary>
    public FormFieldBox? Field { get; init; }

    /// <summary>Gets the wrapped lines of a text box.</summary>
    public IReadOnlyList<string>? BoxLines { get; init; }

    /// <summary>Gets the width of a text box, in points; <see cref="Width"/> is the whole line.</summary>
    public double BoxWidth { get; init; }

    /// <summary>Gets how far a text box starts from the left of the line, in points.</summary>
    public double BoxOffset { get; init; }

    /// <summary>Gets the distance from the box's edge to its text, and the height of a text line, in points.</summary>
    public const double BoxPad = 4;

    /// <summary>Gets the height of a picture or rule above the baseline, in points.</summary>
    public double PictureHeight { get; init; }

    /// <summary>Gets the vertical shift of the baseline for superscript (negative, up) and subscript (positive).</summary>
    public double BaselineShift { get; init; }
}

/// <summary>One line of text.</summary>
public sealed class Line
{
    /// <summary>Makes a copy at another place, for header rows that repeat.</summary>
    internal Line Copy() => (Line)MemberwiseClone();

    /// <summary>Gets or sets the top of the table cell the line is in, on its page; with <see cref="AreaBottom"/>, where a click lands in it.</summary>
    public double AreaTop { get; set; }

    /// <summary>Gets or sets the bottom of the table cell the line is in, on its page; 0 outside tables.</summary>
    public double AreaBottom { get; set; }

    /// <summary>Gets or sets whether this is the empty line of a table cell that a joined cell covers, which clicks and the arrow keys pass by.</summary>
    public bool Covered { get; set; }

    /// <summary>Gets or sets the first element index of the line.</summary>
    public int Start { get; set; }

    /// <summary>Gets or sets the index after the last element of the line (including the [HRt] that ends it).</summary>
    public int End { get; set; }

    /// <summary>Gets the atoms.</summary>
    public List<Atom> Atoms { get; } = [];

    /// <summary>Gets or sets the left edge of the first atom from the text area's left edge, in points.</summary>
    public double Offset { get; set; }

    /// <summary>Gets or sets the line height, in points.</summary>
    public double Height { get; set; }

    /// <summary>Gets or sets the distance from the top of the line to its baseline, in points.</summary>
    public double Baseline { get; set; }

    /// <summary>Gets or sets the top of the line from the top of the page's text area, in points. Set by pagination.</summary>
    public double Top { get; set; }

    /// <summary>Gets or sets how far the block holding the line (a newspaper column or a table cell) is shifted right of the text area's left edge, in points. Set by pagination.</summary>
    public double BlockX { get; set; }

    /// <summary>Gets or sets the width of the block holding the line, in points. Set by pagination.</summary>
    public double BlockWidth { get; set; }

    /// <summary>Gets the pictures and text boxes that float from the top of this line.</summary>
    public IReadOnlyList<FloatingObject> Floats { get; set; } = [];

    /// <summary>Gets the line's left edge from the text area's left edge: the block's shift plus the line's own indent or alignment offset.</summary>
    public double Left => BlockX + Offset;

    /// <summary>Gets or sets the number of the page, from 0. Set by pagination.</summary>
    public int Page { get; set; }

    /// <summary>Gets or sets whether this ends its paragraph.</summary>
    public bool EndsParagraph { get; set; }

    /// <summary>Gets or sets the formatting in force at the start of the line.</summary>
    public TextState StartState { get; set; } = new();

    internal double[]? Caret;   // caret x for each element index Start..End, built on demand

    /// <summary>Gets or sets the paragraph this line belongs to (index into <see cref="DocumentLayout.Paragraphs"/>).</summary>
    public int Paragraph { get; set; }
}

/// <summary>A picture or text box that text runs beside.</summary>
/// <param name="Item">The picture or text box.</param>
/// <param name="X">The left edge from the left of the column, in points.</param>
/// <param name="Width">The width in points.</param>
/// <param name="Height">The height in points.</param>
/// <param name="Drop">How far below the top of its line it starts, in points; negative above it.</param>
/// <param name="TakesRoom">Whether the line goes to the next page when the object does not fit on this one.</param>
/// <param name="Box">For a text box, its wrapped text.</param>
public sealed record FloatingObject(IFloating Item, double X, double Width, double Height, double Drop = 0, bool TakesRoom = true, Atom? Box = null)
{
    /// <summary>Gets how far down the page's text area a band of pictures across the foot of the page starts, or null for an object text runs beside.</summary>
    public double? Band { get; init; }
}

/// <summary>Where lines beside a floating picture may go.</summary>
/// <param name="Left">Beside a picture at the left, where text may start, from the left of the column, in points; otherwise 0.</param>
/// <param name="Width">Beside a picture at the right, where text must end.</param>
/// <param name="Remaining">How far below the top of the next line the picture ends.</param>
/// <param name="Skip">How far below the top of the next line it starts; lines above it have the full width.</param>
public sealed record FloatArea(double Left, double Width, double Remaining, double Skip = 0);

/// <summary>The lines of one paragraph, from its first element up to and including its ending code.</summary>
public sealed class ParagraphLayout
{
    /// <summary>Gets or sets the first element index.</summary>
    public int Start { get; set; }

    /// <summary>Gets or sets the number of elements.</summary>
    public int Count { get; set; }

    /// <summary>Gets the lines.</summary>
    public List<Line> Lines { get; } = [];

    /// <summary>Gets or sets the formatting in force before the paragraph.</summary>
    public TextState StartState { get; set; } = new();

    /// <summary>Gets or sets the formatting in force after it.</summary>
    public TextState EndState { get; set; } = new();

    /// <summary>Gets or sets the index of the [Tbl Def] of the table the paragraph is in, or -1 outside tables.</summary>
    public int TableStart { get; set; } = -1;

    /// <summary>Gets or sets the table's own definition (joined cells, fills, header rows), or null.</summary>
    public TableData? TableDef { get; set; }

    /// <summary>Gets or sets the widths of the table's columns in points (null: equal).</summary>
    public double[]? TableWidths { get; set; }

    /// <summary>Gets or sets how the table's borders are drawn.</summary>
    public TableBorders TableBorders { get; set; }

    /// <summary>Gets or sets the table's number of columns.</summary>
    public int TableCols { get; set; }

    /// <summary>Gets or sets the table's number of rows.</summary>
    public int TableRows { get; set; }

    /// <summary>Gets or sets the number of the cell the paragraph is in, counted along each row then down, from 0.</summary>
    public int Cell { get; set; }

    /// <summary>Gets or sets whether the paragraph ends with a [Cell] code (the last paragraph of its cell).</summary>
    public bool EndsCell { get; set; }

    /// <summary>Gets or sets the number of newspaper columns the paragraph is set in.</summary>
    public int Columns { get; set; } = 1;

    /// <summary>Gets or sets the number of columns in force before the paragraph's own codes.</summary>
    public int StartColumns { get; set; } = 1;

    /// <summary>Gets or sets the number of columns in force after the paragraph.</summary>
    public int EndColumns { get; set; } = 1;

    /// <summary>Gets or sets the column definition in force before the paragraph, when its widths are unequal.</summary>
    public ColumnSettings? StartColumnSettings { get; set; }

    /// <summary>Gets or sets the column definition the paragraph is set in, when its widths are unequal.</summary>
    public ColumnSettings? ColumnSettings { get; set; }

    /// <summary>Gets or sets the column definition in force after the paragraph, when its widths are unequal.</summary>
    public ColumnSettings? EndColumnSettings { get; set; }

    /// <summary>Gets or sets which of the unequal columns the paragraph is in, counted by the column breaks before it.</summary>
    public int StartColumn { get; set; }

    /// <summary>Gets or sets which of the unequal columns the text after the paragraph is in.</summary>
    public int EndColumn { get; set; }

    /// <summary>Gets or sets the floating picture text runs beside at the start of the paragraph, or null.</summary>
    public FloatArea? StartFloat { get; set; }

    /// <summary>Gets or sets the floating picture still beside the text after the paragraph, or null.</summary>
    public FloatArea? EndFloat { get; set; }

    /// <summary>Gets or sets the tab settings in force before the paragraph; null for the document's own.</summary>
    public TabSettings? StartTabs { get; set; }

    /// <summary>Gets or sets the tab settings in force after the paragraph; null for the document's own.</summary>
    public TabSettings? EndTabs { get; set; }

    /// <summary>Gets or sets how much the margins in force before the paragraph take beyond the document's, at each side, in points.</summary>
    public (double Left, double Right) StartMargins { get; set; }

    /// <summary>Gets or sets the same after the paragraph.</summary>
    public (double Left, double Right) EndMargins { get; set; }

    /// <summary>Gets or sets whether the paragraph ends with a column break.</summary>
    public bool ColumnBreakAfter { get; set; }

    /// <summary>Gets or sets whether the paragraph ends with a hard page break.</summary>
    public bool PageBreakAfter { get; set; }
}

/// <summary>A page of laid-out lines.</summary>
public sealed class PageLayout
{
    /// <summary>Gets the lines on the page.</summary>
    public List<Line> Lines { get; } = [];

    /// <summary>Gets the endnote text placed on this page (after the last of the document's text), already wrapped.</summary>
    public List<EndnoteLine> EndnoteLines { get; } = [];

    /// <summary>Gets the table rows on this page, for drawing their borders.</summary>
    public List<TableRowBox> TableRows { get; } = [];

    /// <summary>Gets the lines of a table's header rows repeated at the top of this page (drawn, never edited or hit).</summary>
    public List<Line> RepeatedLines { get; } = [];

    /// <summary>Gets the footnote text on this page, already wrapped to the text width; the first line of each note starts with its number.</summary>
    public List<string> FootnoteLines { get; } = [];

    /// <summary>Gets the notes that have formatting or tables, laid out, by their place in <see cref="FootnoteLines"/>, where
    /// one stands for the whole note with its plain text. Positions in such a block are from its top left corner.</summary>
    public Dictionary<int, PageLayout> FootnoteBlocks { get; } = [];

    /// <summary>Gets the height in points of the entry at a place in <see cref="FootnoteLines"/>.</summary>
    public double FootnoteEntryHeight(int index) => FootnoteBlocks.TryGetValue(index, out var block) ? block.ContentHeight : DocumentLayout.NoteLineHeight;

    /// <summary>Gets the height the lines and table rows of this page take, in points.</summary>
    public double ContentHeight => Math.Max(Lines.Select(l => l.Top + l.Height).DefaultIfEmpty(0).Max(), TableRows.Select(r => r.Top + r.Height).DefaultIfEmpty(0).Max());

    /// <summary>Gets the height taken from the bottom of the text area by footnotes, separator included, in points. Zero when there are none.</summary>
    public double FootnoteHeight { get; set; }

    /// <summary>Gets the height at the foot of the text area that pictures placed there across the page keep text out of, in points.</summary>
    public double Reserved { get; set; }

    /// <summary>Gets how far below the document's top margin this page's text starts, in points; negative when its margin is smaller.</summary>
    public double TopShift { get; set; }

    /// <summary>Gets how much more of the text area this page's bottom margin takes than the document's, in points.</summary>
    public double BottomShift { get; set; }

    // Headers A and B and footers A and B that codes partway through the document have set for this page; a slot that no
    // code has reached shows the document's own, read when it is drawn.
    internal (bool Changed, HeaderFooter? Value)[] Heads { get; } = new (bool, HeaderFooter?)[4];

    private HeaderFooter? Head(int slot, HeaderFooter? own) => Heads[slot].Changed ? Heads[slot].Value : own;

    /// <summary>Gets the header of this page, numbered from 1: B on even pages when there is one, else A.</summary>
    public HeaderFooter? HeaderFor(int number, PageSetup setup) => (number % 2 == 0 ? Head(1, setup.HeaderB) : null) ?? Head(0, setup.Header);

    /// <summary>Gets the footer of this page.</summary>
    public HeaderFooter? FooterFor(int number, PageSetup setup) => (number % 2 == 0 ? Head(3, setup.FooterB) : null) ?? Head(2, setup.Footer);
}

/// <summary>One row of a table on a page: where to draw its borders. Points, from the text area's top-left corner.</summary>
/// <param name="Top">The top of the row.</param>
/// <param name="Height">The height of the row.</param>
/// <param name="X">The left edge of the table.</param>
/// <param name="CellWidth">The width of each cell.</param>
/// <param name="Cols">The number of cells.</param>
public readonly record struct TableRowBox(double Top, double Height, double X, double CellWidth, int Cols)
{
    /// <summary>Gets the width of each column when they differ, else null.</summary>
    public double[]? ColumnWidths { get; init; }

    /// <summary>Gets how the borders are drawn.</summary>
    public TableBorders Borders { get; init; }

    /// <summary>Gets the span of each cell of this row (1 plain, 0 covered by a joined cell), or null when none are joined.</summary>
    public int[]? Spans { get; init; }

    /// <summary>Gets which columns of this row belong to a cell that starts further up, so no line is drawn over them; null when none do.</summary>
    public bool[]? JoinedAbove { get; init; }

    /// <summary>Gets which columns of this row belong to a cell that goes on into the next row; null when none do.</summary>
    public bool[]? JoinedBelow { get; init; }

    /// <summary>Gets the fill (0xRRGGBB, -1 none) of each cell of this row, or null when none are filled.</summary>
    public int[]? Fill { get; init; }

    /// <summary>Gets whether this is the table's first row.</summary>
    public bool FirstRow { get; init; }

    /// <summary>Gets whether this is the table's last row.</summary>
    public bool LastRow { get; init; }

    /// <summary>Gets whether a line is drawn over the row: between rows only in a grid.</summary>
    public bool HasLineAbove => Borders == TableBorders.Grid || (Borders == TableBorders.Outside && FirstRow);

    /// <summary>Gets whether a line is drawn under the row.</summary>
    public bool HasLineBelow => Borders == TableBorders.Grid || (Borders == TableBorders.Outside && LastRow);

    /// <summary>Gets whether a vertical line is drawn at the boundary before a column (1 to Cols - 1).</summary>
    public bool HasLineBefore(int column) => Borders == TableBorders.Grid && (Spans is null || Spans[column] != 0);

    /// <summary>
    /// Gets the pieces of the line over the row (<paramref name="above"/>) or under it, as left and right edges from the text
    /// area: the whole width, less the columns where a cell is joined across the line.
    /// </summary>
    public IEnumerable<(double Left, double Right)> LineSegments(bool above)
    {
        var joined = above ? JoinedAbove : JoinedBelow;
        if (joined is null) { yield return (X, ColumnX(Cols)); yield break; }
        for (var c = 0; c < Cols; c++)
        {
            if (joined[c]) continue;
            var first = c;
            while (c + 1 < Cols && !joined[c + 1]) c++;
            yield return (first == 0 ? X : ColumnX(first), ColumnX(c + 1));
        }
    }

    /// <summary>Gets the left edge of a column, from the text area.</summary>
    public double ColumnX(int column) => X + (ColumnWidths is null ? column * CellWidth : ColumnWidths.Take(column).Sum());
}

/// <summary>Where an element index is in a table.</summary>
/// <param name="Start">The index of the table's [Tbl Def].</param>
/// <param name="Cols">The number of columns.</param>
/// <param name="Rows">The number of rows.</param>
/// <param name="Cell">The cell number, along each row then down, from 0.</param>
public readonly record struct TableCell(int Start, int Cols, int Rows, int Cell)
{
    /// <summary>Gets the row, from 0.</summary>
    public int Row => Cell / Math.Max(1, Cols);

    /// <summary>Gets the column, from 0.</summary>
    public int Column => Cell % Math.Max(1, Cols);
}

/// <summary>One line of the endnotes list on the last page(s): its text and where it sits.</summary>
/// <param name="Text">The line.</param>
/// <param name="Top">The top of the line, in points from the top of the text area.</param>
/// <param name="Block">A note with formatting or tables, laid out, which stands here in place of the line; or null.</param>
public readonly record struct EndnoteLine(string Text, double Top, PageLayout? Block = null);

/// <summary>Where the numbers and rules of pleading paper go, in points from the page's top-left corner.</summary>
/// <param name="Numbers">Each number, its left edge and its baseline.</param>
/// <param name="Rules">The vertical rules, which run the height of the page.</param>
/// <param name="Height">The height of the page.</param>
/// <param name="Font">The font of the numbers.</param>
public sealed record PleadingPaper(IReadOnlyList<(string Text, double X, double Baseline)> Numbers, IReadOnlyList<double> Rules, double Height, FontSpec Font);
