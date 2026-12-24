using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class LegalTests
{
    private static readonly string? Shots = Environment.GetEnvironmentVariable("WP_SHOT_DIR");

    private static MainForm Open(WpDocument doc)
    {
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(doc, "Test");
        return form;
    }

    private static void Shot(Form form, string name)
    {
        if (Shots is not null) File.WriteAllBytes(Path.Combine(Shots, name), HeadlessRenderer.CapturePng(form, form.Width, form.Height));
    }

    [Fact]
    public void A_brief_can_be_marked_and_its_tables_made_from_the_menus()
    {
        using var form = Open(WpDocument.FromText("Argument\nSmith v. Jones, 1 U.S. 2 (1900), controls. " + string.Concat(Enumerable.Repeat("The court has said so in many words. ", 60)) + "\nSee Smith at 4."));
        var doc = form.View.Document;
        form.View.Select(0, 8);
        Assert.True(form.View.ApplyStyle("Heading 1"));
        var at = doc.GetText(0, doc.Count).IndexOf("Smith v.", StringComparison.Ordinal);
        var start = Enumerable.Range(0, doc.Count).First(i => doc.GetText(0, i).Length == at && doc[i].IsChar);
        form.View.Select(start, start + "Smith v. Jones, 1 U.S. 2 (1900)".Length);
        using (var dialog = new CitationDialog(form.View))
        {
            Assert.Equal("Smith v. Jones, 1 U.S. 2 (1900)", dialog.LongBox.Text);
            dialog.ShortBox.Text = "Smith";
            dialog.MarkAll();
            Assert.Equal("2 places marked.", dialog.Status);
            dialog.Show();
            Shot(dialog, "citation.png");
        }

        using (var setup = new PageSetupDialog(doc.Page))
        {
            setup.PleadingBox.Checked = true;
            Assert.True(setup.MatchLines);
            Assert.True(setup.Apply());
            setup.Show();
            Shot(setup, "pagesetup.png");
        }

        form.View.ApplyPageSetup();
        Formatting.SetLineSpacing(doc, 0, doc.Count, Math.Round(form.View.TextLayout.PleadingSpacing, 2));
        form.View.CaretIndex = 0;
        form.RunCommand("Tools.TableOfAuthorities");
        form.RunCommand("Tools.TableOfContents");
        Assert.Contains("Smith v. Jones, 1 U.S. 2 (1900)\t", doc.GetText(), StringComparison.Ordinal);
        Assert.NotNull(Marks.Table(doc, 0));
        Assert.NotNull(Marks.Table(doc, 1));
        // Every line of the tables stands beside a number too.
        var paper = form.View.TextLayout.Pleading()!;
        Assert.All(form.View.TextLayout.Pages[0].Lines, l => Assert.Contains(paper.Numbers, n => Math.Abs(n.Baseline - doc.Page.Top * 72 - l.Top - l.Baseline) < 0.1));
        form.View.CaretIndex = 0;
        Shot(form, "brief.png");

        var losses = FileOperations.Wp6Losses(doc);
        Assert.Contains("Pleading paper", losses, StringComparison.Ordinal);
        Assert.Contains("Marks for tables", losses, StringComparison.Ordinal);
        // The marks add nothing to a WordPerfect file: the text comes back as it is.
        Assert.Equal(doc.GetText(), Wp6Format.Read(Majorsilence.WP.Document.Tests.CrossCheck.Write(doc)).GetText());
        // Citations are text someone may have wanted gone, so a redacted copy has no marks.
        var clean = Redaction.Apply(doc, new RedactionOptions { Words = ["Smith"] }).Document;
        Assert.DoesNotContain(clean.Slice(0, clean.Count), e => e.Kind == CodeKind.Mark);
        if (Shots is not null)
        {
            form.WritePdf(Path.Combine(Shots, "brief.pdf"), new BatesStamp("ABC", 41));
            File.WriteAllBytes(Path.Combine(Shots, "brief.docx"), DocxFormat.Write(doc));
            File.WriteAllBytes(Path.Combine(Shots, "brief.odt"), OdtFormat.Write(doc));
        }
    }

    [Fact]
    public void Bates_numbers_go_up_a_page_at_a_time_and_leave_the_document_alone()
    {
        var stamp = new BatesStamp("ABC-", 98, 6);
        Assert.Equal(["ABC-000098", "ABC-000099", "ABC-000100"], Enumerable.Range(0, 3).Select(stamp.For));
        using var form = Open(WpDocument.FromText("one"));
        form.View.Document.Insert(3, Element.HPg);
        var before = form.View.Document.Slice(0, form.View.Document.Count);
        form.View.Document.Modified = false;
        var dir = Directory.CreateTempSubdirectory("wp-bates-").FullName;
        try
        {
            form.WritePdf(Path.Combine(dir, "plain.pdf"));
            form.WritePdf(Path.Combine(dir, "stamped.pdf"), stamp);
            Assert.True(new FileInfo(Path.Combine(dir, "stamped.pdf")).Length > new FileInfo(Path.Combine(dir, "plain.pdf")).Length);
        }
        finally { Directory.Delete(dir, true); }
        Assert.False(form.View.Document.Modified);
        Assert.Equal(before, form.View.Document.Slice(0, form.View.Document.Count));

        using var dialog = new BatesDialog(stamp, 3);
        Assert.Equal("ABC-000098 to ABC-000100 (3 pages)", dialog.Sample);
        Assert.Equal(stamp, dialog.Stamp);
        dialog.Show();
        Shot(dialog, "bates.png");
    }
}
