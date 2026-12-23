using Majorsilence.Forms.Headless;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class EpubTests
{
    private static byte[] Png()
    {
        using var bitmap = new Majorsilence.Forms.Drawing.Bitmap(60, 90);
        using var png = new MemoryStream();
        bitmap.Save(png, Majorsilence.Forms.Drawing.Imaging.ImageFormat.Png);
        return png.ToArray();
    }

    /// <summary>Writes books from the real documents. Set WP_EPUB_DIR to keep them, for tools/check-epub.sh to validate.</summary>
    [Fact]
    public void Real_documents_and_a_full_featured_one_make_books()
    {
        TestSet.RequireOrSkip();
        HeadlessRenderer.Use();
        var kept = Environment.GetEnvironmentVariable("WP_EPUB_DIR");
        var dir = kept ?? Directory.CreateTempSubdirectory("wp-epub-").FullName;
        try
        {
            var made = 0;
            foreach (var path in TestSet.Documents("WP6").Concat(TestSet.Documents("WP5")).Concat(TestSet.Documents("WP3")))
            {
                var bytes = File.ReadAllBytes(path);
                if (bytes.Length > 200_000 || (!Wp6Format.CanRead(bytes) && !LegacyFormats.CanRead(bytes))) continue;
                FileOperations.WriteEpub(FileOperations.Load(path), new EpubInfo(Path.GetFileName(path)), Path.Combine(dir, made++ + "-" + Path.GetFileName(path) + ".epub"));
            }

            Assert.True(made > 40, made + " books");
            FileOperations.WriteEpub(Everything(), new EpubInfo("Everything & more", "A. Writer", "en-GB", Png()), Path.Combine(dir, "everything.epub"));
        }
        finally { if (kept is null) Directory.Delete(dir, true); }
    }

    private static WpDocument Everything()
    {
        var doc = new WpDocument();
        var items = new List<Element>();
        void Text(string t) => items.AddRange(WpDocument.ToElements(t));
        void With(int attribute, string t) { items.Add(Element.On(attribute)); Text(t); items.Add(Element.Off(attribute)); }
        void Heading(string style, string t)
        {
            var s = doc.Styles[style];
            var on = Enumerable.Range(0, Attr.Count).Where(s.Has).ToList();
            items.Add(new Element(CodeKind.FontSize, (int)(s.FontSize * 100)));
            items.AddRange(on.Select(Element.On));
            Text(t);
            items.AddRange(on.Select(Element.Off));
            items.Add(new Element(CodeKind.FontSize, 1200));
            items.Add(Element.HRt);
        }

        var deep = new TextState(TextState.DefaultFont, 12);
        deep.Apply(Element.On(Attr.SmallCaps));
        doc.Styles["Heading 4"] = deep;
        Text("Before any heading.\n");
        Heading("Heading 1", "First <chapter>");
        Text("Some ");
        foreach (var a in new[] { Attr.Bold, Attr.Italic, Attr.Underline, Attr.DoubleUnderline, Attr.Strikeout, Attr.Superscript, Attr.Subscript, Attr.SmallCaps, Attr.Redline, Attr.Large }) With(a, Attr.Name(a) + " ");
        items.Add(new Element(CodeKind.Font, 0, "Courier New"));
        Text("fixed");
        items.Add(new Element(CodeKind.Font, 0, TextState.DefaultFont));
        items.Add(new Element(CodeKind.Footnote, 0, "A footnote\nof two lines"));
        Text("\n");
        Heading("Heading 4", "Skips two levels");
        items.Add(new Element(CodeKind.Justification, (int)Justification.Center));
        items.Add(new Element(CodeKind.Picture, 0, new PictureData(Png(), 45, 67)));
        Text("\n");
        items.Add(new Element(CodeKind.Justification, (int)Justification.Full));
        items.Add(new Element(CodeKind.LineSpacing, 200));
        items.Add(new Element(CodeKind.Indent));
        Text(string.Concat(Enumerable.Repeat("An indented, justified and double-spaced paragraph. ", 5)) + "\n");
        items.Add(new Element(CodeKind.LineSpacing, 100));
        Heading("Heading 2", "Second level");
        items.Add(new Element(CodeKind.TableStart, 3, new TableData(2, null, [1, 2, 1], TableBorders.Grid, [2, 0, 1, 1, 1, 1], [0xDDDDFF, -1, -1, -1, -1, -1], 1)));
        foreach (var c in new[] { "Joined", "", "Head", "a", "b\nb2", "" }) { Text(c); items.Add(new Element(CodeKind.Cell)); }
        items.Add(new Element(CodeKind.HorizontalLine));
        items.Add(Element.HRt);
        items.Add(new Element(CodeKind.TextBox, 1, new TextBoxData("In a box\non two lines", 3)));
        Heading("Heading 1", "Second chapter");
        items.Add(new Element(CodeKind.ParaNumber, 1));
        Text("Outline item\n");
        items.Add(Element.HPg);
        Text("After a page break");
        items.Add(new Element(CodeKind.Footnote, 1, "An endnote"));
        items.Add(new Element(CodeKind.Footnote, 0, "Another footnote"));
        doc.Load(items);
        return doc;
    }

    [Fact]
    public void The_dialog_checks_the_language_and_cover()
    {
        HeadlessRenderer.Use();
        var dialog = new EpubDialog("Report");
        dialog.LanguageBox.Text = "English";
        Assert.Null(dialog.Read(out var problem));
        Assert.Contains("language", problem, StringComparison.Ordinal);
        dialog.LanguageBox.Text = "en";
        Assert.Equal(new EpubInfo("Report"), dialog.Read(out _));
        dialog.CoverBox.Text = typeof(EpubTests).Assembly.Location;
        Assert.Null(dialog.Read(out problem));
        Assert.Contains("PNG", problem, StringComparison.Ordinal);
        dialog.CoverBox.Text = "";
        dialog.Show();
        var png = HeadlessRenderer.CapturePng(dialog, dialog.Width, dialog.Height);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, "epub.png"), png);
    }
}
