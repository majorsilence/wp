using System.IO.Compression;
using System.Text;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class ThesaurusTests
{
    // Written for these tests in the MyThes format; not taken from any thesaurus.
    private const string Fixture = """
        UTF-8
        car|1
        (noun)|motorcar|vehicle (generic term)
        care|1
        (verb)|mind|neglect (antonym)
        city|1
        (noun)|town
        give up|1
        (verb)|quit
        glad|2
        (adj)|happy|cheery (similar term)|merry (related term)|sad (antonym)
        (noun)|gladiolus
        hop|2
        (verb)|leap
        (noun)|jump
        hope|2
        (noun)|wish
        (verb)|trust
        sing|1
        (verb)|chant
        singe|1
        (verb)|scorch
        café|1
        (noun)|coffee bar
        """;

    private static Thesaurus Open() => Thesaurus.Load(new MemoryStream(Encoding.UTF8.GetBytes(Fixture)));

    [Fact]
    public void Reads_meanings_and_relations()
    {
        var t = Open();
        Assert.Equal(10, t.Count);
        var glad = t.LookUp("GLAD")!;
        Assert.Equal("glad", glad.Word);
        Assert.Equal(["adj", "noun"], glad.Meanings.Select(m => m.PartOfSpeech));
        Assert.Equal(
            [new("happy", WordRelation.Synonym), new("cheery", WordRelation.Similar), new("merry", WordRelation.Related), new("sad", WordRelation.Antonym)],
            glad.Meanings[0].Words);
        Assert.Equal(new RelatedWord("vehicle", WordRelation.Broader), t.LookUp("car")!.Meanings[0].Words[1]);
        Assert.Equal("coffee bar", t.LookUp("café")!.Meanings[0].Words[0].Text);
        Assert.Equal("quit", t.LookUp(" give  up ")!.Meanings[0].Words[0].Text);
        Assert.Null(t.LookUp("missing"));
        Assert.Null(t.LookUp(""));
    }

    [Theory]
    [InlineData("cars", "car")]
    [InlineData("cities", "city")]
    [InlineData("city's", "city")]
    [InlineData("city\u2019s", "city")]
    [InlineData("gladder", "glad")]
    [InlineData("gladdest", "glad")]
    [InlineData("hoping", "hope")]
    [InlineData("hopping", "hop")]
    [InlineData("hoped", "hope")]
    [InlineData("caring", "care")]
    [InlineData("singing", "sing")]
    public void Falls_back_to_the_base_form(string word, string expected) => Assert.Equal(expected, Open().LookUp(word)?.Word);

    [Fact]
    public void A_base_form_keeps_only_the_meanings_the_ending_allows()
        => Assert.Equal("trust", Assert.Single(Open().LookUp("hoped")!.Meanings).Words[0].Text);

    [Theory]
    [InlineData("glad", "happy", "happy")]
    [InlineData("Glad", "happy", "Happy")]
    [InlineData("GLAD", "happy", "HAPPY")]
    [InlineData("I", "one", "One")]
    [InlineData("glad", "Roman", "Roman")]
    public void Replacement_takes_the_capitals_of_the_word(string original, string replacement, string expected)
        => Assert.Equal(expected, Thesaurus.MatchCase(original, replacement));

    [Fact]
    public void Reads_a_compressed_file_and_rejects_other_files()
    {
        var path = Path.Combine(Path.GetTempPath(), "wp-thes-" + Guid.NewGuid().ToString("N") + ".gz");
        try
        {
            using (var gz = new GZipStream(File.Create(path), CompressionLevel.Fastest)) gz.Write(Encoding.UTF8.GetBytes(Fixture.Replace("\n", "\r\n", StringComparison.Ordinal)));
            Assert.Equal("town", Thesaurus.Load(path).LookUp("city")!.Meanings[0].Words[0].Text);
        }
        finally { File.Delete(path); }

        Assert.Throws<InvalidDataException>(() => Thesaurus.Load(new MemoryStream(Encoding.UTF8.GetBytes("just some text\n"))));
    }
}
