using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Macros;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>The layout every dialog shares.</summary>
[Collection("process-wide UI state")]
public sealed class DialogLayoutTests
{
    public DialogLayoutTests() => HeadlessRenderer.Use();

    private static void Check(DialogForm dialog, string name)
    {
        using (dialog)
        {
            dialog.Show();
            var png = HeadlessRenderer.CapturePng(dialog, dialog.Width, dialog.Height);
            if (Environment.GetEnvironmentVariable("WP_SHOT_DIR") is { } d) File.WriteAllBytes(Path.Combine(d, $"dialog-{name}.png"), png);
            var size = dialog.ClientSize;
            var shown = dialog.Controls.Cast<Control>().Where(c => c.Visible).ToList();
            Assert.NotEmpty(shown);
            foreach (var c in shown)
            {
                Assert.True(c.Left >= DialogForm.Edge && c.Top >= DialogForm.Edge && c.Right <= size.Width - DialogForm.Edge && c.Bottom <= size.Height - DialogForm.Edge,
                    $"{name}: {c.GetType().Name} '{c.Text}' at {c.Bounds} leaves the edges of {size}");
                foreach (var other in shown)
                    if (other != c) Assert.False(c.Bounds.IntersectsWith(other.Bounds), $"{name}: '{c.Text}' {c.Bounds} lies on '{other.Text}' {other.Bounds}");
                if (c is Button button) Assert.True(button.Width >= 80, name + ": " + button.Text);
            }

            // The last button ends at the lower right corner.
            Assert.Contains(shown, c => c is Button && c.Right == size.Width - DialogForm.Edge && c.Bottom == size.Height - DialogForm.Edge);
        }
    }

    [Fact]
    public void Every_dialog_keeps_to_the_layout()
    {
        using var form = new MainForm();
        Check(Prompt.Create("Go To", "Page number (1 to 3):", "1", false, out _), "prompt");
        Check(new TableDialog(), "table");
        Check(new SortDialog(), "sort");
        Check(new MakeItFitDialog(3), "makeitfit");
        Check(new FormulaDialog(), "formula");
        Check(new FootnoteDialog(), "footnote");
        Check(new PageNumberDialog(), "pagenumber");
        Check(new HeaderFooterDialog("Header A", null), "header");
        Check(new CitationDialog(form.View), "citation");
        Check(new BatesDialog(new BatesStamp("ABC", 1, 6, Justification.Right), 3), "bates");
        Check(new EpubDialog("Report"), "epub");
        Check(new EquationDialog(null, new TextState()), "equation");
        Check(new KeysDialog(["F1  Help", "F2  Search"]), "keys");
        Check(new TemplatesDialog(), "templates");
        Check(new MacrosDialog(form.Player, null), "macros");
        Check(new MacroEditDialog("Mine", "Type(\"x\")\n", form.Player), "macro");
        Check(new SettingsDialog(new AppSettings()), "settings");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void A_form_field_dialog_is_as_large_as_the_fields_of_its_kind(int kind)
    {
        var dialog = new FormFieldDialog(null, new HashSet<string>());
        dialog.Show();
        dialog.KindBox.SelectedIndex = kind;
        Check(dialog, "field-" + kind);
    }
}
