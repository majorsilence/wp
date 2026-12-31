namespace Majorsilence.WP.Document;

/// <summary>What an <see cref="Element"/> is. Everything except <see cref="Char"/> is a WordPerfect "code".</summary>
public enum CodeKind : byte
{
    /// <summary>A character; <see cref="Element.Value"/> is the Unicode code point.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Reads best as CodeKind.Char")]
    Char,
    /// <summary>Turns a character attribute on; Value is an <see cref="Attr"/> number.</summary>
    AttrOn,
    /// <summary>Turns a character attribute off; Value is an <see cref="Attr"/> number.</summary>
    AttrOff,
    /// <summary>[HRt] ends a paragraph.</summary>
    HardReturn,
    /// <summary>[SRt] a line break the formatter inserted (kept when read from a file).</summary>
    SoftReturn,
    /// <summary>[HPg] a page break.</summary>
    HardPage,
    /// <summary>[Tab] moves to the next tab stop.</summary>
    Tab,
    /// <summary>[-&gt;Indent] indents the paragraph to the next tab stop.</summary>
    Indent,
    /// <summary>[-&gt;Indent&lt;-] indents both margins.</summary>
    IndentBoth,
    /// <summary>[Just] paragraph justification; Value is a <see cref="Justification"/>.</summary>
    Justification,
    /// <summary>[Ln Spacing] line spacing; Value is the spacing times 100 (150 = one and a half lines).</summary>
    LineSpacing,
    /// <summary>[Font] a typeface; Data is the name (a string, or a <see cref="RawCode"/> whose label is the name). A non-zero Value also sets the size, in points times 100.</summary>
    Font,
    /// <summary>[Font Size] a size; Value is the size in points times 100.</summary>
    FontSize,
    /// <summary>[Color] text colour; Value is 0xRRGGBB.</summary>
    Color,
    /// <summary>A code this program does not interpret. It is kept, shown in Reveal Codes and written back unchanged.</summary>
    Unknown,
    /// <summary>[Footnote] a footnote reference; Data is the note's text. The number is worked out by layout.</summary>
    Footnote,
    /// <summary>[Tbl Def] starts a table; it is the first code of the first cell. Value is the number of columns, Data the number of rows (an int).</summary>
    TableStart,
    /// <summary>[Cell] ends a table cell, as [HRt] ends a paragraph. Cells run along each row, then down.</summary>
    Cell,
    /// <summary>[Image] a picture; Data is a <see cref="PictureData"/>. A Value of 0 is in the line of text; 1, 2 or 3 floats
    /// it at the left, centre or right of its paragraph.</summary>
    Picture,
    /// <summary>[HLine] a horizontal rule across the line.</summary>
    HorizontalLine,
    /// <summary>[Para Num] an outline number at the start of a paragraph; Value is the level (1 to 5). Layout works out the number.</summary>
    ParaNumber,
    /// <summary>[Text Box] a bordered box of text, on a line of its own or with text beside it; Value is the alignment (0 left, 1 centre, 2 right) and Data is a <see cref="TextBoxData"/>.</summary>
    TextBox,
    /// <summary>[Center] centres the text that follows on its line.</summary>
    Center,
    /// <summary>[Flsh Rgt] puts the text that follows against the right margin.</summary>
    FlushRight,
    /// <summary>[Back Tab] moves back to the previous tab stop; after [-&gt;Indent] it makes a hanging indent.</summary>
    BackTab,
    /// <summary>[Columns] changes the number of newspaper columns from here on; Value is the number (1 turns them off).</summary>
    Columns,
    /// <summary>[HCol] ends a paragraph and goes on at the top of the next column.</summary>
    ColumnBreak,
    /// <summary>[Tab Set] changes the tab stops from here on; Data is a <see cref="TabSettings"/>.</summary>
    TabSet,
    /// <summary>[Mark] marks text for a generated table, or where such a table starts or ends; Data is a <see cref="MarkData"/>. It has no width.</summary>
    Mark,
    /// <summary>[Equation] an equation in the line of text; Data is an <see cref="EquationData"/>.</summary>
    Equation,
    /// <summary>[Form Field] a field to fill in; Data is a <see cref="FormFieldData"/>.</summary>
    FormField,
    /// <summary>[Lft Mar] and the like change a margin from here on; Data is a <see cref="MarginChange"/>.</summary>
    Margins,
    /// <summary>[Header A] and the like change a header or footer partway through; Data is a <see cref="HeaderChange"/>.</summary>
    HeaderChange,
}

