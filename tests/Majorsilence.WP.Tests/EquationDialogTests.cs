using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Majorsilence.WP.Layout;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class EquationDialogTests
{
    private static readonly string? Shots = Environment.GetEnvironmentVariable("WP_SHOT_DIR");

    private static readonly string[] Samples =
    [
        @"x = \frac{-b \pm \sqrt{b^2-4ac}}{2a}", @"\sum_{i=1}^{n} i^2 = \frac{n(n+1)(2n+1)}{6}", @"\int_0^\infty e^{-x^2}\,dx = \frac{\sqrt{\pi}}{2}",
        @"f(x) = \begin{cases} x & \text{if } x \ge 0 \\ -x & \text{otherwise} \end{cases} \quad \lim_{x \to 0} \frac{\sin x}{x} = 1",
        @"\begin{pmatrix} a & b \\ c & d \end{pmatrix}^{-1} \ne \left[ \frac{1}{2} \right] \sqrt[3]{\frac{x}{y}} + \hat{x} + \vec{v} + \bar{y} + \tilde{z} + \ddot{q} + \overline{AB}",
    ];

    private static WpDocument Sample()
    {
        var doc = new WpDocument();
        var items = new List<Element>();
        foreach (var s in Samples)
        {
            items.AddRange([new Element(CodeKind.Center), new Element(CodeKind.Equation, 0, new EquationData(s)), Element.HRt]);
        }

        items.AddRange([.. WpDocument.ToElements("In a line, "), new Element(CodeKind.Equation, 0, new EquationData(@"\sum_{i=1}^n \frac{\alpha_i}{\beta^2}", false)), .. WpDocument.ToElements(" and "), new Element(CodeKind.Equation, 0, new EquationData("x_1^2+y^2", false)),
            .. WpDocument.ToElements(" sit on the text's baseline. Some more words to fill the line and wrap around it.")]);
        doc.Load(items);
        return doc;
    }

    private static List<EquationData> Equations(WpDocument doc) => [.. Enumerable.Range(0, doc.Count).Select(i => doc[i].Data).OfType<EquationData>()];

    [Fact]
    public void Equations_are_laid_out_drawn_and_edited()
    {
        HeadlessRenderer.Use();
        using var form = new MainForm { Width = 1000, Height = 800 };
        form.Show();
        form.OpenDocument(Sample(), "Equations");
        if (Shots is not null)
        {
            File.WriteAllBytes(Path.Combine(Shots, "equations.png"), HeadlessRenderer.CapturePng(form, form.Width, form.Height));
            form.WritePdf(Path.Combine(Shots, "equations.pdf"));
            FileOperations.Export(form.View.Document, Path.Combine(Shots, "equations.docx"));
            FileOperations.Export(form.View.Document, Path.Combine(Shots, "equations.odt"));
            FileOperations.WriteEpub(form.View.Document, new EpubInfo("Equations"), Path.Combine(Shots, "equations.epub"));
        }

        var layout = form.View.TextLayout;
        foreach (var line in layout.Pages[0].Lines)
            foreach (var a in line.Atoms.Where(a => a.Equation is not null))
            {
                Assert.True(a.Equation!.Ascent <= line.Baseline && a.Equation.Descent <= line.Height - line.Baseline);
                Assert.True(line.Left + a.X + a.Width <= form.View.Document.Page.TextWidth * 72 + 0.1);
            }

        form.View.Select(1, 2);
        Assert.Equal(Samples[0], form.View.SelectedEquation?.Source);
        form.View.InsertEquation(new EquationData("y"));
        Assert.Equal("y", Equations(form.View.Document)[0].Source);
        Assert.Equal(Samples.Length + 2, Equations(form.View.Document).Count);
        form.View.Document.Undo();
        Assert.Equal(Samples[0], Equations(form.View.Document)[0].Source);

        using var dialog = new EquationDialog(new EquationData(Samples[4]), new TextState());
        Assert.True(dialog.CanAccept);
        Assert.Equal(new EquationData(Samples[4]), dialog.Equation);
        dialog.Show();
        if (Shots is not null) File.WriteAllBytes(Path.Combine(Shots, "equationdialog.png"), HeadlessRenderer.CapturePng(dialog, dialog.Width, dialog.Height));
        dialog.SourceBox.Text = @"\frac{a}{";
        Assert.False(dialog.CanAccept);
        Assert.NotEmpty(dialog.Status);
        for (var i = 0; i < EquationDialog.TemplateCount; i++)
        {
            dialog.SourceBox.Text = "";
            dialog.InsertTemplate(i);
            Assert.True(dialog.CanAccept, dialog.SourceBox.Text + ": " + dialog.Status);
        }
    }

    [Fact]
    public void A_double_click_opens_the_equation_under_it()
    {
        HeadlessRenderer.Use();
        using var view = new DocumentView { Width = 900, Height = 600 };
        using var form = new Form { Width = 900, Height = 600 };
        form.Controls.Add(view);
        form.Show();
        view.Document.Load([.. WpDocument.ToElements("ab "), new Element(CodeKind.Equation, 0, new EquationData(@"\frac{a+b+c}{d}")), .. WpDocument.ToElements(" cd")]);
        var activated = 0;
        view.EquationActivated += (_, _) => activated++;
        var hits = 0;
        for (var x = 0; x < 900; x += 12)
        {
            var before = activated;
            HeadlessRenderer.Click(form, x, 125);
            HeadlessRenderer.Click(form, x, 125);
            if (activated > before) { hits++; Assert.NotNull(view.SelectedEquation); }
        }

        Assert.InRange(hits, 2, 12);
    }

    [Fact]
    public void A_wpd_file_shows_a_picture_and_keeps_the_equation()
    {
        var doc = Sample();
        var bytes = Majorsilence.WP.Document.Tests.CrossCheck.Write(doc, DrawingRenderer.ToRaster, EquationPainter.ToPicture);
        if (Shots is not null) File.WriteAllBytes(Path.Combine(Shots, "equations.wpd"), bytes);
        var back = Wp6Format.Read(bytes);
        Assert.Equal(Equations(doc).Select(e => (e.Source, e.Display)), Equations(back).Select(e => (e.Source, e.Display)));
        Assert.Equal(doc.GetText(), back.GetText());

        // Saved again unchanged it does not grow; changed, it is drawn again.
        Assert.Equal(bytes.Length, Majorsilence.WP.Document.Tests.CrossCheck.Write(back, DrawingRenderer.ToRaster, EquationPainter.ToPicture).Length);
        Formatting.SetFontSize(back, 0, back.Count, 20);
        Assert.Equal(Equations(doc).Select(e => e.Source), Equations(Wp6Format.Read(Majorsilence.WP.Document.Tests.CrossCheck.Write(back, DrawingRenderer.ToRaster, EquationPainter.ToPicture))).Select(e => e.Source));
        Assert.Null(FileOperations.Wp6Losses(doc));
    }
}
