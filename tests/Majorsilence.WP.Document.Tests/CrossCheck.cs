using System.Globalization;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>
/// Reads the WordPerfect 6 files the editor writes with the libwpd port as well, which shares none of the code that wrote
/// them, and compares what it finds with the document. LibreOffice reads these files with the same library.
/// </summary>
internal static class CrossCheck
{
    /// <summary>Writes a document, checks the file, and returns it.</summary>
    public static byte[] Write(WpDocument doc, Func<PictureData, RasterImage?>? decode = null, EquationDrawer? drawEquation = null, FormFieldDrawer? drawField = null)
    {
        var file = Wp6Format.Write(doc, decode, drawEquation, drawField);
        Same(Wp6Format.Read(file), file);
        return file;
    }

    /// <summary>Fails when the port does not find a document's content in a file.</summary>
    public static void Same(WpDocument doc, byte[] file, string name = "")
    {
        if (Differences(doc, file) is { Count: > 0 } found) Assert.Fail($"The libwpd port reads the file {name} differently:\n" + string.Join('\n', found));
    }

    public static List<string> Differences(WpDocument doc, byte[] file)
    {
        var (ours, port) = (Content.Of(doc), Content.Of(LegacyFormats.Import(file)));
        var found = new List<string>();
        void Compare(string what, List<string> a, List<string> b)
        {
            if (a.SequenceEqual(b)) return;
            var at = a.Zip(b).TakeWhile(p => p.First == p.Second).Count();
            string Near(List<string> l) => string.Join(' ', l.Skip(Math.Max(0, at - 3)).Take(8));
            found.Add($"{what} ({a.Count} and {b.Count}, first at {at}): written {Near(a)} | read {Near(b)}");
        }

        Compare("text", ours.Text, port.Text);
        // Where the text differs, everything after it would.
        if (found.Count == 0)
        {
            Compare("formatting", ours.Formatting, port.Formatting);
            Compare("paragraphs", ours.Paragraphs, port.Paragraphs);
        }

        Compare("notes and boxes", ours.Objects, port.Objects);
        Compare("tables", ours.Tables, port.Tables);
        Compare("page", ours.Page, port.Page);
        return found;
    }

    // What both readers can tell about a document, said the same way.
    private sealed class Content
    {
        public List<string> Text { get; } = [];
        public List<string> Formatting { get; } = [];
        public List<string> Paragraphs { get; } = [];
        public List<string> Objects { get; } = [];
        public List<string> Tables { get; } = [];
        public List<string> Page { get; } = [];

        private static readonly (int Attribute, string Name)[] Attributes =
            [(Attr.Bold, "b"), (Attr.Italic, "i"), (Attr.Underline, "u"), (Attr.DoubleUnderline, "uu"), (Attr.Strikeout, "s"), (Attr.Superscript, "^"), (Attr.Subscript, "_"), (Attr.SmallCaps, "sc")];

        // libwpd leaves the words for a face out of a font's name.
        private static string Family(string name)
            => string.Join(' ', System.Text.RegularExpressions.Regex.Replace(name, "(?i)bold|demi|extended|extra|headline|light|medium|normal|regular|standaard|standard|-WP", "").Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries));

