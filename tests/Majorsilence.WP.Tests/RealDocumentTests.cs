using System.Diagnostics;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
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
}