/// <summary>Paragraph justification, numbered as WordPerfect numbers it.</summary>
public enum Justification
{
    /// <summary>Flush left.</summary>
    Left = 0,
    /// <summary>Justified, except the last line.</summary>
    Full = 1,
    /// <summary>Centred.</summary>
    Center = 2,
    /// <summary>Flush right.</summary>
    Right = 3,
    /// <summary>Justified, including the last line.</summary>
    FullAllLines = 4,
}

/// <summary>Character attribute numbers, as WordPerfect 6 numbers them.</summary>
public static class Attr
{
    /// <summary>Extra large.</summary>
    public const int ExtraLarge = 0;
    /// <summary>Very large.</summary>
    public const int VeryLarge = 1;
    /// <summary>Large.</summary>
    public const int Large = 2;
    /// <summary>Small print.</summary>
    public const int Small = 3;
    /// <summary>Fine print.</summary>
    public const int Fine = 4;
    /// <summary>Superscript.</summary>
    public const int Superscript = 5;
    /// <summary>Subscript.</summary>
    public const int Subscript = 6;
    /// <summary>Outline.</summary>
    public const int Outline = 7;
    /// <summary>Italics.</summary>
    public const int Italic = 8;
    /// <summary>Shadow.</summary>
    public const int Shadow = 9;
    /// <summary>Redline.</summary>
    public const int Redline = 10;
    /// <summary>Double underline.</summary>
    public const int DoubleUnderline = 11;
    /// <summary>Bold.</summary>
    public const int Bold = 12;
    /// <summary>Strikeout.</summary>
    public const int Strikeout = 13;
    /// <summary>Underline.</summary>
    public const int Underline = 14;
    /// <summary>Small caps.</summary>
    public const int SmallCaps = 15;
    /// <summary>Blink.</summary>
    public const int Blink = 16;

    /// <summary>The number of attributes WordPerfect has; file formats hold only these.</summary>
    public const int Count = 17;

    /// <summary>Marked for redaction (see <see cref="Redaction"/>). This program's own: no file format saves it.</summary>
    public const int Redact = 17;

    private static readonly string[] Names =
    [
        "Ext Large", "Very Large", "Large", "Small", "Fine", "Suprscpt", "Subscpt", "Outln", "Italc", "Shadw", "Redln",
        "Dbl Und", "Bold", "StkOut", "Und", "Sm Cap", "Blink", "Redact",
    ];

    /// <summary>Gets the name Reveal Codes shows for an attribute, e.g. <c>Bold</c>, <c>Und</c>.</summary>
    public static string Name(int attribute) => (uint)attribute < Names.Length ? Names[attribute] : "Attr" + attribute;
}

/// <summary>
/// The original bytes of a code read from a file, plus the name Reveal Codes shows for codes this program does not
/// interpret. The file writer puts <paramref name="Bytes"/> back unchanged.
/// </summary>
/// <param name="Label">The Reveal Codes name, or null to use the element's own.</param>
/// <param name="Bytes">The bytes as they were in the file.</param>
public sealed record RawCode(string? Label, byte[] Bytes);

