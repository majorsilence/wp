using System.Text;
using Majorsilence.Wpd;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.WP.Document.Formats;

/// <summary>
/// Reads the WordPerfect formats older than 6 (1 and 3 for Macintosh, 4.2 and 5 for DOS) through the libwpd port. The
/// parsers report formatted content rather than the file's codes, and there are no writers for these formats, so such a
/// document is saved as WordPerfect 6.
/// </summary>
public static class LegacyFormats
{
    /// <summary>Returns whether the bytes are a document this class can read, encrypted or not.</summary>
    public static bool CanRead(byte[] data)
    {
        // WordPerfect 6 has its own lossless reader.
        if (IsWp6(data)) return false;
        var confidence = WpdDocument.IsFileFormatSupported(new RvngMemoryInputStream(data));
        return confidence is WpdConfidence.Excellent or WpdConfidence.SupportedEncryption;
    }

    /// <summary>Returns whether reading the document needs a password.</summary>
    public static bool IsEncrypted(byte[] data)
        => !IsWp6(data) && WpdDocument.IsFileFormatSupported(new RvngMemoryInputStream(data)) == WpdConfidence.SupportedEncryption;

    /// <summary>
    /// Reads a document. Throws <see cref="InvalidDataException"/> when the bytes are not a readable document of these formats
    /// or the password is wrong.
    /// </summary>
    public static WpDocument Read(byte[] data, string? password = null)
    {
        if (IsWp6(data)) throw new InvalidDataException("This is a WordPerfect 6 document.");
        return Import(data, password);
    }

    /// <summary>Reads any document the port knows, WordPerfect 6 too: a second opinion on what the editor's own reader and writer make of one.</summary>
    internal static WpDocument Import(byte[] data, string? password = null)
    {
        // The parsers would read the scrambled bytes as they are.
        if (password is null && IsEncrypted(data)) throw new InvalidDataException("This document is password-protected.");
        var importer = new Importer();
        var result = WpdDocument.Parse(new RvngMemoryInputStream(data), importer, password);
        return result switch
        {
            WpdResult.Ok => importer.Finish(),
            WpdResult.PasswordMismatchError => throw new InvalidDataException("The password is not correct."),
            WpdResult.UnsupportedEncryptionError => throw new InvalidDataException("This document is encrypted in a way that cannot be read."),
            _ => throw new InvalidDataException("This WordPerfect document is damaged or is not a supported version."),
        };
    }

    private static bool IsWp6(byte[] d) => d.Length > 10 && d[0] == 0xFF && d[1] == 'W' && d[2] == 'P' && d[3] == 'C' && d[9] == 0x0A && d[10] >= 2;

    // Turns the parser's events into the code stream. Formatting arrives as the resolved state of each paragraph and span, so
    // codes are written where that state changes.
    private sealed class Importer : IRvngTextInterface, IWpdPageNumberSink, IWpdExtrasSink
    {
        private sealed class Table
        {
            public int Start;
            public int Columns;
            public double[]? Widths;
            public int Row = -1;
            public int Column;
            public int HeaderRows;
            public readonly List<int> Spans = [];
            public readonly List<int> Fill = [];
            // The cells joined down the rows: where each starts and how many rows it takes.
            public readonly List<(int Cell, int Rows)> Down = [];
        }

        private readonly WpDocument doc = new();
        private List<Element> items = [];
        private TextState state = new();
        // The body as it was, while the codes of a note are being collected in its place.
        private (List<Element> Items, TextState State, int TextEnd)? body;
        private readonly Stack<bool> lists = new();   // true for a numbered level
        private readonly Stack<Table> tables = new();

        // The text of the note, header, footer or text box being read; null in the body.
        private StringBuilder? aside;
        private int asideDepth;
        private Justification asideAlignment;
        private bool asideAligned;

        private int textEnd;          // just after the last text written, where codes that end attributes go
        private bool fontSeen;
        private bool pageSeen;
        private bool newPage;
        private bool inListElement;
        private double frameWidth;
        private double frameHeight;

