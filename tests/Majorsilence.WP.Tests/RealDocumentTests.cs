using System.Diagnostics;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class RealDocumentTests
{
    [Fact]
    public void Every_readable_wp5_and_wp6_document_opens_lays_out_and_renders()
    {
        TestSet.RequireOrSkip();
        HeadlessRenderer.Use();
        var shots = Environment.GetEnvironmentVariable("WP_SHOT_DIR");
        var opened = 0;
        var slow = new List<string>();
        foreach (var path in TestSet.Documents("WP6").Concat(TestSet.Documents("WP5")).Concat(TestSet.Documents("WP4")).Concat(TestSet.Documents("WP1")).Concat(TestSet.Documents("WP3")))
        {
            var head = File.ReadAllBytes(path);
            if (!Wp6Format.CanRead(head) && !Wp5Format.CanRead(head) && !Wp1Format.CanRead(head) && !Wp42Format.CanRead(head) && !Wp3Format.CanRead(head)) continue;
            var form = new MainForm { Width = 1100, Height = 780 };
            form.Show();
            var sw = Stopwatch.StartNew();
            Assert.True(form.OpenPath(path), path);
            var pages = form.View.TextLayout.Pages.Count;
            Assert.True(pages >= 1);
            var png = HeadlessRenderer.CapturePng(form, 1100, 780);
            sw.Stop();
            if (sw.ElapsedMilliseconds > 3000) slow.Add($"{Path.GetFileName(path)} {sw.ElapsedMilliseconds} ms ({pages} pages)");
            if (shots is not null) File.WriteAllBytes(Path.Combine(shots, Path.GetFileName(path) + ".png"), png);
            // Every caret position in the document can be located.
            var doc = form.View.Document;
            for (var i = 0; i <= doc.Count; i += Math.Max(1, doc.Count / 200)) form.View.TextLayout.Locate(i);
            form.Close();
            opened++;
        }

        Assert.True(opened > 90, "only " + opened + " documents were opened");
        Assert.True(slow.Count == 0, string.Join("; ", slow));
    }

    /// <summary>Builds a document that uses most features and captures the window (set WP_SHOT_DIR to keep the images).</summary>
    [Fact]
    public void A_showcase_document_renders_with_and_without_reveal_codes()
    {
        HeadlessRenderer.Use();
        var shots = Environment.GetEnvironmentVariable("WP_SHOT_DIR");
        var items = new List<Element>();
        void Text(string t) => items.AddRange(WpDocument.ToElements(t));
        items.Add(new Element(CodeKind.Justification, (int)Justification.Center));
        items.Add(new Element(CodeKind.FontSize, 2200));
        items.Add(Element.On(Attr.Bold));
        Text("Quarterly Report");
        items.Add(Element.Off(Attr.Bold));
        items.Add(new Element(CodeKind.FontSize, 1200));
        Text("\n");
        items.Add(new Element(CodeKind.Justification, (int)Justification.Left));
        Text("\n");
        items.Add(new Element(CodeKind.ParaNumber, 1));
        Text("Summary\n");
        items.Add(new Element(CodeKind.ParaNumber, 2));
        Text("Sales grew in every region");
        items.Add(new Element(CodeKind.Footnote, 0, "Source: internal sales ledger, October."));
        Text(", led by the ");
        items.Add(Element.On(Attr.Italic));
        Text("northern");
        items.Add(Element.Off(Attr.Italic));
        Text(" territories.\n");
        items.Add(new Element(CodeKind.TextBox, 1, new TextBoxData("Highlight: revenue up 12% on the quarter.", 3.5)));
        Text("\n");
        items.Add(new Element(CodeKind.TableStart, 3, 3));
        foreach (var cell in new[] { "Region", "Q2", "Q3", "North", "410", "462", "South", "380", "401" })
        {
            items.AddRange(WpDocument.ToElements(cell));
            items.Add(new Element(CodeKind.Cell));
        }

        Text("The table above shows the figures.");
        var doc = new WpDocument();
        doc.Load(items);
        doc.Page.Header = new HeaderFooter("Acme Ltd - Confidential", Justification.Right);
        doc.Page.Footer = new HeaderFooter("Page " + HeaderFooter.PageNumber);
        var form = new MainForm { Width = 1100, Height = 780 };
        form.Show();
        form.OpenDocument(doc, "Quarterly report");
        var plain = HeadlessRenderer.CapturePng(form, 1100, 780);
        form.SetRevealCodes(true);
        var revealed = HeadlessRenderer.CapturePng(form, 1100, 780);
        form.Close();
        Assert.True(plain.Length > 5000 && revealed.Length > 5000 && !plain.AsSpan().SequenceEqual(revealed));
        if (shots is not null)
        {
            File.WriteAllBytes(Path.Combine(shots, "showcase.png"), plain);
            File.WriteAllBytes(Path.Combine(shots, "showcase-reveal-codes.png"), revealed);
        }
    }
}
