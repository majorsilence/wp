using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Document.Tests;

public class Wp6PictureTests
{
    private static IEnumerable<PictureData> Pictures(WpDocument doc)
        => Enumerable.Range(0, doc.Count).Select(i => doc[i].Data).OfType<PictureData>();

    [Fact]
    public void Pictures_in_wordperfect_6_files_are_read_and_survive_saving()
    {
        TestSet.RequireOrSkip();
        var found = 0;
        foreach (var path in TestSet.Documents("WP6"))
        {
            var bytes = File.ReadAllBytes(path);
            if (!Wp6Format.CanRead(bytes)) continue;
            var doc = Wp6Format.Read(bytes);
            var pictures = Pictures(doc).ToList();
            found += pictures.Count;
            Assert.All(pictures, p =>
            {
                Assert.True(p.Width > 0 && p.Height > 0 && p.Width <= doc.Page.TextWidth * 72 + 0.01, path);
                Assert.True(Wp6Format.Keeps(doc, p), path);
            });

            // Typing before the pictures must not disturb them.
            doc.Insert(0, WpDocument.ToElements("x"));
            var again = Pictures(Wp6Format.Read(Wp6Format.Write(doc))).ToList();
            Assert.Equal(pictures.Select(p => (p.Width, p.Height, Convert.ToBase64String(p.Bytes))), again.Select(p => (p.Width, p.Height, Convert.ToBase64String(p.Bytes))));
        }

        Assert.True(found >= 10, $"only {found} pictures were read");
    }

    [Fact]
    public void A_picture_from_another_file_is_not_kept()
    {
        var doc = WpDocument.FromText("x");
        doc.Insert(0, new Element(CodeKind.Picture, 0, new PictureData([1, 2, 3], 10, 10)));

        Assert.False(Wp6Format.Keeps(doc, Pictures(doc).Single()));
        Assert.Empty(Pictures(Wp6Format.Read(Wp6Format.Write(doc))));
    }
}
