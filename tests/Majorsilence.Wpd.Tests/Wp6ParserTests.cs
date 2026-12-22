using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using Xunit;

namespace Majorsilence.Wpd.Tests;

public class Wp6ParserTests
{
    private static (WpdResult Result, string Raw) Dump(byte[] data)
    {
        var writer = new StringWriter();
        WpdResult result;
        using (var generator = new RvngRawTextGenerator(writer))
            result = WpdDocument.Parse(new RvngMemoryInputStream(data), generator);
        return (result, writer.ToString());
    }

    private static string[] WithExpectedOutput()
    {
        TestSet.RequireOrSkip();
        var documents = TestSet.Documents("WP6").Where(f => File.Exists(f + ".raw")).ToArray();
        Assert.NotEmpty(documents);
        return documents;
    }

    /// <summary>The port reports exactly what libwpd reports for every WP6 regression document.</summary>
    [Fact]
    public void Output_matches_libwpd_for_every_regression_document()
    {
        var differences = new List<string>();
        foreach (var file in WithExpectedOutput())
        {
            var (result, raw) = Dump(File.ReadAllBytes(file));
            var expected = File.ReadAllText(file + ".raw");
            if (result != WpdResult.Ok || raw != expected) differences.Add($"{Path.GetFileName(file)}: {result}");
        }

        Assert.Empty(differences);
    }

    /// <summary>Truncated and corrupted files must end in an answer, not a crash or an endless loop.</summary>
    [Fact]
    public async Task Damaged_documents_are_survived()
    {
        var documents = WithExpectedOutput();
        var work = Task.Run(() =>
        {
            var random = new Random(6);
            foreach (var file in documents)
            {
                var data = File.ReadAllBytes(file);
                for (var i = 1; i < 8; i++) Dump(data[..(data.Length * i / 8)]);

                for (var round = 0; round < 12; round++)
                {
                    var damaged = (byte[])data.Clone();
                    for (var k = 0; k < 1 + round * 3; k++) damaged[random.Next(16, damaged.Length)] = (byte)random.Next(256);
                    Dump(damaged);
                }
            }
        }, TestContext.Current.CancellationToken);

        var finished = await Task.WhenAny(work, Task.Delay(TimeSpan.FromMinutes(3), TestContext.Current.CancellationToken));
        Assert.True(finished == work, "parsing a damaged document did not finish");
        await work;
    }
}
