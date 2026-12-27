using System.Text;

namespace Majorsilence.WP.Document.Formats;

/// <summary>A stretch of text in one style.</summary>
/// <param name="Text">The text; a tab is <c>\t</c>.</param>
/// <param name="State">The formatting it is in.</param>
/// <param name="Endnote">For a note, whether it is an endnote rather than a footnote.</param>
/// <param name="Picture">For an inline picture, the picture (and <paramref name="Text"/> is empty); otherwise null.</param>
/// <param name="Equation">For an equation, its data; otherwise null.</param>
/// <param name="Field">For a form field, its data; otherwise null.</param>
/// <param name="Box">For a text box with text beside it, its data; otherwise null.</param>
/// <param name="Side">For a picture or text box with text beside it, 1, 2 or 3 for the left, centre or right; otherwise 0.</param>
/// <param name="Mark">For a mark, which shows nothing, its data; otherwise null.</param>
/// <param name="Note">For a footnote reference, the note's text (and <paramref name="Text"/> is empty); otherwise null.</param>
public sealed record ExportRun(string Text, TextState State, string? Note = null, PictureData? Picture = null, bool Endnote = false, MarkData? Mark = null, EquationData? Equation = null, FormFieldData? Field = null, int Side = 0, TextBoxData? Box = null);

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

    /// <summary>Gets or sets the left and right indent, in inches, of a paragraph that is a line of a text box (null outside text boxes).</summary>
    public (double Left, double Right)? Box { get; set; }

    /// <summary>Gets or sets how far, in inches, the paragraph is indented from the left margin.</summary>
    public double IndentLeft { get; set; }

    /// <summary>Gets or sets how far, in inches, the paragraph is indented from the right margin.</summary>
    public double IndentRight { get; set; }

    /// <summary>Gets or sets where the first line starts, in inches from <see cref="IndentLeft"/>; negative for a hanging indent.</summary>
    public double FirstLine { get; set; }

    /// <summary>Gets or sets the paragraph's tab stops in inches from the left margin, or null for the page's.</summary>
    public IReadOnlyList<TabStop>? TabStops { get; set; }

    /// <summary>Gets or sets the number of newspaper columns the paragraph is set in.</summary>
    public int Columns { get; set; } = 1;

    /// <summary>Gets or sets the widths and gaps of those columns, or null when they are equal, with the gap of the page setup.</summary>
    public ColumnSettings? ColumnSettings { get; set; }

    /// <summary>Gets or sets whether the paragraph's last tab goes to the right margin.</summary>
    public bool RightTab { get; set; }

    /// <summary>Gets or sets whether the paragraph is part of a generated table of contents.</summary>
    public bool InContents { get; set; }

    /// <summary>Gets or sets whether a column break comes before the paragraph.</summary>
    public bool ColumnBreakBefore { get; set; }

    /// <summary>Gets or sets whether the paragraph is drawn with a rule (a horizontal line) under it.</summary>
    public bool Rule { get; set; }

    /// <summary>Gets or sets the number of the table the paragraph is in (counted from 0 through the document), or -1 outside tables.</summary>
    public int TableId { get; set; } = -1;

    /// <summary>Gets or sets the widths in inches of the table's columns, or null when they are equal.</summary>
    public double[]? TableWidths { get; set; }

    /// <summary>Gets or sets how the table's borders are drawn.</summary>
    public TableBorders TableBorders { get; set; }

    /// <summary>Gets or sets the table's definition: joined cells, fills and header rows.</summary>
    public TableData? TableDef { get; set; }

    /// <summary>Gets or sets the number of columns of the table.</summary>
    public int TableCols { get; set; }

    /// <summary>Gets or sets the number of rows of the table.</summary>
    public int TableRows { get; set; }

    /// <summary>Gets or sets the number of the cell the paragraph is in, along each row then down.</summary>
    public int Cell { get; set; }
}