        public WpDocument Finish()
        {
            // The last paragraph has no [HRt] of its own.
            if (items.Count > 0 && items[^1].Kind == CodeKind.HardReturn) items.RemoveAt(items.Count - 1);
            SetAttributes(0);
            doc.Load(items);
            return doc;
        }

        private void Add(Element e)
        {
            items.Add(e);
            state.Apply(e);
        }

        private void AddContent(Element e)
        {
            Add(e);
            textEnd = items.Count;
        }

        private static double Number(RvngPropertyList props, string name) => props[name]?.DoubleValue ?? 0;

        private static string? Text(RvngPropertyList props, string name) => props[name]?.Str;

        // ---- page ------------------------------------------------------------------------------------------------------

        public void OpenPageSpan(RvngPropertyList props)
        {
            if (pageSeen) { newPage = true; StartSpan(props); return; }
            pageSeen = true;
            var page = doc.Page;
            var width = Number(props, "fo:page-width");
            var height = Number(props, "fo:page-height");
            if (width is > 1 and < 100) page.Width = width;
            if (height is > 1 and < 100) page.Height = height;
            double Margin(string name, double fallback, double size) => props[name]?.DoubleValue is double m && m >= 0 && m < size / 2 ? m : fallback;
            page.Left = Margin("fo:margin-left", page.Left, page.Width);
            page.Right = Margin("fo:margin-right", page.Right, page.Width);
            page.Top = Margin("fo:margin-top", page.Top, page.Height);
            page.Bottom = Margin("fo:margin-bottom", page.Bottom, page.Height);
            margins = (page.Top, page.Bottom);
        }

        public void OpenSection(RvngPropertyList props)
        {
            if (props.Child("style:columns") is not { Count: > 1 } columns || textEnd > 0) return;
            doc.Page.Columns = Math.Min(columns.Count, 6);
            var gap = Number(columns[0], "fo:end-indent") + Number(columns[1], "fo:start-indent");
            if (gap is > 0 and < 4) doc.Page.ColumnGap = gap;
        }

        // ---- headers, footers, notes and boxes -------------------------------------------------------------------------

        private void OpenAside()
        {
            if (asideDepth++ > 0) return;
            aside = new StringBuilder();
            asideAlignment = Justification.Left;
            asideAligned = false;
        }

        // Returns the collected text once the outermost aside closes, otherwise null.
        private string? CloseAside()
        {
            if (asideDepth == 0 || --asideDepth > 0) return null;
            var text = aside!.ToString().Trim('\n', ' ');
            aside = null;
            return text;
        }

        private string occurrence = "all";

        // The headers and footers of the pages being read, by slot, and those of the pages before them.
        private readonly HeaderFooter?[] span = new HeaderFooter?[4], previous = new HeaderFooter?[4];
        private (double Top, double Bottom) margins;
        private bool laterSpan, spanSettled = true;

        private void StartSpan(RvngPropertyList props)
        {
            SettleSpan();
            span.CopyTo(previous, 0);
            Array.Clear(span);
            (laterSpan, spanSettled) = (true, false);
            var top = Number(props, "fo:margin-top");
            var bottom = Number(props, "fo:margin-bottom");
            var change = new MarginChange(null, null, top > 0 && Math.Abs(top - margins.Top) > 0.01 ? top : null, null, null);
            if (change.Top is not null) AddContent(new Element(CodeKind.Margins, 0, change));
            if (bottom > 0 && Math.Abs(bottom - margins.Bottom) > 0.01) AddContent(new Element(CodeKind.Margins, 0, new MarginChange(null, null, null, bottom, null)));
            margins = (top > 0 ? top : margins.Top, bottom > 0 ? bottom : margins.Bottom);
        }

        // Once a later span's headers have all been given, records what differs from the pages before it.
        private void SettleSpan()
        {
            if (spanSettled || aside is not null || body is not null) return;
            spanSettled = true;
            for (var slot = 0; slot < 4; slot++)
                if (!HeaderFooter.Same(span[slot], previous[slot])) AddContent(new Element(CodeKind.HeaderChange, 0, new HeaderChange(slot, span[slot], null)));
        }

