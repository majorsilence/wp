using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Macros;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>Working without a pointer.</summary>
[Collection("process-wide UI state")]
public sealed class KeyboardTests
{
    public KeyboardTests() => HeadlessRenderer.Use();

    private static IEnumerable<Control> All(Form form) => form.Controls.Cast<Control>().SelectMany(Inside);

    private static IEnumerable<Control> Inside(Control c)
        => c is NumericUpDown or ComboBox or ListBox ? [c] : c.Controls.Cast<Control>().SelectMany(Inside).Prepend(c);

    private static bool Acts(Control c) => c is Button or TextBox or ComboBox or ListBox or CheckBox or NumericUpDown;

    private static string Name(Control? c) => c is null ? "(nothing)" : $"{c.GetType().Name} '{c.AccessibleName ?? c.Text}'";

    private static readonly Func<MainForm, DialogForm>[] Dialogs =
    [
        x => Prompt.Create("Go To", "Page", "1", false, out _), _ => new TableDialog(), _ => new SortDialog(), _ => new MakeItFitDialog(2),
        _ => new FormulaDialog(), _ => new FootnoteDialog(), _ => new PageNumberDialog(), _ => new HeaderFooterDialog("Header A", null),
        form => new CitationDialog(form.View), _ => new BatesDialog(new BatesStamp("A"), 3), _ => new EpubDialog("R"),
        _ => new EquationDialog(null, new TextState()), _ => new KeysDialog(["a"]), _ => new TemplatesDialog(), form => new MacrosDialog(form.Player, null),
        form => new MacroEditDialog("M", "", form.Player), _ => new SettingsDialog(new AppSettings()), _ => new FormFieldDialog(null, new HashSet<string>()),
    ];

    [Fact]
    public void Every_dialog_can_be_filled_in_and_left_with_the_keyboard()
    {
        using var form = new MainForm();
        var wrong = new List<string>();
        foreach (var make in Dialogs)
        {
            using var dialog = make(form);
            dialog.Show();
            HeadlessRenderer.CapturePng(dialog, dialog.Width, dialog.Height);
            var wanted = All(dialog).Where(c => Acts(c) && c.Visible && c.Enabled).ToList();
            Control? Focused() => All(dialog).LastOrDefault(c => c.Focused || (c is NumericUpDown && c.ContainsFocus));
            var seen = new List<Control>();
            if (Focused() is { } first) seen.Add(first);
            else wrong.Add(dialog.Text + ": nothing has the focus at first");
            for (var i = 0; i < 2 * wanted.Count + 2; i++)
            {
                HeadlessRenderer.KeyDown(dialog, Keys.Tab);
                if (Focused() is { } f) seen.Add(f);
            }

            wrong.AddRange(wanted.Except(seen).Select(c => $"{dialog.Text}: Tab never reaches {Name(c)}"));
            // Escape presses Cancel or Close. Only a dialog shown modally goes away, so the result is what shows it.
            HeadlessRenderer.KeyDown(dialog, Keys.Escape);
            if (dialog.DialogResult != DialogResult.Cancel) wrong.Add(dialog.Text + ": Escape does not cancel");
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    [Fact]
    public void A_number_reached_with_Tab_can_be_changed_and_accepted()
    {
        using var dialog = new TableDialog();
        dialog.Show();
        for (var i = 0; i < 6 && !All(dialog).OfType<NumericUpDown>().First().ContainsFocus; i++) HeadlessRenderer.KeyDown(dialog, Keys.Tab);
        HeadlessRenderer.KeyDown(dialog, Keys.Up);
        HeadlessRenderer.KeyDown(dialog, Keys.Tab);
        HeadlessRenderer.KeyDown(dialog, Keys.Up);
        HeadlessRenderer.KeyDown(dialog, Keys.Enter);
        Assert.Equal((4, 4, DialogResult.OK), (dialog.Columns, dialog.Rows, dialog.DialogResult));
    }

    [Theory]
    [InlineData("Format.Font")]
    [InlineData("Format.Page")]
    [InlineData("Format.Columns")]
    [InlineData("Format.TabSet")]
    [InlineData("Format.Styles")]
    [InlineData("Edit.Find")]
    [InlineData("Edit.FindCode")]
    [InlineData("Insert.Symbol")]
    [InlineData("Tools.SpellCheck")]
    [InlineData("Tools.Thesaurus")]
    [InlineData("Tools.GrammarCheck")]
    [InlineData("Tools.SaveRedacted")]
    public void Tab_reaches_everything_on_a_page_of_the_panel(string command)
    {
        using var form = new MainForm { Width = 1200, Height = 780 };
        form.Show();
        form.OpenDocument(WpDocument.FromText("Some wrods to look at"), "Test");
        form.RunCommand(command);
        HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        var page = form.Panel.Page!;
        var wanted = page.Controls.Cast<Control>().SelectMany(Inside).Where(c => Acts(c) && c.Visible && c.Enabled).ToList();
        page.First.Focus();
        var seen = new List<Control>();
        for (var i = 0; i < 2 * wanted.Count + 6; i++)
        {
            seen.AddRange(wanted.Where(c => c.Focused || c.ContainsFocus));
            HeadlessRenderer.KeyDown(form, Keys.Tab);
        }

        Assert.Empty(wanted.Except(seen).Select(Name));
        HeadlessRenderer.KeyDown(form, Keys.Escape);
        Assert.True(form.View.Focused);
    }

    [Fact]
    public void The_start_page_can_be_used_with_the_keyboard()
    {
        using var form = new MainForm { Width = 1200, Height = 780 };
        form.Show();
        form.Welcome();
        HeadlessRenderer.CapturePng(form, form.Width, form.Height);
        var start = form.Controls.OfType<StartPage>().Single();
        var items = Inside(start).OfType<Button>().Where(b => b.Visible && b.Enabled).ToList();
        var seen = new List<Control>();
        for (var i = 0; i < 2 * items.Count + 2; i++)
        {
            seen.AddRange(items.Where(c => c.Focused));
            HeadlessRenderer.KeyDown(form, Keys.Tab);
        }

        Assert.Empty(items.Except(seen).Select(Name));
    }
}