/// <summary>Turns a document's code stream into paragraphs of styled runs, which DOCX and ODT writers walk.</summary>
public static class ExportModel
{
    /// <summary>Builds the paragraphs. A trailing empty paragraph (after the last [HRt]) is kept only if the document has no text at all.</summary>
    /// <param name="doc">The document.</param>
    /// <param name="floatBoxes">Whether text boxes that text runs beside become runs; otherwise every box is lines of its own.</param>
    public static List<ExportParagraph> Build(WpDocument doc, bool floatBoxes = false)
    {
        var paragraphs = new List<ExportParagraph>();
        var state = new TextState(doc.InitialFontName, doc.InitialFontSize);
        var current = new ExportParagraph { Justification = state.Justification, LineSpacing = state.LineSpacing };
        var text = new StringBuilder();
        TextState? runState = null;
        var pendingBreak = false;
        var outline = new Outline();
        var tableCount = 0;
        var inTable = false;
        var tableCols = 0;
        var tableRows = 0;
        double[]? tableWidths = null;
        var tableBorders = TableBorders.Grid;
        TableData? tableDef = null;
        var cell = 0;
        Justification? lineAlignment = null;   // set by [Center] or [Flsh Rgt] at the start of a paragraph
        var columns = Math.Clamp(doc.Page.Columns, 1, 6);
        ColumnSettings? columnSettings = null;
        var tabInterval = doc.Page.TabInterval;
        IReadOnlyList<TabStop> tabStops = doc.Page.TabStops;
        IReadOnlyList<TabStop>? ownStops = null;   // set by [Tab Set]
        // The columns a pending column break is in: where they end anyway it is only the end of a paragraph, and the office
        // programs would make it a page break.
        (int Count, ColumnSettings? Own)? pendingColumnBreak = null;
        double NextStop(double at) => PageSetup.NextTabStop(at * 72, tabInterval, tabStops) / 72;
        bool AtStart() => current.Runs.All(r => r.Mark is not null || r.Side > 0) && text.Length == 0;
        var inContents = false;

        void Settings()
        {
            current.Columns = columns;
            current.ColumnSettings = columnSettings;
            current.InContents = inContents;
            current.TabStops = ownStops;
            current.ColumnBreakBefore = pendingColumnBreak is { Count: > 1 } broken && broken.Count == columns && ReferenceEquals(broken.Own, columnSettings);
            pendingColumnBreak = null;
        }

        void FlushRun()
        {
            if (text.Length > 0 && runState is not null) current.Runs.Add(new ExportRun(text.ToString(), runState));
            text.Clear();
            runState = null;
        }

        void EndParagraph()
        {
            FlushRun();
            current.Justification = lineAlignment ?? state.Justification;
            lineAlignment = null;
            current.LineSpacing = state.LineSpacing;
            current.PageBreakBefore = pendingBreak;
            pendingBreak = false;
            Settings();
            if (inTable) { current.TableId = tableCount - 1; current.TableCols = tableCols; current.TableRows = tableRows; current.TableWidths = tableWidths; current.TableBorders = tableBorders; current.TableDef = tableDef; current.Cell = cell; }
            paragraphs.Add(current);
            current = new ExportParagraph();
        }

        for (var i = 0; i < doc.Count; i++)
        {
            var e = doc[i];
            switch (e.Kind)
            {
                case CodeKind.Indent or CodeKind.IndentBoth when AtStart():
                {
                    // Before any text this indents the whole paragraph, which the office formats say as a paragraph setting.
                    current.IndentLeft = NextStop(current.IndentLeft + current.FirstLine);
                    current.FirstLine = 0;
                    if (e.Kind == CodeKind.IndentBoth) current.IndentRight = Math.Clamp(tabInterval, 0.1, 4);
                    break;
                }
                case CodeKind.BackTab when AtStart():
                {
                    var from = current.IndentLeft + current.FirstLine;
                    var back = 0.0;
                    if (from <= 0.001) back = Math.Max(from - Math.Clamp(tabInterval, 0.1, 4), -doc.Page.Left);
                    else for (var stop = NextStop(0); stop < from - 0.001; stop = NextStop(stop)) back = stop;
                    current.FirstLine = back - current.IndentLeft;
                    break;
                }
                case CodeKind.Columns:
                    FlushRun();
                    columns = Math.Clamp(e.Value, 1, 6);
                    columnSettings = columns > 1 && e.Data is ColumnSettings own && own.Widths.Count == columns && own.Gaps.Count == columns - 1 ? own : null;
                    break;
                case CodeKind.TabSet when e.Data is TabSettings set:
                    FlushRun();
                    tabInterval = set.Interval;
                    tabStops = set.Stops;
                    // Evenly spaced stops are written out, as far as the right margin.
                    ownStops = set.Stops.Count > 0 ? set.Stops : [.. Enumerable.Range(1, (int)(doc.Page.TextWidth / Math.Clamp(set.Interval, 0.1, 4))).Select(k => new TabStop(k * Math.Clamp(set.Interval, 0.1, 4)))];
                    break;
                case CodeKind.Char or CodeKind.Tab or CodeKind.Indent or CodeKind.IndentBoth or CodeKind.SoftReturn:
                    if (runState is not null && !SameStyle(runState, state)) FlushRun();
                    runState ??= state.Clone();
                    if (e.Kind == CodeKind.Char) text.Append(char.ConvertFromUtf32(e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? e.Value : 0xFFFD));
                    else if (e.Kind == CodeKind.SoftReturn) text.Append(' ');
                    else text.Append('\t');
                    break;
                case CodeKind.Center or CodeKind.FlushRight:
                    // At the start of a paragraph this is its alignment; further along, the office formats get a tab.
                    if (AtStart()) lineAlignment = e.Kind == CodeKind.Center ? Justification.Center : Justification.Right;
                    else
                    {
                        text.Append('\t');
                        current.RightTab |= e.Kind == CodeKind.FlushRight;
                    }

                    runState ??= text.Length > 0 ? state.Clone() : null;
                    break;
                case CodeKind.BackTab:
                    break;
                case CodeKind.HardReturn:
                    EndParagraph();
                    break;
                case CodeKind.ColumnBreak:
                    EndParagraph();
                    pendingColumnBreak = (columns, columnSettings);
                    break;
                case CodeKind.HardPage:
                    EndParagraph();
                    pendingBreak = true;
                    break;
                case CodeKind.Footnote:
                    FlushRun();
                    current.Runs.Add(new ExportRun("", state.Clone(), e.NoteText, null, e.Value == 1));
                    break;
                case CodeKind.ParaNumber:
                    // The office formats get the number as text, indented with tabs: they have no outline codes here.
                    FlushRun();
                    current.Runs.Add(new ExportRun(new string('\t', Math.Clamp(e.Value, 1, Outline.MaxLevel) - 1) + outline.Next(e.Value) + "\t", state.Clone()));
                    break;
                case CodeKind.TextBox when floatBoxes && !inTable && e.Data is TextBoxData { Floating: true } beside:
                    FlushRun();
                    current.Runs.Add(new ExportRun("", state.Clone(), Side: 1 + Math.Clamp(e.Value, 0, 2), Box: beside));
                    break;
                case CodeKind.TextBox:
                {
                    // Each line of the box is a paragraph with a border all round, indented so that the box has its width; Word and
                    // LibreOffice draw the neighbouring bordered paragraphs as one box.
                    FlushRun();
                    if (!AtStart()) EndParagraph();
                    var data = e.Data as TextBoxData ?? new TextBoxData("", 2);
                    var room = doc.Page.TextWidth;
                    var w = Math.Clamp(data.Width, 0.5, room);
                    var left = e.Value == 2 ? room - w : e.Value == 1 ? (room - w) / 2 : 0;
                    var lines = data.Text.Split('\n');
                    for (var k = 0; k < lines.Length; k++)
                    {
                        current.Box = (left, room - w - left);
                        current.Runs.Add(new ExportRun(lines[k], state.Clone()));
                        EndParagraph();
                    }

                    break;
                }
                case CodeKind.Mark when e.Data is MarkData mark:
                    FlushRun();
                    current.Runs.Add(new ExportRun("", state.Clone(), Mark: mark));
                    if (mark is { Kind: MarkKind.TableStart or MarkKind.TableEnd, Category: 0 }) inContents = mark.Kind == MarkKind.TableStart;
                    break;
                case CodeKind.HorizontalLine:
                    // A horizontal line becomes a paragraph of its own with a border under it.
                    FlushRun();
                    if (!AtStart()) EndParagraph();
                    current.Rule = true;
                    break;
                case CodeKind.Picture:
                    FlushRun();
                    if (e.Data is PictureData picture) current.Runs.Add(new ExportRun("", state.Clone(), null, picture, Side: inTable ? 0 : Math.Clamp(e.Value, 0, 3)));
                    break;
                case CodeKind.Equation:
                    FlushRun();
                    if (e.Data is EquationData equation) current.Runs.Add(new ExportRun("", state.Clone(), Equation: equation));
                    break;
                case CodeKind.FormField:
                    FlushRun();
                    if (e.Data is FormFieldData field) current.Runs.Add(new ExportRun("", state.Clone(), Field: field));
                    break;
                case CodeKind.TableStart:
                    FlushRun();
                    tableCount++;
                    inTable = true;
                    tableCols = Math.Max(1, e.Value);
                    tableRows = Math.Max(1, e.TableRows);
                    tableWidths = e.TableWidths is { } tw && tw.Length == tableCols ? tw : null;
                    tableBorders = e.TableBorderStyle;
                    tableDef = e.Data as TableData;
                    cell = 0;
                    break;
                case CodeKind.Cell:
                    EndParagraph();
                    cell++;
                    if (cell >= tableCols * tableRows) inTable = false;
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
            current.Justification = lineAlignment ?? state.Justification;
            current.LineSpacing = state.LineSpacing;
            current.PageBreakBefore = pendingBreak;
            Settings();
            paragraphs.Add(current);
        }

        return paragraphs;
    }

    private static bool SameStyle(TextState a, TextState b)
        => a.Attributes == b.Attributes && a.FontName == b.FontName && a.FontSize == b.FontSize && a.Color == b.Color;
}
