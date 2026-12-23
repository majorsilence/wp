using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>Saves redacted copies of real files and looks for the removed words in every byte of them.</summary>
[Collection("process-wide UI state")]
public class RedactedFileTests
{
    private static readonly string[] Endings = [".wpd", ".docx", ".odt", ".pdf", ".epub", ".txt"];

    // Every form a word could be left in: the file's bytes, zip entries and compressed PDF streams, as 8-bit or 16-bit
    // characters (a WordPerfect character word is the 16-bit form for set 0).
    private static bool Leaks(byte[] file, string word)
    {
        foreach (var part in Parts(file))
        {
            var text = Encoding.Latin1.GetString(part);
            var wide = string.Join('\0', word.ToCharArray());
            if (text.Contains(word, StringComparison.OrdinalIgnoreCase) || text.Contains(wide, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    private static IEnumerable<byte[]> Parts(byte[] file)
    {
        yield return file;
        if (file is [(byte)'P', (byte)'K', ..])
        {
            using var zip = new ZipArchive(new MemoryStream(file));
            foreach (var entry in zip.Entries)
            {
                using var content = new MemoryStream();
                using (var s = entry.Open()) s.CopyTo(content);
                yield return Encoding.Latin1.GetBytes(entry.FullName);
                yield return content.ToArray();
                // The text without its tags, for a word split over several runs.
                if (entry.FullName.EndsWith("ml", StringComparison.Ordinal))   // .xml and .xhtml
                    yield return Encoding.Latin1.GetBytes(System.Text.RegularExpressions.Regex.Replace(Encoding.UTF8.GetString(content.ToArray()).Replace("tab/>", "tab/> ", StringComparison.Ordinal), "<[^>]*>", ""));
            }
        }

        if (file is [(byte)'%', (byte)'P', (byte)'D', (byte)'F', ..])
        {
            var marker = "stream\n"u8.ToArray();
            for (var at = 0; (at = file.AsSpan(at).IndexOf(marker) is var k && k >= 0 ? at + k : -1) >= 0; at += marker.Length)
            {
                using var content = new MemoryStream();
                try
                {
                    using var z = new ZLibStream(new MemoryStream(file, at + marker.Length, file.Length - at - marker.Length), CompressionMode.Decompress);
                    z.CopyTo(content);
                }
                catch (InvalidDataException) { /* not compressed, or the end of a stream */ }

                if (content.Length > 0) yield return content.ToArray();
            }
        }
    }

    private static string PdfText(string path)
    {
        using var p = Process.Start(new ProcessStartInfo("pdftotext", [path, "-"]) { RedirectStandardOutput = true })!;
        var text = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return text;
    }

    // The text with a space for every code that is not plain formatting.
    private static string Words(WpDocument doc)
        => string.Concat(doc.Slice(0, doc.Count).Select(e => e.IsChar ? e.RevealName
            : e.Kind is CodeKind.AttrOn or CodeKind.AttrOff or CodeKind.Font or CodeKind.FontSize or CodeKind.Color ? "" : " "));

    private static void WithFolder(Action<string> test)
    {
        var dir = Directory.CreateTempSubdirectory("wp-redact-").FullName;
        try { test(dir); }
        finally { Directory.Delete(dir, true); }
    }

    private static void AssertGone(WpDocument doc, RedactionOptions options, string word, string dir, string name)
    {
        foreach (var ending in Endings)
        {
            var path = Path.Combine(dir, "copy" + ending);
            FileOperations.SaveRedacted(doc, options, path);
            var bytes = File.ReadAllBytes(path);
            Assert.False(Leaks(bytes, word), $"\"{word}\" is left in the {ending} copy of {name}");
            if (ending == ".pdf") Assert.DoesNotContain(word, PdfText(path), StringComparison.OrdinalIgnoreCase);
            else if (ending != ".epub") Assert.True(FileOperations.Load(path).Count > 0);
            File.Delete(path);
        }
    }

    [Fact]
    public void A_word_in_body_header_note_cell_and_undo_text_of_a_real_file_is_gone_from_every_format()
    {
        TestSet.RequireOrSkip();
        HeadlessRenderer.Use();
        const string word = "Electricity";
        var doc = Wp6Format.Read(File.ReadAllBytes(TestSet.Documents("WP6").Single(f => Path.GetFileName(f) == "05mechanicalservice.wpd")));
        // The real file has the word in WordPerfect's undo text. Put it in the other places and save, so that all of them are in a file.
        Assert.Contains(doc.Slice(0, doc.Count), e => e.Data is RawCode { Label: "Undo text" } raw && Encoding.Latin1.GetString(raw.Bytes).Contains(word, StringComparison.Ordinal));
        doc.InsertText(doc.Count, "\nBody Electricity ");
        doc.Insert(doc.Count, new Element(CodeKind.Footnote, 0, "Note on Electricity"));
        doc.Insert(doc.Count, [new Element(CodeKind.TableStart, 1, 1), .. WpDocument.ToElements("Cell Electricity"), new Element(CodeKind.Cell)]);
        doc.Insert(doc.Count, new Element(CodeKind.TextBox, 0, new TextBoxData("Box Electricity", 2)));
        doc.Page.Header = new HeaderFooter("Header Electricity");
        doc.Page.HeaderFooterEdited = true;
        var source = Wp6Format.Write(doc);
        doc = Wp6Format.Read(source);
        Assert.Equal("Header Electricity", doc.Page.Header?.Text);
        Assert.Contains(doc.Slice(0, doc.Count), e => e.NoteText == "Note on Electricity");
        Assert.Contains(doc.Slice(0, doc.Count), e => e.Kind == CodeKind.TableStart);
        Assert.True(Leaks(source, word));
        Assert.True(Leaks(doc.Preserved!, word));   // the note, header and box text are in the packets before the body

        WithFolder(dir =>
        {
            // The scanner sees the word in ordinary saves, so not seeing it in the copies means something.
            FileOperations.Export(doc, Path.Combine(dir, "plain.docx"));
            FileOperations.Export(doc, Path.Combine(dir, "plain.odt"));
            Assert.True(Leaks(File.ReadAllBytes(Path.Combine(dir, "plain.docx")), word));
            Assert.True(Leaks(File.ReadAllBytes(Path.Combine(dir, "plain.odt")), word));
            var none = Path.Combine(dir, "none.pdf");
            FileOperations.SaveRedacted(doc, new RedactionOptions(), none);
            Assert.Contains(word, PdfText(none), StringComparison.Ordinal);

            AssertGone(doc, new RedactionOptions { Words = [word] }, word, dir, "the edited file");

            // The same from one mark in the body.
            var at = doc.GetText().LastIndexOf("Body Electricity", StringComparison.Ordinal);
            Assert.True(at >= 0);
            for (var i = 0; i < doc.Count; i++)
                if (doc.GetText(i, 16) == "Body Electricity") { Formatting.ToggleAttribute(doc, i + 5, i + 16, Attr.Redact); break; }
            Assert.Equal(word, Assert.Single(Redaction.Marks(doc)).Text);
            AssertGone(doc, new RedactionOptions(), word, dir, "the marked file");
        });
    }

    [Fact]
    public void The_longest_word_of_every_real_wp6_document_can_be_removed()
    {
        TestSet.RequireOrSkip();
        HeadlessRenderer.Use();
        var tried = 0;
        WithFolder(dir =>
        {
            // Words such as "document" and "superscript" are in the markup of the formats, whatever the text says.
            var small = WpDocument.FromText("a b\n");
            foreach (var attribute in new[] { Attr.Superscript, Attr.Underline, Attr.Strikeout }) Formatting.ToggleAttribute(small, 0, 1, attribute);
            small.Insert(small.Count, [new Element(CodeKind.Footnote, 0, "f"), new Element(CodeKind.Footnote, 1, "e"), Element.HRt, new Element(CodeKind.TableStart, 1, 1), new Element(CodeKind.Cell)]);
            small.Page.Header = small.Page.Footer = new HeaderFooter("h");
            var markup = string.Concat(Endings.SelectMany(ending =>
            {
                var path = Path.Combine(dir, "small" + ending);
                FileOperations.SaveRedacted(small, new RedactionOptions(), path);
                return Parts(File.ReadAllBytes(path)).Select(Encoding.Latin1.GetString);
            }));
            foreach (var path in TestSet.Documents("WP6"))
            {
                var bytes = File.ReadAllBytes(path);
                if (!Wp6Format.CanRead(bytes) || bytes.Length > 200_000) continue;
                var doc = Wp6Format.Read(bytes);
                var word = System.Text.RegularExpressions.Regex.Matches(Words(doc), "[A-Za-z]{8,}").Select(m => m.Value)
                    .OrderByDescending(w => w.Length)
                    .FirstOrDefault(w => !markup.Contains(w, StringComparison.OrdinalIgnoreCase));
                if (word is null) continue;
                AssertGone(doc, new RedactionOptions { Words = [word] }, word, dir, Path.GetFileName(path));
                tried++;
            }
        });
        Assert.True(tried > 20, tried + " documents tried");
    }

    [Fact]
    public void Picture_files_are_drawn_afresh_so_their_comments_go()
    {
        HeadlessRenderer.Use();
        using var bitmap = new Majorsilence.Forms.Drawing.Bitmap(20, 10);
        using var png = new MemoryStream();
        bitmap.Save(png, Majorsilence.Forms.Drawing.Imaging.ImageFormat.Png);
        // Data after the end of a PNG is ignored by readers, and survives a plain copy.
        var doc = new WpDocument();
        doc.Load([new Element(CodeKind.Picture, 0, new PictureData([.. png.ToArray(), .. "hidden Smithereens"u8], 20, 10)), .. WpDocument.ToElements("x")]);
        WithFolder(dir =>
        {
            AssertGone(doc, new RedactionOptions { Words = ["Smithereens"] }, "Smithereens", dir, "a picture");
            var path = Path.Combine(dir, "kept.docx");
            FileOperations.SaveRedacted(doc, new RedactionOptions(), path);
            Assert.Contains(DocxFormat.Read(File.ReadAllBytes(path)).Slice(0, 1), e => e.Kind == CodeKind.Picture);
            // An existing file, such as the original, is never written over.
            Assert.Throws<IOException>(() => FileOperations.SaveRedacted(doc, new RedactionOptions(), path));
        });
    }

    [Fact]
    public void The_dialog_lists_marks_and_marked_text_is_highlighted()
    {
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(WpDocument.FromText("Pay Alexandra Smith the sum agreed"), "Test");
        var plain = HeadlessRenderer.CapturePng(form, 1100, 780);
        form.View.Select(4, 19);
        Assert.True(form.View.MarkForRedaction());
        form.View.CaretIndex = 0;
        var marked = HeadlessRenderer.CapturePng(form, 1100, 780);
        Assert.False(plain.AsSpan().SequenceEqual(marked));
        Assert.Contains("Redaction marks", FileOperations.Wp6Losses(form.View.Document)!, StringComparison.Ordinal);
        var dialog = new RedactionDialog(form.View);
        dialog.WordBox.Text = "one\n two \n\n";
        Assert.Equal(["one", "two"], dialog.Options.Words);
        Assert.Equal(["Alexandra Smith"], dialog.MarkList.Items.Cast<string>());
        dialog.Show();
        var png = HeadlessRenderer.CapturePng(dialog, dialog.Width, dialog.Height);
        if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d)
        {
            File.WriteAllBytes(Path.Combine(d, "redaction.png"), png);
            File.WriteAllBytes(Path.Combine(d, "redaction-marks.png"), marked);
            FileOperations.SaveRedacted(form.View.Document, new RedactionOptions(), Path.Combine(d, "redacted-" + Guid.NewGuid().ToString("N") + ".pdf"));
        }

        dialog.Unmark();
        Assert.Empty(dialog.MarkList.Items);
        Assert.Equal("Pay Alexandra Smith the sum agreed", form.View.Document.GetText());
    }
}