        private void KeepHeader(int slot, HeaderFooter value)
        {
            span[slot] ??= value;
            if (laterSpan) return;
            switch (slot)
            {
                case 0: doc.Page.Header ??= value; break;
                case 1: doc.Page.HeaderB ??= value; break;
                case 2: doc.Page.Footer ??= value; break;
                default: doc.Page.FooterB ??= value; break;
            }
        }

        // The first picture of the header or footer being read.
        private PictureData? asidePicture;
        private bool inHeader;

        public void OpenHeader(RvngPropertyList props) { occurrence = Text(props, "librevenge:occurrence") ?? "all"; (inHeader, asidePicture) = (true, null); OpenAside(); }

        public void OpenFooter(RvngPropertyList props) { occurrence = Text(props, "librevenge:occurrence") ?? "all"; (inHeader, asidePicture) = (true, null); OpenAside(); }

        public void CloseHeader()
        {
            inHeader = false;
            if (CloseAside() is not { } text || (text.Length == 0 && asidePicture is null)) return;
            KeepHeader(occurrence == "even" ? 1 : 0, new HeaderFooter(text, asideAlignment) { Picture = asidePicture });
        }

        public void CloseFooter()
        {
            inHeader = false;
            if (CloseAside() is not { } text || (text.Length == 0 && asidePicture is null)) return;
            KeepHeader(occurrence == "even" ? 3 : 2, new HeaderFooter(text, asideAlignment) { Picture = asidePicture });
        }

        public void OpenFootnote(RvngPropertyList props) => OpenNote();

        public void CloseFootnote() => AddNote(0);

        public void OpenEndnote(RvngPropertyList props) => OpenNote();

        // A note is read like the body, into a list of its own, so that its formatting and tables are kept.
        private void OpenNote()
        {
            if (aside is not null || body is not null) { OpenAside(); return; }
            body = (items, state, textEnd);
            (items, state, textEnd) = ([], new TextState(doc.InitialFontName, doc.InitialFontSize), 0);
        }

        public void CloseEndnote() => AddNote(1);

        private void AddNote(int kind)
        {
            // One inside a header or another note is only its words.
            if (asideDepth > 0) { if (CloseAside() is { } words) aside?.Append(words); return; }
            if (body is not { } outer) return;
            SetAttributes(0);
            var codes = items;
            (items, state, textEnd) = outer;
            body = null;

            var text = new StringBuilder();
            foreach (var e in codes)
            {
                if (e.IsChar && Rune.IsValid(e.Value)) text.Append(char.ConvertFromUtf32(e.Value));
                else if (e.Kind is CodeKind.HardReturn) text.Append('\n');
                else if (e.Kind is CodeKind.Tab or CodeKind.Indent or CodeKind.SoftReturn or CodeKind.Cell) text.Append(' ');
            }

            AddContent(new Element(CodeKind.Footnote, kind, new NoteData(text.ToString().Trim('\n', ' '), null) { Content = NoteContent.From(codes) }));
        }

        public void OpenComment(RvngPropertyList props) => OpenAside();

        public void CloseComment() => CloseAside();

        public void OpenTextBox(RvngPropertyList props) => OpenAside();

        public void CloseTextBox()
        {
            if (CloseAside() is { Length: > 0 } text)
                AddContent(new Element(CodeKind.TextBox, 0, new TextBoxData(text, frameWidth is > 0.2 and < 20 ? frameWidth : 2)));
        }

        public void OpenFrame(RvngPropertyList props)
        {
            frameWidth = Number(props, "svg:width");
            frameHeight = Number(props, "svg:height");
        }