/// <summary>The data of a table start code: the number of rows and, for a table read from a file, the file's own bytes for the definition and the first cell.</summary>
public sealed record TableData(int Rows, byte[]? Raw, double[]? Widths = null, TableBorders Borders = TableBorders.Grid,
    int[]? Spans = null, int[]? Fill = null, int HeaderRows = 0, int[]? RowSpans = null)
{
    /// <summary>
    /// Gets how many columns the cell at an index (counted along each row then down) spans: 1 for a plain cell, 0 for one that
    /// a joined cell before it covers. Under a cell that is joined down the rows, the first column of each row below says the
    /// same width again.
    /// </summary>
    public int SpanOf(int cell) => Spans is not null && cell >= 0 && cell < Spans.Length ? Spans[cell] : 1;

    /// <summary>Gets how many rows the cell at an index spans: 1 for a plain cell, 0 for each one a joined cell above it covers.</summary>
    public int RowSpanOf(int cell) => RowSpans is not null && cell >= 0 && cell < RowSpans.Length ? RowSpans[cell] : 1;

    /// <summary>Gets whether a cell is part of a joined cell that starts to its left or above it.</summary>
    public bool IsCovered(int cell) => SpanOf(cell) == 0 || RowSpanOf(cell) == 0;

    /// <summary>Gets the cell that covers a cell, or the cell itself when none does.</summary>
    public int LeadOf(int cell, int columns)
    {
        while (cell >= columns && RowSpanOf(cell) == 0) cell -= columns;
        while (cell % columns > 0 && SpanOf(cell) == 0) cell--;
        return cell;
    }

    /// <summary>
    /// Joins a cell, already as wide as it is to be, with the ones under it, in arrays of spans for a whole table. Rows the
    /// table does not have are left out.
    /// </summary>
    public static void JoinDown(int[] spans, int[] rowSpans, int columns, int cell, int rows)
    {
        rows = Math.Min(rows, (spans.Length / columns) - (cell / columns));
        if (rows < 2) return;
        var width = Math.Clamp(spans[cell], 1, columns - (cell % columns));
        rowSpans[cell] = rows;
        for (var r = 1; r < rows; r++)
            for (var c = 0; c < width; c++)
            {
                spans[cell + (r * columns) + c] = c == 0 ? width : 0;
                rowSpans[cell + (r * columns) + c] = 0;
            }
    }

    /// <summary>Gets the fill colour (0xRRGGBB) of a cell, or -1 for none.</summary>
    public int FillOf(int cell) => Fill is not null && cell >= 0 && cell < Fill.Length ? Fill[cell] : -1;
}

/// <summary>The part of a table a change applies to.</summary>
public enum TableScope
{
    /// <summary>The cell at the caret.</summary>
    Cell,
    /// <summary>Its row.</summary>
    Row,
    /// <summary>Its column.</summary>
    Column,
    /// <summary>The whole table.</summary>
    Table,
}

/// <summary>Which borders a table is drawn with.</summary>
public enum TableBorders
{
    /// <summary>Lines round every cell.</summary>
    Grid,
    /// <summary>A line round the whole table only.</summary>
    Outside,
    /// <summary>No lines.</summary>
    None,
}

/// <summary>The data of a note code read from a file: the note's text and the file's own bytes for the code.</summary>
public sealed record NoteData(string Text, byte[]? Raw)
{
    /// <summary>Gets the note's characters and codes when it has formatting or tables to show, else null.</summary>
    public IReadOnlyList<Element>? Content { get; init; }
}

/// <summary>Columns of unequal widths, as a [Columns] code defines them.</summary>
/// <param name="Widths">The width of each column, in inches.</param>
/// <param name="Gaps">The space after each column but the last, in inches.</param>
/// <param name="Raw">The code as it is in the file, or null to have it written afresh.</param>
public sealed record ColumnSettings(IReadOnlyList<double> Widths, IReadOnlyList<double> Gaps, byte[]? Raw)
{
    /// <summary>
    /// Gets whether the columns are parallel: a column break goes to the next column of the same row, and after the last
    /// one to the first column again, below the longest. Newspaper columns instead fill one after the other.
    /// </summary>
    public bool Parallel { get; init; }
}

/// <summary>Margins set partway through a document, in inches from the paper's edges; null leaves a margin as it is.</summary>
/// <param name="Left">The left margin.</param>
/// <param name="Right">The right margin.</param>
/// <param name="Top">The top margin, from the page this is at the top of.</param>
/// <param name="Bottom">The bottom margin.</param>
/// <param name="Raw">The file's own bytes for the code, or null to have it written afresh.</param>
public sealed record MarginChange(double? Left, double? Right, double? Top, double? Bottom, byte[]? Raw)
{
    internal string Label => Left is not null ? "Lft Mar" : Right is not null ? "Rgt Mar" : Top is not null ? "Top Mar" : "Bot Mar";
}

