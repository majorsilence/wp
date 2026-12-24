using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;
using Majorsilence.WP.Pdf;
using UglyToad.PdfPig;
using UglyToad.PdfPig.AcroForms.Fields;
using Xunit;

namespace Majorsilence.WP.Tests;

[Collection("process-wide UI state")]
public class FormFieldTests
{
    private static readonly string? Shots = Environment.GetEnvironmentVariable("WP_SHOT_DIR");

    private static WpDocument Sample()
    {
        var doc = new WpDocument();
        var items = new List<Element>();
        void Text(string text) => items.AddRange(WpDocument.ToElements(text));
        void Field(FormFieldData f) => items.Add(new Element(CodeKind.FormField, 0, f));
        Text("Membership form\n\nName: ");
        Field(new FormFieldData(FormFieldKind.Text, "Name", "Ann (Smith)", 3, Required: true));
        Text("  Size: ");
        Field(new FormFieldData(FormFieldKind.List, "Size", "Medium", 1.2, Choices: "Small\nMedium\nLarge"));
        Text("\n");
        Field(new FormFieldData(FormFieldKind.CheckBox, "News", FormFieldData.Checked));
        Text(" Send me news  ");
        Field(new FormFieldData(FormFieldKind.CheckBox, "Post"));
        Text(" Post it\nComments: ");
        Field(new FormFieldData(FormFieldKind.Text, "Comments", "Caf\u00E9 \u2013 a long comment that has to go on over more than one line of the box, because there is a lot to say", 4, 4));
        items.Add(Element.HPg);
        Text("Town: ");
        Field(new FormFieldData(FormFieldKind.Text, "Town", "\u041C\u043E\u0441\u043A\u0432\u0430"));
        Text(" and again: ");
        Field(new FormFieldData(FormFieldKind.Text, "Name"));
        doc.Load(items);
        return doc;
    }

    private static MainForm Open(WpDocument doc)
    {
        HeadlessRenderer.Use();
        var form = new MainForm { Width = 1000, Height = 800 };
        form.Show();
        form.OpenDocument(doc, "Form");
        return form;
    }