        public void InsertBinaryObject(RvngPropertyList props)
        {
            if (aside is not null && !inHeader) return;
            var mime = Text(props, "librevenge:mime-type") ?? "";
            PictureData? picture = null;
            if (Text(props, "office:binary-data") is { } base64)
                picture = PictureData.FromBytes(Convert.FromBase64String(base64), doc.Page.TextWidth * 72);
            if (picture is null && mime == "image/x-wpg" && Text(props, "office:binary-data") is { } wpg
                && new PictureData(Convert.FromBase64String(wpg), 0, 0) is { Drawing: { } shapes } vector)
            {
                var fit = Math.Min(1, doc.Page.TextWidth / shapes.Width) * 72;
                picture = vector with { Width = shapes.Width * fit, Height = shapes.Height * fit };
            }

            if (picture is not null && frameWidth > 0 && frameHeight > 0)
            {
                var width = Math.Min(frameWidth, doc.Page.TextWidth) * 72;
                picture = picture with { Width = width, Height = width * frameHeight / frameWidth };
            }

            if (aside is not null)
            {
                asidePicture ??= picture;
                return;
            }

            // For a format that cannot be shown the code marks where the picture was. It has no file bytes, so saving
            // writes nothing for it.
            AddContent(picture is not null
                ? new Element(CodeKind.Picture, 0, picture)
                : new Element(CodeKind.Unknown, 0, new RawCode("Image:" + mime[(mime.IndexOf('/') + 1)..], [])));
        }

        // ---- paragraphs ------------------------------------------------------------------------------------------------

        public void OpenParagraph(RvngPropertyList props)
        {
            if (aside is not null)
            {
                if (asideAligned) return;
                asideAligned = true;
                asideAlignment = Alignment(props);
                if (asideAlignment is Justification.Full or Justification.FullAllLines) asideAlignment = Justification.Left;
                return;
            }

            StartParagraph(props);

            // The model has no paragraph margins, so an indented paragraph gets the [Indent] codes that reach the same place.
            var interval = Math.Clamp(doc.Page.TabInterval, 0.1, 4);
            var left = Number(props, "fo:margin-left");
            var steps = Math.Clamp((int)Math.Round(left / interval), 0, 10);
            var both = steps > 0 && Math.Abs(Number(props, "fo:margin-right") - left) < 0.01;
            for (var i = 0; i < steps; i++) Add(new Element(both ? CodeKind.IndentBoth : CodeKind.Indent));
            var first = Math.Clamp((int)Math.Round(Number(props, "fo:text-indent") / interval), 0, 10);
            for (var i = 0; i < first; i++) Add(Element.Tab);
        }

        private static Justification Alignment(RvngPropertyList props) => Text(props, "fo:text-align") switch
        {
            "center" => Justification.Center,
            "end" => Justification.Right,
            "justify" => Text(props, "fo:text-align-last") == "justify" ? Justification.FullAllLines : Justification.Full,
            _ => Justification.Left,
        };

        private void StartParagraph(RvngPropertyList props)
        {
            if (body is null)
            {
                if ((newPage || Text(props, "fo:break-before") is "page" or "column") && textEnd > 0 && tables.Count == 0)
                    Add(Element.HPg);
                newPage = false;
            }

            SettleSpan();

            var alignment = Alignment(props);
            if (alignment != state.Justification) Add(new Element(CodeKind.Justification, (int)alignment));
            var spacing = Number(props, "fo:line-height");
            if (spacing is > 0 and < 10 && Math.Abs(spacing - state.LineSpacing) > 0.005)
                Add(new Element(CodeKind.LineSpacing, (int)Math.Round(spacing * 100)));
            if (body is null && props.Child("style:tab-stops") is { } stops) SetTabStops(stops, Number(props, "fo:margin-left"));
        }

        // Tab stops belong to the whole document here: the first paragraph that lists some decides them.
        private void SetTabStops(RvngPropertyListVector stops, double margin)
        {
            if (doc.Page.TabStops.Count > 0 || textEnd > 0) return;
            for (var i = 0; i < stops.Count; i++)
            {
                var at = margin + Number(stops[i], "style:position");
                var kind = Text(stops[i], "style:type") switch { "center" => TabKind.Center, "right" => TabKind.Right, "char" => TabKind.DecimalPoint, _ => TabKind.Left };
                if (at > 0.01 && at < doc.Page.Width && (doc.Page.TabStops.Count == 0 || at > doc.Page.TabStops[^1].At + 0.01))
                    doc.Page.TabStops.Add(new TabStop(Math.Round(at, 3), kind));
            }
        }

