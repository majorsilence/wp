using Majorsilence.Forms;
using Majorsilence.WP.Controls;

namespace Majorsilence.WP;

/// <summary>Finds and replaces text.</summary>
internal sealed class FindTextPage : PanelPage
{
    private readonly TextBox find;
    private readonly TextBox replace;
    private readonly CheckBox matchCase;
    private readonly Label status;

    public FindTextPage(DocumentView view) : base(view)
    {
        find = Field("Find");
        replace = Field("Replace with");
        matchCase = Check("Match case");
        Gap(6);
        Buttons(true, ("Find next", () => Search(false)), ("Find previous", () => Search(true)));
        Buttons(false, ("Replace", ReplaceCurrent), ("Replace all", ReplaceAll));
        status = Note("", 36);
    }

    public override Control First => find;

    internal TextBox FindBox => find;

    internal TextBox ReplaceBox => replace;

    internal CheckBox CaseBox => matchCase;

    internal string Status => status.Text;

    public override void Opened(bool byCommand)
    {
        if (View.HasSelection && !View.SelectedText.Contains('\n', StringComparison.Ordinal)) find.Text = View.SelectedText;
        find.SelectAll();
        status.Text = "";
    }

    public override bool PressEnter(Control field, bool shift)
    {
        if (field == replace) ReplaceCurrent();
        else Search(shift);
        return true;
    }

    internal void Search(bool backwards)
        => status.Text = find.Text.Length == 0 ? "Type the text to find." : View.Find(find.Text, backwards, matchCase.Checked) ? "" : "Not found.";

    internal void ReplaceCurrent()
    {
        var same = matchCase.Checked ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        if (find.Text.Length > 0 && View.HasSelection && string.Equals(View.SelectedText, find.Text, same)) View.TypeText(replace.Text);
        Search(false);
    }

    internal void ReplaceAll()
    {
        if (find.Text.Length == 0) { Search(false); return; }
        var n = View.ReplaceAll(find.Text, replace.Text, matchCase.Checked);
        status.Text = n == 1 ? "Replaced 1 match." : $"Replaced {n} matches.";
    }
}

/// <summary>Finds a code in the document, and removes or replaces all codes of a kind.</summary>
internal sealed class FindCodesPage : PanelPage
{
    private readonly ComboBox find;
    private readonly ComboBox with;
    private readonly Label status;

    public FindCodesPage(DocumentView view) : base(view)
    {
        find = Choice("Find code");
        foreach (var c in CodeSearch.Codes) find.Items.Add(c.Label);
        with = Choice("Replace with");
        Gap(6);
        Buttons(true, ("Find next", () => Search(false)), ("Find previous", () => Search(true)));
        Buttons(false, ("Replace all", ReplaceAll));
        status = Note("", 36);
        find.SelectedIndex = 0;
        find.SelectedIndexChanged += (_, _) => FillReplacements();
        FillReplacements();
    }

    public override Control First => find;

    internal ComboBox CodeBox => find;

    internal ComboBox WithBox => with;

    internal string Status => status.Text;

    private CodeSpec Code => CodeSearch.Codes[Math.Max(0, find.SelectedIndex)];

    private void FillReplacements()
    {
        with.Items.Clear();
        with.Items.Add("(delete the code)");
        foreach (var c in CodeSearch.Codes.Where(c => Code.CanReplaceWith(c))) with.Items.Add(c.Label);
        with.SelectedIndex = 0;
        status.Text = "";
    }

    internal void Search(bool backwards)
    {
        var at = CodeSearch.Find(View.Document, Code, backwards ? View.Selection.Start : View.Selection.End, backwards);
        if (at < 0) { status.Text = "No " + Code.Label + " codes in the document."; return; }
        View.Select(at, at + 1);
        status.Text = "";
    }

    internal void ReplaceAll()
    {
        var target = with.SelectedIndex <= 0 ? null : CodeSearch.Codes.Where(c => Code.CanReplaceWith(c)).ElementAtOrDefault(with.SelectedIndex - 1);
        var n = CodeSearch.ReplaceAll(View.Document, Code, target);
        View.CaretIndex = Math.Min(View.CaretIndex, View.Document.Count);
        status.Text = n == 0 ? "No " + Code.Label + " codes found." : n + (n == 1 ? " code " : " codes ") + (target is null ? "deleted." : "replaced.");
    }
}
