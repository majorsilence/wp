using System.Globalization;
using System.IO.Compression;
using System.Text;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class ImportLayoutTests
{
    private static readonly Element Break = new(CodeKind.ColumnBreak);

    private static Element Columns(int count, ColumnSettings? own = null) => new(CodeKind.Columns, count, own);

    private static Element Tabs(double interval, params double[] stops) => new(CodeKind.TabSet, 0, new TabSettings(interval, [.. stops.Select(s => new TabStop(s))], null));

    private static WpDocument Make(params object[] parts)
    {
        var doc = new WpDocument();
        doc.Insert(0, parts.SelectMany(p => p is string s ? WpDocument.ToElements(s) : [(Element)p]).ToList());
        return doc;
    }

    // The document as letters and codes, with what the codes set.
    private static string Say(WpDocument doc)
    {
        var sb = new StringBuilder(string.Create(CultureInfo.InvariantCulture, $"{doc.Page.Columns}/{doc.Page.ColumnGap:0.##}/{doc.Page.TabInterval:0.##}/{string.Join(',', doc.Page.TabStops.Select(t => t.ToString("0.##")))}|"));
        static string List(IEnumerable<double> values) => string.Join(',', values.Select(v => v.ToString("0.##", CultureInfo.InvariantCulture)));
        foreach (var e in doc.Slice(0, doc.Count))
            sb.Append(e.Kind switch
            {
                CodeKind.Char => char.ConvertFromUtf32(e.Value),
                CodeKind.HardReturn => "¶",
                CodeKind.Tab => ">",
                CodeKind.Columns => "[" + e.Value + (e.Data is ColumnSettings c ? ":" + List(c.Widths) + ";" + List(c.Gaps) : "") + "]",
                CodeKind.TabSet when e.Data is TabSettings t => "{" + List([t.Interval]) + (t.Stops.Count > 0 ? ":" + List(t.Stops.Select(s => s.At)) : "") + "}",
                _ => "<" + e.Kind + ">",
            });
        return sb.ToString();
    }

    private static void Both(WpDocument doc, string expected)
    {
        Assert.Equal(expected, Say(DocxFormat.Read(DocxFormat.Write(doc))));
        Assert.Equal(expected, Say(OdtFormat.Read(OdtFormat.Write(doc))));
    }

    [Fact]
    public void Columns_that_start_and_stop_are_read_back()
        => Both(Make("a\n", Columns(2), "b\nc", Break, "d\n", Columns(3), "e\n", Columns(1), "f"), "1/0.5/0.5/|a¶[2]b¶c<ColumnBreak>d¶[3]e¶[1]f");

    [Fact]
    public void A_column_break_where_the_columns_end_is_no_page_break()
    {
        var doc = Make(Columns(2), "a", Break, "b", Break, Columns(1), "c", Break, "d");
        Assert.Equal([false, true, false, false], ExportModel.Build(doc).Select(p => p.ColumnBreakBefore));
        Both(doc, "2/0.5/0.5/|a<ColumnBreak>b¶[1]c¶d");
    }

    [Fact]
    public void Columns_for_the_whole_document_stay_a_setting()
    {
        var doc = Make("a", Break, "b\n", Columns(1), "c");
        doc.Page.Columns = 2;
        doc.Page.ColumnGap = 0.25;
        Both(doc, "2/0.25/0.5/|a<ColumnBreak>b¶[1]c");
    }

    [Fact]
    public void Columns_of_different_widths_are_read_back()
        => Both(Make("a\n", Columns(2, new ColumnSettings([2, 4], [0.5], null)), "b\n", Columns(2), "c\n", Columns(3, new ColumnSettings([1, 2, 3], [0.25, 0.25], null)), "d"),
            "1/0.5/0.5/|a¶[2:2,4;0.5]b¶[2]c¶[3:1,2,3;0.25,0.25]d");

    [Fact]
    public void Different_columns_from_the_first_word_on_and_to_wpd()
    {
        var doc = Make(Columns(2, new ColumnSettings([2, 4], [0.5], null)), "b");
        Both(doc, "1/0.5/0.5/|[2:2,4;0.5]b");
        doc.Insert(0, WpDocument.ToElements("a\n"));
        Assert.Equal("a¶[2:2,4;0.5]b", Say(Wp6Format.Read(CrossCheck.Write(doc))).Split('|')[1]);
    }

    [Fact]
    public void A_table_may_begin_and_end_the_columns()
    {
        Element table = new(CodeKind.TableStart, 1, new TableData(1, null)), cell = new(CodeKind.Cell);
        Both(Make("a\n", Columns(2), table, "x", cell, Columns(1), "b"), "1/0.5/0.5/|a¶[2]<TableStart>x<Cell>[1]b");
        Both(Make(table, "x", cell, new Element(CodeKind.HardPage), "b"), "1/0.5/0.5/|<TableStart>x<Cell><HardPage>b");
        // An empty line after the table is somebody's own.
        Both(Make(Columns(2), table, "x", cell, "\n", Columns(1), "b"), "2/0.5/0.5/|<TableStart>x<Cell>¶[1]b");
    }

    [Fact]
    public void A_break_before_a_table_is_kept()
    {
        Element table = new(CodeKind.TableStart, 1, new TableData(1, null)), cell = new(CodeKind.Cell), page = new(CodeKind.HardPage);
        Both(Make(Columns(2), "a", Break, table, "x", cell, Break, table, "y", cell, "b"), "2/0.5/0.5/|a<ColumnBreak><TableStart>x<Cell><ColumnBreak><TableStart>y<Cell>b");
        Both(Make("a", page, table, "x", cell, page, table, "y", cell, "b"), "1/0.5/0.5/|a<HardPage><TableStart>x<Cell><HardPage><TableStart>y<Cell>b");
        Both(Make("a", page, Columns(2), table, "x", cell, "b"), "1/0.5/0.5/|a<HardPage>[2]<TableStart>x<Cell>b");
    }

    [Fact]
    public void Columns_that_leave_room_at_the_side_keep_their_widths()
        => Both(Make("a\n", Columns(2, new ColumnSettings([1.5, 3], [0.5], null)), "b"), "1/0.5/0.5/|a¶[2:1.5,3;0.5]b");

    [Fact]
    public void A_page_break_where_the_columns_change_is_kept()
        => Both(Make("a", new Element(CodeKind.HardPage), Columns(2), "b"), "1/0.5/0.5/|a<HardPage>[2]b");

    [Fact]
    public void Tab_sets_are_read_back_where_they_are()
        => Both(Make("\ta\n", Tabs(0.5, 1, 2.75), "\tb\n\tc\n", Tabs(1.5), "\td\n", Tabs(0.5), "\te"), "1/0.5/0.5/|>a¶{0.5:1,2.75}>b¶>c¶{1.5}>d¶{0.5}>e");

    [Fact]
    public void Tabs_for_the_whole_document_stay_a_setting()
    {
        var doc = Make("\ta\n\tb");
        doc.Page.TabInterval = 0.75;
        Both(doc, "1/0.5/0.75/|>a¶>b");
        doc.Page.TabStops.AddRange([0.4, 3]);
        Both(doc, "1/0.5/0.75/0.4,3|>a¶>b");
    }

    [Fact]
    public void Indents_go_by_the_stops_in_force()
        => Both(Make("a\n", Tabs(0.5, 1, 1.4), new Element(CodeKind.Indent), new Element(CodeKind.Indent), "b\n", new Element(CodeKind.Indent), new Element(CodeKind.BackTab), "x\tc"),
            "1/0.5/0.5/|a¶{0.5:1,1.4}<Indent><Indent>b¶<Indent><BackTab>x>c");

    [Fact]
    public void Flush_right_is_read_back_from_both()
        => Both(Make("a", new Element(CodeKind.FlushRight), "b\n\tc"), "1/0.5/0.5/|a<FlushRight>b¶>c");

    // As Word writes them: sections that begin on a new page unless they say otherwise, no codes for what does not matter.
    [Fact]
    public void Sections_from_Word_are_understood()
    {
        const string W = "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"";
        static string P(string text, string props = "") => $"<w:p><w:pPr>{props}</w:pPr><w:r>{text}</w:r></w:p>";
        static string T(string text) => $"<w:t>{text}</w:t>";
        static string Sect(string inside) => $"<w:sectPr>{inside}</w:sectPr>";
        const string Continuous = "<w:type w:val=\"continuous\"/>", Left = "<w:tabs><w:tab w:val=\"left\" w:pos=\"4320\"/></w:tabs>";
        var body = P(T("a"), Left) + P(T("b")) + P("<w:tab/>" + T("c"), Sect("")) + P(T("d"), Left + Sect(Continuous + "<w:cols w:num=\"2\" w:space=\"360\"/>")) + P(T("e") + "<w:br w:type=\"column\"/>" + T("f"))
            + "<w:p><w:pPr><w:pageBreakBefore w:val=\"0\"/></w:pPr></w:p>" + Sect("<w:cols w:num=\"2\" w:space=\"720\"/>");
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open()))
            writer.Write($"<w:document {W}><w:body>{body}</w:body></w:document>");
        Assert.Equal("1/0.25/0.5/3|a¶b¶{0.5}>c¶[2]{0.5:3}d<HardPage>[2:3,3;0.5]e<ColumnBreak>f¶", Say(DocxFormat.Read(ms.ToArray())));
    }
}
