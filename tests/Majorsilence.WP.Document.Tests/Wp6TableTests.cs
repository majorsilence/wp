using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6TableTests
{
    private static WpDocument Table(TableData data, int columns)
    {
        var items = new List<Element> { new(CodeKind.TableStart, columns, data) };
        for (var cell = 0; cell < columns * data.Rows; cell++)
        {
            if (data.SpanOf(cell) > 0) items.AddRange(WpDocument.ToElements("c" + cell));
            items.Add(new Element(CodeKind.Cell));
        }

        var doc = WpDocument.FromText("after");
        doc.Insert(0, items);
        return doc;
    }

    private static TableData Read(WpDocument doc)
        => Enumerable.Range(0, doc.Count).Select(i => doc[i]).Single(e => e.Kind == CodeKind.TableStart).TableDef;

    [Theory]
    [InlineData(TableBorders.Grid)]
    [InlineData(TableBorders.Outside)]
    [InlineData(TableBorders.None)]
    public void Joins_fills_header_rows_and_borders_are_written_and_read_back(TableBorders borders)
    {
        // Three columns, three rows; the first two cells of row 2 and all of row 3 are joined.
        var data = new TableData(3, null, [1, 2, 3], borders, [1, 1, 1, 2, 0, 1, 3, 0, 0], [0xFF8000, -1, -1, 0x336699, -1, -1, -1, -1, -1], 1);
        var doc = Table(data, 3);

        var saved = CrossCheck.Write(doc);
        var read = Wp6Format.Read(saved);
        var back = Read(read);

        Assert.Equal((3, borders, 1), (back.Rows, back.Borders, back.HeaderRows));
        Assert.Equal(data.Spans, back.Spans);
        Assert.Equal(data.Fill, back.Fill);
        Assert.Equal(doc.GetText(), read.GetText());
        Assert.Equal(saved, CrossCheck.Write(read));
    }

    [Fact]
    public void Changing_a_table_read_from_a_file_rewrites_it()
    {
        var read = Wp6Format.Read(CrossCheck.Write(Table(new TableData(2, null, null, Spans: [2, 0, 1, 1]), 2)));
        var at = Enumerable.Range(0, read.Count).Single(i => read[i].Kind == CodeKind.TableStart);

        read.Replace(at, 1, [read[at].WithTable(t => t with { Spans = null })], "Split", false);
        var again = Wp6Format.Read(CrossCheck.Write(read));

        Assert.Null(Read(again).Spans);
        Assert.Equal(read.GetText(), again.GetText());
    }

    // A table can be ended by a single byte rather than a group; such tables stayed hidden codes.
    [Fact]
    public void A_table_ended_by_the_one_byte_code_is_shown_and_written_back()
    {
        TestSet.RequireOrSkip();
        var file = File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", "Ecclesiastes.wpd"));
        static List<string> Shapes(WpDocument doc) => [.. doc.Slice(0, doc.Count).Where(e => e.Kind == CodeKind.TableStart).Select(e => $"{e.Value}x{e.TableRows}")];

        var doc = Wp6Format.Read(file);

        Assert.Equal(11, Shapes(doc).Count);
        Assert.Equal(Shapes(LegacyFormats.Import(file)), Shapes(doc));
        Assert.Equal(file, Wp6Format.Write(doc));
    }
}
