using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

/// <summary>Centre, right and decimal tab stops in the file formats.</summary>
public class TabKindTests
{
    private static readonly TabStop[] Mixed = [new(1), new(2.5, TabKind.Center), new(4, TabKind.DecimalPoint), new(5.5, TabKind.Right)];

    private static WpDocument Document(params TabStop[] stops)
    {
        var doc = WpDocument.FromText("a\tb");
        doc.Page.TabStops.AddRange(stops);
        return doc;
    }

    [Theory]
    [InlineData("wpd")]
    [InlineData("docx")]
    [InlineData("odt")]
    public void The_kinds_of_tab_stops_are_saved_and_read_back(string format)
    {
        var doc = Document(Mixed);

        var read = format switch
        {
            "wpd" => Wp6Format.Read(CrossCheck.Write(doc)),
            "docx" => DocxFormat.Read(DocxFormat.Write(doc)),
            _ => OdtFormat.Read(OdtFormat.Write(doc)),
        };

        Assert.Equal(Mixed, read.Page.TabStops.Select(t => t with { At = Math.Round(t.At, 2) }));
    }

    [Fact]
    public void A_WordPerfect_file_read_by_the_libwpd_port_has_the_same_kinds()
    {
        var read = LegacyFormats.Import(Wp6Format.Write(Document(Mixed)));

        Assert.Equal(Mixed.Select(t => t.Kind), read.Page.TabStops.Take(Mixed.Length).Select(t => t.Kind));
    }

    [Fact]
    public void A_stop_is_written_and_typed_as_a_number_and_a_letter()
    {
        Assert.Equal("2.5C", new TabStop(2.5, TabKind.Center).ToString());
        Assert.True(TabStop.TryParse("4d", out var stop));
        Assert.Equal(new TabStop(4, TabKind.DecimalPoint), stop);
        Assert.False(TabStop.TryParse("R", out _));
    }
}