        private static string Squeeze(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c) && c != HeaderFooter.PageNumber));

        public static Content Of(WpDocument doc)
        {
            var content = new Content();
            var state = new TextState(doc.InitialFontName, doc.InitialFontSize);
            var paragraph = new System.Text.StringBuilder();
            var look = "";
            Justification? line = null;   // set by [Center] or [Flsh Rgt]

            void End()
            {
                if (paragraph.Length > 0) content.Paragraphs.Add(look + ":" + paragraph);
                paragraph.Clear();
                line = null;
            }

            foreach (var e in doc.Slice(0, doc.Count))
            {
                switch (e.Kind)
                {
                    case CodeKind.Char:
                    {
                        var c = e.Value is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF) ? char.ConvertFromUtf32(e.Value) : "?";
                        if (string.IsNullOrWhiteSpace(c) || e.Value is 0xAD or 0x200B) break;
                        if (paragraph.Length == 0) look = string.Create(CultureInfo.InvariantCulture, $"{line ?? state.Justification} {state.LineSpacing:0.0}");
                        paragraph.Append(c);
                        content.Text.Add(c);
                        var scale = state.Has(Attr.ExtraLarge) ? 2 : state.Has(Attr.VeryLarge) ? 1.5 : state.Has(Attr.Large) ? 1.2 : state.Has(Attr.Small) ? 0.8 : state.Has(Attr.Fine) ? 0.6 : 1;
                        // libwpd gives whole points, and shows redlined text in a colour of its own.
                        var colour = state.Has(Attr.Redline) || state.Color == 0xFF3333 ? 0xFF3333 : state.Color;
                        content.Formatting.Add($"{c}[{string.Concat(Attributes.Where(a => state.Has(a.Attribute)).Select(a => a.Name))} {Family(state.FontName)} {Math.Round(state.FontSize * scale, MidpointRounding.AwayFromZero)} {colour:X6}]");
                        break;
                    }
                    case CodeKind.Center or CodeKind.FlushRight:
                        if (paragraph.Length == 0) line = e.Kind == CodeKind.Center ? Justification.Center : Justification.Right;
                        break;
                    case CodeKind.HardReturn or CodeKind.HardPage or CodeKind.ColumnBreak or CodeKind.Cell:
                        End();
                        break;
                    case CodeKind.TableStart:
                        End();
                        content.Tables.Add($"{e.Value}x{e.TableRows}");
                        break;
                    case CodeKind.Justification:
                        // For libwpd this starts a new paragraph.
                        if (e.Value != (int)state.Justification) End();
                        state.Apply(e);
                        break;
                    case CodeKind.Footnote:
                        content.Objects.Add((e.Value == 1 ? "endnote " : "footnote ") + Squeeze(e.NoteText));
                        break;
                    case CodeKind.TextBox when e.Data is TextBoxData box:
                        content.Objects.Add("box " + Squeeze(box.Text));
                        break;
                    case CodeKind.Picture or CodeKind.Equation or CodeKind.FormField or CodeKind.HorizontalLine:
                        content.Objects.Add("picture");
                        break;
                    default:
                        state.Apply(e);
                        break;
                }
            }

            End();
            var page = doc.Page;
            // The port gives a page span the narrowest side margins used on it, and a top or bottom margin set anywhere on the
            // first page, counting one right after its page break; the document keeps those set after its text as codes.
            var broken = false;
            var onFirst = Enumerable.Range(0, doc.Count).TakeWhile(i => !(broken && doc[i].IsChar) && (broken |= doc[i].Kind == CodeKind.HardPage) is var _).Select(i => doc[i].Data).OfType<MarginChange>().ToList();
            var left = onFirst.Aggregate(page.Left, (now, m) => Math.Min(now, m.Left ?? now));
            var right = onFirst.Aggregate(page.Right, (now, m) => Math.Min(now, m.Right ?? now));
            var top = onFirst.Aggregate(page.Top, (now, m) => m.Top ?? now);
            var bottom = onFirst.Aggregate(page.Bottom, (now, m) => m.Bottom ?? now);
            content.Page.Add(string.Create(CultureInfo.InvariantCulture, $"{page.Width:0.0}x{page.Height:0.0} margins {left:0.0} {right:0.0} {top:0.0} {bottom:0.0}"));
            foreach (var (name, text) in new[] { ("header", page.Header), ("header B", page.HeaderB), ("footer", page.Footer), ("footer B", page.FooterB) })
                if (Squeeze(text?.Text ?? "") is { Length: > 0 } words) content.Page.Add(name + " " + words);
            return content;
        }
    }
}
