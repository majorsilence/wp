using Majorsilence.Wpd.Streams;
using Majorsilence.Wpg;
using Xunit;

namespace Majorsilence.Wpd.Tests;

// The .wpg files are random records made for these tests; each .raw is what libwpg 0.3 (through librevenge's raw
// drawing generator) prints for the file, so these check the port against the original.
public class WpgTests
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Wpg");

    public static TheoryData<string> Files => [.. Directory.GetFiles(Folder, "*.wpg").Select(f => Path.GetFileName(f)!).Order()];

    private static (bool Read, string Text) Dump(byte[] bytes)
    {
        var text = new StringWriter();
        var read = WpgDocument.Parse(new RvngMemoryInputStream(bytes), new RvngRawDrawingGenerator(text));
        return (read, text.ToString());
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void Matches_libwpg(string name)
    {
        var (read, text) = Dump(File.ReadAllBytes(Path.Combine(Folder, name)));

        Assert.Equal(File.ReadAllText(Path.Combine(Folder, name + ".raw")), text + "RESULT " + (read ? 1 : 0) + "\n");
    }

    [Fact]
    public void Damaged_files_neither_throw_nor_hang()
    {
        var random = new Random(1);
        foreach (var file in Directory.GetFiles(Folder, "*.wpg"))
        {
            var original = File.ReadAllBytes(file);
            for (var i = 0; i < 200; i++)
            {
                var bytes = original[..random.Next(1, original.Length + 1)];
                for (var k = 0; k < 8 && bytes.Length > 26; k++) bytes[random.Next(26, bytes.Length)] = (byte)random.Next(256);
                Dump(bytes);
            }
        }
    }

    [Fact]
    public void Data_that_is_not_a_picture_is_refused()
    {
        Assert.False(Dump([]).Read);
        Assert.False(Dump("Just some text, long enough to hold a header."u8.ToArray()).Read);
    }
}