    [Fact]
    public void A_pdf_has_the_fields_to_fill_in()
    {
        using var form = Open(Sample());
        var dir = Directory.CreateTempSubdirectory("wp-form-").FullName;
        try
        {
            var path = Path.Combine(dir, "form.pdf");
            form.WritePdf(path, new BatesStamp("F", 1));
            if (Shots is not null)
            {
                File.Copy(path, Path.Combine(Shots, "form.pdf"), true);
                File.WriteAllBytes(Path.Combine(Shots, "form.png"), HeadlessRenderer.CapturePng(form, form.Width, form.Height));
                FileOperations.Export(form.View.Document, Path.Combine(Shots, "form.docx"));
                FileOperations.Export(form.View.Document, Path.Combine(Shots, "form.odt"));
                FileOperations.WriteEpub(form.View.Document, new EpubInfo("Form"), Path.Combine(Shots, "form.epub"));
            }

            using var pdf = PdfDocument.Open(path);
            Assert.True(pdf.TryGetForm(out var acro));
            var fields = acro.Fields;
            Assert.Equal(["Name", "Size", "News", "Post", "Comments", "Town", "Name_2"], fields.Select(f => f.Information.PartialName));
            Assert.Equal([1, 1, 1, 1, 1, 2, 2], fields.Select(f => f.PageNumber ?? 0));
            var name = Assert.IsType<AcroTextField>(fields[0]);
            Assert.Equal("Ann (Smith)", name.Value);
            Assert.True(name.Flags.HasFlag(AcroTextFieldFlags.Required));
            var size = Assert.IsType<AcroComboBoxField>(fields[1]);
            Assert.Equal(["Small", "Medium", "Large"], size.Options.Select(o => o.Name));
            Assert.Equal(["Medium"], size.SelectedOptions);
            Assert.True(Assert.IsType<AcroCheckboxField>(fields[2]).IsChecked);
            Assert.False(Assert.IsType<AcroCheckboxField>(fields[3]).IsChecked);
            Assert.True(Assert.IsType<AcroTextField>(fields[4]).IsMultiline);
            Assert.Equal("\u041C\u043E\u0441\u043A\u0432\u0430", Assert.IsType<AcroTextField>(fields[5]).Value);

            // The field starts where the text before it ends, and the text goes through its middle.
            var page = pdf.GetPage(1);
            Assert.DoesNotContain("Ann", page.Text, StringComparison.Ordinal);   // it is in the field, not under it
            var colon = page.Letters.First(l => l.Value == ":");
            var bounds = name.Bounds!.Value;
            Assert.InRange(bounds.Left - colon.EndBaseLine.X, 2, 5);
            Assert.InRange(colon.StartBaseLine.Y, bounds.Bottom + 2, bounds.Top - 8);
            Assert.Equal(216, bounds.Width, 0.1);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Only_a_pdf_without_fields_is_left_as_it_is_and_others_are_refused()
    {
        var bytes = "%PDF-1.4 nothing"u8.ToArray();
        Assert.Same(bytes, PdfForm.AddFields(bytes, []));
        var field = new PdfFormField(0, 1, 1, 10, 10, new FormFieldData(FormFieldKind.Text, "a"), 10, 0, [], []);
        Assert.Throws<InvalidDataException>(() => PdfForm.AddFields(bytes, [field]));
        Assert.Throws<InvalidDataException>(() => PdfForm.AddFields("xref\n0 9999999\ntrailer <</Size 3 /Root 1 0 R>>\nstartxref\n0\n%%EOF"u8.ToArray(), [field]));
    }

    [Fact]
    public void A_redacted_pdf_has_no_live_fields()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("wp-form-").FullName, "r.pdf");
        try
        {
            HeadlessRenderer.Use();
            FileOperations.SaveRedacted(Sample(), new RedactionOptions { Words = ["Smith"] }, path);
            using var pdf = PdfDocument.Open(path);
            Assert.False(pdf.TryGetForm(out _));
            Assert.DoesNotContain("Smith", pdf.GetPage(1).Text, StringComparison.Ordinal);
            Assert.Contains("Medium", pdf.GetPage(1).Text, StringComparison.Ordinal);
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }

    [Fact]
    public void Fields_survive_autosave()
    {
        HeadlessRenderer.Use();
        var back = Wp6Format.Read(Majorsilence.WP.Document.Tests.CrossCheck.Write(Sample(), DrawingRenderer.ToRaster, EquationPainter.ToPicture, FormFieldPainter.ToPicture));
        string[] Of(WpDocument doc) => [.. Enumerable.Range(0, doc.Count).Select(i => doc[i].Data).OfType<FormFieldData>().Select(f => string.Join("|", f.Kind, f.Name, f.Value, f.Width, f.Lines, f.Choices, f.Required))];
        Assert.Equal(Of(Sample()), Of(back));
    }

    [Fact]
    public void The_dialog_asks_for_what_each_kind_needs()
    {
        HeadlessRenderer.Use();
        using var dialog = new FormFieldDialog(null, new HashSet<string> { "Field 1" });
        dialog.Show();
        Assert.Equal("Field 2", dialog.NameBox.Text);
        dialog.ValueBox.Text = "\u041C";
        Assert.True(dialog.CanAccept);
        Assert.Contains("cannot show", dialog.Status, StringComparison.Ordinal);
        dialog.ValueBox.Text = "";
        Assert.Empty(dialog.Status);
        Assert.True(dialog.CanAccept);
        dialog.NameBox.Text = "Field 1";
        Assert.False(dialog.CanAccept);
        dialog.NameBox.Text = "Colour";
        dialog.KindBox.SelectedIndex = 2;
        Assert.False(dialog.CanAccept);
        dialog.ChoicesBox.Text = "Red\nBlue";
        dialog.ValueBox.Text = "Green";
        Assert.False(dialog.CanAccept);
        dialog.ValueBox.Text = "Blue";
        Assert.True(dialog.CanAccept);
        Assert.Equal(new FormFieldData(FormFieldKind.List, "Colour", "Blue", 2, 1, "Red\nBlue"), dialog.Field);
        if (Shots is not null) File.WriteAllBytes(Path.Combine(Shots, "formdialog.png"), HeadlessRenderer.CapturePng(dialog, dialog.Width, dialog.Height));
    }

    [Fact]
    public void A_field_is_selected_and_replaced()
    {
        using var form = Open(Sample());
        var doc = form.View.Document;
        var at = Enumerable.Range(0, doc.Count).First(i => doc[i].Kind == CodeKind.FormField);
        form.View.Select(at, at + 1);
        Assert.Equal("Name", form.View.SelectedFormField?.Name);
        form.View.InsertFormField(form.View.SelectedFormField! with { Value = "Bob" });
        Assert.Equal("Bob", ((FormFieldData)doc[at].Data!).Value);
        doc.Undo();
        Assert.Equal("Ann (Smith)", ((FormFieldData)doc[at].Data!).Value);
    }
}