/// <summary>A header or footer defined or discontinued partway through a document.</summary>
/// <param name="Slot">0 header A, 1 header B, 2 footer A, 3 footer B.</param>
/// <param name="Value">The new one, or null when it is discontinued.</param>
/// <param name="Raw">The file's own bytes for the code, or null to have it written afresh.</param>
public sealed record HeaderChange(int Slot, HeaderFooter? Value, byte[]? Raw)
{
    internal string Label => Slot switch { 0 => "Header A", 1 => "Header B", 2 => "Footer A", _ => "Footer B" };

    // The first header or footer a code gives a slot, for formats that are written with one of each.
    internal static HeaderFooter? First(WpDocument doc, int slot)
        => Enumerable.Range(0, doc.Count).Select(i => doc[i].Data).OfType<HeaderChange>().FirstOrDefault(h => h.Slot == slot && h.Value is not null)?.Value;
}

/// <summary>Tab stops set partway through a document.</summary>
/// <param name="Interval">The spacing, in inches, of the stops past the last one.</param>
/// <param name="Stops">The stops set one by one, in inches from the left margin, in order.</param>
/// <param name="Raw">The file's own bytes for the code, or null to have it written afresh.</param>
public sealed record TabSettings(double Interval, IReadOnlyList<TabStop> Stops, byte[]? Raw);

/// <summary>The text of a text box and its width in inches.</summary>
public sealed record TextBoxData(string Text, double Width) : IFloating
{
    /// <summary>Gets whether the paragraph's text runs beside the box; otherwise the box has a line of its own.</summary>
    public bool Floating { get; init; }

    /// <inheritdoc />
    public double FloatOffset { get; init; }

    /// <inheritdoc />
    public double FloatDrop { get; init; }

    /// <inheritdoc />
    public double? PageTop { get; init; }

    internal TextBoxData At(FloatPlace place) => this with { Floating = place.Side > 0, FloatOffset = place.Offset, FloatDrop = place.Drop, PageTop = place.PageTop };

    // About how high the box is, in points, for files that want to know: only the layout can say how the lines break.
    internal double EstimateHeight(double fontSize)
        => 8 + 1.2 * fontSize * Text.Split('\n').Sum(line => Math.Max(1, Math.Ceiling(line.Length * fontSize * 0.5 / Math.Max(18, Width * 72 - 8))));

    // The box code this was read from in a WordPerfect 6 file; editing the box makes a new one without it.
    internal Wp6Source? Wp6 { get; init; }
}

// A code read from a WordPerfect 6 file that names the file's prefix packets by number, so it can only be written back
// with that file's header and packets.
internal sealed record Wp6Source(byte[] Packets, byte[] Group);