        public void CloseParagraph()
        {
            if (aside is not null) aside.Append('\n');
            else Add(Element.HRt);
        }

        // ---- lists -----------------------------------------------------------------------------------------------------

        public void OpenOrderedListLevel(RvngPropertyList props) => lists.Push(true);

        public void OpenUnorderedListLevel(RvngPropertyList props) => lists.Push(false);

        public void CloseOrderedListLevel() => lists.TryPop(out _);

        public void CloseUnorderedListLevel() => lists.TryPop(out _);

        public void OpenListElement(RvngPropertyList props)
        {
            if (aside is not null) return;
            StartParagraph(props);
            inListElement = true;
            if (lists.TryPeek(out var numbered) && numbered)
                AddContent(new Element(CodeKind.ParaNumber, Math.Clamp(lists.Count, 1, Outline.MaxLevel)));
            else
            {
                for (var i = 1; i < lists.Count && i < Outline.MaxLevel; i++) Add(Element.Tab);
                AddContent(Element.Char(0x2022));
                Add(Element.Tab);
            }
        }

        public void CloseListElement()
        {
            if (aside is not null) aside.Append('\n');
            else if (inListElement) Add(Element.HRt);
            inListElement = false;
        }

        // ---- text ------------------------------------------------------------------------------------------------------

        public void OpenSpan(RvngPropertyList props)
        {
            if (aside is not null) return;
            var name = Text(props, "style:font-name") is { Length: > 0 } n ? n : state.FontName;
            var size = Number(props, "fo:font-size") is > 0 and < 1000 and var s ? s : state.FontSize;
            var colour = Colour(Text(props, "fo:color")) ?? 0;
            if (!fontSeen && body is null)
            {
                fontSeen = true;
                state.FontName = doc.InitialFontName = name;
                state.FontSize = doc.InitialFontSize = size;
            }

            uint wanted = 0;
            void Want(bool on, int attribute) { if (on) wanted |= 1u << attribute; }
            var position = Text(props, "style:text-position") ?? "";
            Want(position.StartsWith("super", StringComparison.Ordinal), Attr.Superscript);
            Want(position.StartsWith("sub", StringComparison.Ordinal), Attr.Subscript);
            Want(Text(props, "fo:font-style") == "italic", Attr.Italic);
            Want(Text(props, "fo:font-weight") == "bold", Attr.Bold);
            Want(props["style:text-line-through-type"] is not null, Attr.Strikeout);
            var underline = Text(props, "style:text-underline-type");
            Want(underline == "double", Attr.DoubleUnderline);
            Want(underline == "single", Attr.Underline);
            Want(Text(props, "style:text-outline") == "true", Attr.Outline);
            Want(Text(props, "fo:font-variant") == "small-caps", Attr.SmallCaps);
            Want(Text(props, "style:text-blinking") == "true", Attr.Blink);
            Want(props["fo:text-shadow"] is not null, Attr.Shadow);
            SetAttributes(wanted);

            if (name != state.FontName) Add(new Element(CodeKind.Font, (int)Math.Round(size * 100), name));
            else if (Math.Abs(size - state.FontSize) > 0.005) Add(new Element(CodeKind.FontSize, (int)Math.Round(size * 100)));
            if (colour != state.Color) Add(new Element(CodeKind.Color, colour));
        }

        // Ends attributes right after the last text (so the off code does not drift past returns) and starts new ones here.
        private void SetAttributes(uint wanted)
        {
            for (var a = 0; a < Attr.Count; a++)
            {
                var bit = 1u << a;
                if ((state.Attributes & bit) != 0 && (wanted & bit) == 0)
                {
                    state.Apply(Element.Off(a));
                    // One that started after the last text, on an empty line, has nothing to apply to.
                    var on = items.FindIndex(textEnd, e => e.Kind == CodeKind.AttrOn && e.Value == a);
                    if (on >= 0) items.RemoveAt(on);
                    else items.Insert(textEnd++, Element.Off(a));
                }
                else if ((state.Attributes & bit) == 0 && (wanted & bit) != 0) Add(Element.On(a));
            }
        }

