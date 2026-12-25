using Majorsilence.Forms;
using Majorsilence.Forms.Automation;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Macros;
using Xunit;

namespace Majorsilence.WP.Tests;

/// <summary>What a screen reader is told.</summary>
[Collection("process-wide UI state")]
public sealed class AccessibilityTests
{
    public AccessibilityTests() => HeadlessRenderer.Use();

    // Parts the framework builds inside a control that has a name, and things with nothing to say.
    private static readonly string[] Unnamed = ["separator", "label", "group", "scrollbar", "updownbuttons"];

    private static void Walk(AutomationElement e, string path, List<string> nameless)
    {
        if (!e.Visible) return;
        var here = path + "/" + e.ControlType + (e.Name.Length > 0 ? $"[{e.Name}]" : "");
        // The buttons of the window's own title bar are the framework's.
        if (e.Name.Length == 0 && !Unnamed.Contains(e.Role) && e.ControlType != "TitleBarButton") nameless.Add(here);
        foreach (var child in e.Children) Walk(child, here, nameless);
    }

    [Fact]
    public void Everything_a_user_can_act_on_has_a_name()
    {
        var all = new List<string>();
        void Look(Form f, string what)
        {
            f.Show();
            HeadlessRenderer.CapturePng(f, f.Width, f.Height);
            Walk(AutomationProvider.BuildTree(f), what, all);
        }

        using var form = new MainForm { Width = 1200, Height = 780 };
        Look(form, "start");
        form.OpenDocument(WpDocument.FromText("words"), "Test");
        foreach (var command in new[] { "Edit.Find", "Edit.FindCode", "Insert.Symbol", "Format.Styles", "Tools.SpellCheck", "Tools.Thesaurus", "Tools.GrammarCheck", "Tools.SaveRedacted", "Format.Font" })
        {
            form.RunCommand(command);
            Look(form, command);
        }

        foreach (var d in new Form[] { new TableDialog(), new SortDialog(), new PageNumberDialog(), new HeaderFooterDialog("Header A", null), new CitationDialog(form.View),
            new BatesDialog(new BatesStamp("A"), 3), new EpubDialog("R"), new EquationDialog(null, new TextState()), new KeysDialog(["a"]), new TemplatesDialog(),
            new MacrosDialog(form.Player, null), new MacroEditDialog("M", "", form.Player), new SettingsDialog(new AppSettings()), new FormFieldDialog(null, new HashSet<string>()) })
        {
            using (d) Look(d, d.Text);
        }

        Assert.True(all.Count == 0, string.Join("\n", all.Distinct()));
    }

    [Fact]
    public void The_document_is_read_a_paragraph_at_a_time()
    {
        using var form = new MainForm();
        form.Show();
        form.OpenDocument(WpDocument.FromText("first line\nsecond line"), "Test");
        form.View.CaretIndex = 14;
        var document = Find(AutomationProvider.BuildTree(form), "Document")!;
        Assert.Equal("second line", document.Value);
    }

    private static AutomationElement? Find(AutomationElement e, string name)
        => e.Name == name && e.ControlType == nameof(DocumentView) ? e : e.Children.Select(c => Find(c, name)).FirstOrDefault(found => found is not null);
}