/// <summary>
/// One item of the document: a character or a code. The document is a flat list of these, as in WordPerfect, so Reveal
/// Codes is just another way of looking at it.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Value">The number for the kind (code point, attribute, justification...).</param>
/// <param name="Data">Extra payload: a font name, or for <see cref="CodeKind.Unknown"/> the raw bytes. For a code read from a
/// file it may also be the original bytes (<c>byte[]</c>), which the file writer reuses so nothing is lost.</param>
public readonly record struct Element(CodeKind Kind, int Value = 0, object? Data = null)
{
    /// <summary>Gets whether this is a character.</summary>
    public bool IsChar => Kind == CodeKind.Char;

    /// <summary>Gets whether the code ends a paragraph: [HRt], or the [Cell] that ends a table cell.</summary>
    public bool EndsParagraph => Kind is CodeKind.HardReturn or CodeKind.ColumnBreak or CodeKind.Cell;

    /// <summary>Makes a character element.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Mirrors CodeKind.Char")]
    public static Element Char(int codePoint) => new(CodeKind.Char, codePoint);

    /// <summary>Makes an attribute-on code.</summary>
    public static Element On(int attribute) => new(CodeKind.AttrOn, attribute);

    /// <summary>Makes an attribute-off code.</summary>
    public static Element Off(int attribute) => new(CodeKind.AttrOff, attribute);

    /// <summary>The paragraph-ending [HRt].</summary>
    public static Element HRt => new(CodeKind.HardReturn);

    /// <summary>The page-ending [HPg].</summary>
    public static Element HPg => new(CodeKind.HardPage);

    /// <summary>A [Tab].</summary>
    public static Element Tab => new(CodeKind.Tab);

    /// <summary>Gets the original file bytes of this code if it was read from a file and not changed.</summary>
    public byte[]? Original => (Data as RawCode)?.Bytes ?? (Data as TableData)?.Raw ?? (Data as NoteData)?.Raw ?? (Data as TabSettings)?.Raw ?? (Data as ColumnSettings)?.Raw ?? (Data as MarginChange)?.Raw ?? (Data as HeaderChange)?.Raw ?? Data as byte[];

    /// <summary>Gets the text of a note code (empty for any other code).</summary>
    public string NoteText => Data as string ?? (Data as NoteData)?.Text ?? "";

    /// <summary>Gets the number of rows of a table start code (0 for any other code).</summary>
    /// <summary>Gets the widths in inches of a table's columns, or null when they share the width equally.</summary>
    public double[]? TableWidths => (Data as TableData)?.Widths;

    /// <summary>Gets how a table's borders are drawn.</summary>
    public TableBorders TableBorderStyle => (Data as TableData)?.Borders ?? TableBorders.Grid;

    /// <summary>Gets the definition of a table start code (a plain one when the element has no table data of its own).</summary>
    public TableData TableDef => Data as TableData ?? new TableData(TableRows, null);

    /// <summary>Makes a table start code like this one with its definition changed. The file's own bytes are dropped, so a saved `.wpd` table is written afresh.</summary>
    public Element WithTable(Func<TableData, TableData> change) => new(CodeKind.TableStart, Value, change(TableDef) with { Raw = null });

    /// <summary>Gets the number of rows of a table start code.</summary>
    public int TableRows => Data is TableData t ? t.Rows : Data is int r ? r : 0;

    /// <summary>Gets the text Reveal Codes shows for a code, e.g. <c>Bold</c>, <c>HRt</c>, <c>Just:Center</c>.</summary>
    public string RevealName => Kind switch
    {
        CodeKind.Char => char.ConvertFromUtf32(Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? Value : 0xFFFD),
        CodeKind.AttrOn => Attr.Name(Value),
        CodeKind.AttrOff => "/" + Attr.Name(Value),
        CodeKind.HardReturn => "HRt",
        CodeKind.SoftReturn => "SRt",
        CodeKind.HardPage => "HPg",
        CodeKind.Tab => "Tab",
        CodeKind.Indent => "->Indent",
        CodeKind.IndentBoth => "->Indent<-",
        CodeKind.Center => "Center",
        CodeKind.FlushRight => "Flsh Rgt",
        CodeKind.BackTab => "Back Tab",
        CodeKind.Columns => "Columns:" + Value,
        CodeKind.ColumnBreak => "HCol",
        CodeKind.TabSet => "Tab Set",
        CodeKind.Margins => (Data as MarginChange)?.Label ?? "Mar",
        CodeKind.HeaderChange => (Data as HeaderChange)?.Label ?? "Header",
        CodeKind.Justification => "Just:" + ((Justification)Value) switch
        {
            Document.Justification.Left => "Left",
            Document.Justification.Full => "Full",
            Document.Justification.Center => "Center",
            Document.Justification.Right => "Right",
            _ => "Full All",
        },
        CodeKind.LineSpacing => "Ln Spacing:" + (Value / 100.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
        CodeKind.Font => "Font:" + (Data as string ?? (Data as RawCode)?.Label),
        CodeKind.FontSize => "Font Size:" + (Value / 100.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "pt",
        CodeKind.Color => "Color:" + Value.ToString("X6", System.Globalization.CultureInfo.InvariantCulture),
        CodeKind.Footnote => "Footnote:" + NoteText,
        CodeKind.TableStart => "Tbl Def:" + Value + "x" + TableRows,
        CodeKind.Cell => "Cell",
        CodeKind.Picture => "Image",
        CodeKind.HorizontalLine => "HLine",
        CodeKind.ParaNumber => "Para Num:" + Value,
        CodeKind.TextBox => "TextBox",
        CodeKind.Mark => (Data as MarkData)?.Label ?? "Mark",
        CodeKind.FormField => "Form Field:" + (Data as FormFieldData)?.Name,
        CodeKind.Equation => "Equation:" + (Data as EquationData)?.Source,
        _ => (Data as RawCode)?.Label ?? (Data is byte[] b ? $"Code:{b.Length}b" : "Code"),
    };
}