        private static int? Colour(string? value)
            => value is { Length: 7 } && value[0] == '#'
               && int.TryParse(value.AsSpan(1), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var rgb) ? rgb : null;

        public void InsertText(string text)
        {
            if (aside is not null) { aside.Append(text); return; }
            // A soft hyphen is a code in WordPerfect, not a letter of the word it may divide.
            foreach (var rune in text.EnumerateRunes()) AddContent(rune.Value == 0xAD ? Wp6Format.SoftHyphen : Element.Char(rune.Value));
        }

        public void InsertSpace() => InsertText(" ");

        public void InsertTab()
        {
            if (aside is not null) aside.Append(' ');
            else AddContent(Element.Tab);
        }

        public void InsertLineBreak()
        {
            if (aside is not null) aside.Append('\n');
            else AddContent(Element.HRt);
        }

        public void InsertPageNumber() => aside?.Append(HeaderFooter.PageNumber);

        public void InsertEquation(string source)
        {
            if (aside is not null) aside.Append(source);
            else AddContent(new Element(CodeKind.Equation, 0, new EquationData(WpEquationLanguage.ToEditor(source))));
        }

        // Where each open mark for the table of contents starts, and its level.
        private readonly Stack<(Element Start, int Level)> marks = new();

        public void StartContentsMark(int level)
        {
            if (aside is not null) return;
            var start = new Element(CodeKind.Mark, 0, new MarkData(MarkKind.Contents, "", "", level));
            AddContent(start);
            marks.Push((start, level));
        }

