using System.IO.Compression;
using System.Text;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class RowSpanTests
{
    // Three columns, four rows: the first cell goes down three rows, a two by two block sits at the bottom right.
    private static TableData Joined()
    {
        var spans = new[] { 1, 1, 1, 1, 1, 1, 1, 2, 0, 1, 2, 0 };
        var rows = Enumerable.Repeat(1, 12).ToArray();
        TableData.JoinDown(spans, rows, 3, 0, 3);
        TableData.JoinDown(spans, rows, 3, 7, 2);
        return new TableData(4, null, [1, 2, 3], Spans: spans, RowSpans: rows);
    }

    private static WpDocument Table(TableData data, int columns)
    {
        var items = new List<Element> { new(CodeKind.TableStart, columns, data) };
        for (var cell = 0; cell < columns * data.Rows; cell++)
        {
            if (!data.IsCovered(cell)) items.AddRange(WpDocument.ToElements("c" + cell));
            items.Add(new Element(CodeKind.Cell));
        }

        var doc = WpDocument.FromText("after");
        doc.Insert(0, items);
        return doc;
    }

    private static TableData Read(WpDocument doc)
        => Enumerable.Range(0, doc.Count).Select(i => doc[i]).Single(e => e.Kind == CodeKind.TableStart).TableDef;

    private static void Same(WpDocument written, WpDocument read)
    {
        Assert.Equal(Read(written).Spans, Read(read).Spans);
        Assert.Equal(Read(written).RowSpans, Read(read).RowSpans);
        Assert.Equal(written.GetText(), read.GetText());
    }

    [Fact]
    public void Joining_down_covers_the_cells_underneath()
    {
        var data = Joined();

        Assert.Equal([1, 1, 1, 1, 1, 1, 1, 2, 0, 1, 2, 0], data.Spans!);
        Assert.Equal([3, 1, 1, 0, 1, 1, 0, 2, 1, 1, 0, 0], data.RowSpans!);
        Assert.Equal(0, data.LeadOf(6, 3));
        Assert.Equal(7, data.LeadOf(11, 3));
    }

    [Fact]
    public void Row_joins_are_written_to_wordperfect_and_read_back()
    {
        var doc = Table(Joined(), 3);

        var saved = CrossCheck.Write(doc);
        var read = Wp6Format.Read(saved);

        Same(doc, read);
        Assert.Equal(saved, CrossCheck.Write(read));
    }

    [Fact]
    public void Row_joins_survive_docx_odt_and_the_libwpd_import()
    {
        var doc = Table(Joined(), 3);

        Same(doc, DocxFormat.Read(DocxFormat.Write(doc)));
        Same(doc, OdtFormat.Read(OdtFormat.Write(doc)));
        Same(doc, LegacyFormats.Import(Wp6Format.Write(doc)));
    }

    [Fact]
    public void An_exported_book_has_rowspans()
    {
        using var zip = new ZipArchive(new MemoryStream(EpubFormat.Write(Table(Joined(), 3), new EpubInfo("Title", "Author", "en", null))), ZipArchiveMode.Read);
        var pages = string.Concat(zip.Entries.Where(e => e.Name.EndsWith(".xhtml", StringComparison.Ordinal)).Select(e => new StreamReader(e.Open(), Encoding.UTF8).ReadToEnd()));

        Assert.Contains("rowspan=\"3\"", pages, StringComparison.Ordinal);
        Assert.Contains("rowspan=\"2\"", pages, StringComparison.Ordinal);
        Assert.Equal(7, pages.Split("<td").Length - 1);
    }

    // Tables with cells joined down the rows stayed hidden codes.
    [Theory]
    [InlineData("1414.wp")]
    [InlineData("cell_span.wpd")]
    [InlineData("expectation_document.wpd")]
    [InlineData("join_cells.wpd")]
    public void Sample_tables_joined_down_the_rows_are_shown_and_written_back(string name)
    {
        TestSet.RequireOrSkip();
        var file = File.ReadAllBytes(Path.Combine(TestSet.Root!, "WP6", name));
        static List<string> Shapes(WpDocument doc) => [.. doc.Slice(0, doc.Count).Where(e => e.Kind == CodeKind.TableStart)
            .Select(e => $"{e.Value}x{e.TableRows} {string.Join(',', e.TableDef.Spans ?? [])} {string.Join(',', e.TableDef.RowSpans ?? [])}")];

        var doc = Wp6Format.Read(file);
        var port = LegacyFormats.Import(file);

        Assert.Contains(doc.Slice(0, doc.Count), e => e.Kind == CodeKind.TableStart && e.TableDef.RowSpans is not null);
        Assert.Equal(Shapes(port), Shapes(doc));
        Assert.Equal(file, Wp6Format.Write(doc));
    }
}