        public void EndContentsMark()
        {
            if (aside is not null || !marks.TryPop(out var mark)) return;
            var at = items.LastIndexOf(mark.Start);
            if (at < 0) return;
            var text = new StringBuilder();
            foreach (var e in items.Skip(at + 1))
            {
                if (e.IsChar && Rune.IsValid(e.Value)) text.Append(char.ConvertFromUtf32(e.Value));
                else if (e.Kind is CodeKind.Tab or CodeKind.SoftReturn or CodeKind.HardReturn) text.Append(' ');
            }

            // WordPerfect also marks places with no text; a table would list nothing for them.
            var entry = string.Join(' ', text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (entry.Length == 0) items.RemoveAt(at);
            else items[at] = new Element(CodeKind.Mark, 0, new MarkData(MarkKind.Contents, entry, "", mark.Level));
            textEnd = Math.Min(textEnd, items.Count);
        }

        public void InsertField(RvngPropertyList props)
        {
            if (Text(props, "librevenge:field-type") == "text:page-number") aside?.Append(HeaderFooter.PageNumber);
        }

        // ---- tables ----------------------------------------------------------------------------------------------------

        public void OpenTable(RvngPropertyList props)
        {
            if (aside is not null) return;
            SettleSpan();
            var columns = props.Child("librevenge:table-columns");
            var table = new Table { Columns = Math.Clamp(columns?.Count ?? 1, 1, 64) };
            if (columns is not null && columns.Count == table.Columns)
            {
                var widths = Enumerable.Range(0, columns.Count).Select(i => Number(columns[i], "style:column-width")).ToArray();
                if (widths.All(w => w > 0.01)) table.Widths = widths;
            }

            table.Start = items.Count;
            Add(new Element(CodeKind.TableStart, table.Columns));   // completed by CloseTable, which knows the rows
            textEnd = items.Count;
            tables.Push(table);
        }

        public void OpenTableRow(RvngPropertyList props)
        {
            if (aside is not null || !tables.TryPeek(out var table)) return;
            table.Row++;
            table.Column = 0;
            if (Text(props, "librevenge:is-header-row") == "true" && table.HeaderRows == table.Row) table.HeaderRows++;
        }

        public void OpenTableCell(RvngPropertyList props)
        {
            if (aside is not null || !tables.TryPeek(out var table)) return;
            var column = props["librevenge:column"]?.IntValue ?? table.Column;
            FillCells(table, column);
            var span = Math.Clamp(props["table:number-columns-spanned"]?.IntValue ?? 1, 1, Math.Max(1, table.Columns - table.Column));
            if (props["table:number-rows-spanned"]?.IntValue is > 1 and var down) table.Down.Add((table.Spans.Count, down));
            table.Spans.Add(span);
            table.Fill.Add(Colour(Text(props, "fo:background-color")) is { } c && c != 0xFFFFFF ? c : -1);
            table.Column++;
        }

        public void CloseTableCell()
        {
            if (aside is not null || !tables.TryPeek(out var table)) return;
            // A cell ends with [Cell] where a paragraph would end with [HRt].
            if (items[^1].Kind == CodeKind.HardReturn) items.RemoveAt(items.Count - 1);
            textEnd = Math.Min(textEnd, items.Count);
            Add(new Element(CodeKind.Cell));
            var span = table.Spans[^1];
            for (var i = 1; i < span; i++) EmptyCell(table, 0);
        }

        private void EmptyCell(Table table, int span)
        {
            table.Spans.Add(span);
            table.Fill.Add(-1);
            table.Column++;
            Add(new Element(CodeKind.Cell));
        }

        // Every grid position has a cell in the model, including those a row span or a short row leaves out.
        private void FillCells(Table table, int column)
        {
            while (table.Column < Math.Min(column, table.Columns)) EmptyCell(table, 1);
        }

        public void CloseTableRow()
        {
            if (aside is not null || !tables.TryPeek(out var table)) return;
            FillCells(table, table.Columns);
        }

        public void CloseTable()
        {
            if (aside is not null || !tables.TryPop(out var table)) return;
            if (table.Row < 0 || table.Spans.Count == 0)
            {
                items.RemoveAt(table.Start);
                textEnd = Math.Min(textEnd, items.Count);
                return;
            }

            var spans = table.Spans.ToArray();
            var rowSpans = Enumerable.Repeat(1, spans.Length).ToArray();
            foreach (var (cell, down) in table.Down) TableData.JoinDown(spans, rowSpans, table.Columns, cell, down);
            var data = new TableData(spans.Length / table.Columns, null, table.Widths,
                Spans: spans.Any(s => s != 1) ? spans : null,
                Fill: table.Fill.Any(f => f >= 0) ? [.. table.Fill] : null,
                HeaderRows: table.HeaderRows,
                RowSpans: rowSpans.Any(s => s != 1) ? rowSpans : null);
            items[table.Start] = new Element(CodeKind.TableStart, table.Columns, data);
            textEnd = items.Count;
        }

        public void InsertCoveredTableCell(RvngPropertyList props) { }   // FillCells adds it from the next cell's column

        // ---- not represented in the model -----------------------------------------------------------------------------

        public void SetDocumentMetaData(RvngPropertyList props) { }
        public void StartDocument(RvngPropertyList props) { }
        public void EndDocument() { }
        public void DefinePageStyle(RvngPropertyList props) { }
        public void DefineEmbeddedFont(RvngPropertyList props) { }
        public void ClosePageSpan() { }
        public void DefineParagraphStyle(RvngPropertyList props) { }
        public void DefineCharacterStyle(RvngPropertyList props) { }
        public void CloseSpan() { }
        public void OpenLink(RvngPropertyList props) { }
        public void CloseLink() { }
        public void DefineSectionStyle(RvngPropertyList props) { }
        public void CloseSection() { }
        public void CloseFrame() { }
        public void InsertEquation(RvngPropertyList props) { }
        public void OpenGroup(RvngPropertyList props) { }
        public void CloseGroup() { }
        public void DefineGraphicStyle(RvngPropertyList props) { }
        public void DrawRectangle(RvngPropertyList props) { }
        public void DrawEllipse(RvngPropertyList props) { }
        public void DrawPolygon(RvngPropertyList props) { }
        public void DrawPolyline(RvngPropertyList props) { }
        public void DrawPath(RvngPropertyList props) { }
        public void DrawConnector(RvngPropertyList props) { }
    }
}
