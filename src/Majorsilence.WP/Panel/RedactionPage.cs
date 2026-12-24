using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Lists the text marked for redaction, takes words to remove everywhere, and saves a redacted copy.</summary>
internal sealed class RedactionPage : PanelPage
{
    private readonly ListBox marks;
    private readonly TextBox words;
    private readonly CheckBox everywhere;
    private readonly CheckBox wholeWords;
    private readonly CheckBox noPictures;
    private readonly Button goTo;
    private readonly Button unmark;
    private IReadOnlyList<RedactionMark> found = [];
    private bool stale = true;

    /// <summary>Creates the page.</summary>
    /// <param name="view">The view of the document.</param>
    /// <param name="run">Runs a command.</param>
    /// <param name="save">Asks where to save the copy, and saves it.</param>
    public RedactionPage(DocumentView view, Action<string> run, Action<RedactionOptions> save) : base(view)
    {
        marks = List("Marked text", 108);
        Buttons(false, ("Mark or unmark selection", () => run("Tools.MarkForRedaction")));
        var pair = Buttons(false, ("Go to", GoTo), ("Unmark", Unmark));
        (goTo, unmark) = (pair[0], pair[1]);
        words = Field("Words to remove everywhere, one per line", 72);
        everywhere = Check("Marked text everywhere it appears");
        everywhere.Checked = true;
        wholeWords = Check("Whole words only");
        noPictures = Check("Leave all pictures out");
        Gap(6);
        Buttons(true, ("Save redacted copy...", () => save(Options)));
        Note("Words inside pictures are not found: check pictures yourself, or leave them out. This document is not changed.", 54);
        marks.DoubleClick += (_, _) => GoTo();
    }

    public override Control First => marks.Items.Count > 0 ? marks : words;

    /// <summary>Gets what the user asked to have removed.</summary>
    public RedactionOptions Options => new()
    {
        Words = words.Text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        EverywhereMarked = everywhere.Checked,
        WholeWords = wholeWords.Checked,
        RemovePictures = noPictures.Checked,
    };

    internal ListBox MarkList => marks;

    internal TextBox WordBox => words;

    public override void DocumentShown()
    {
        stale = true;
        Sync();
    }

    public override void DocumentEdited(DocumentChange change) => stale = true;

    public override void Sync()
    {
        if (!stale) return;
        stale = false;
        var chosen = marks.SelectedIndex;
        found = Redaction.Marks(View.Document);
        marks.Items.Clear();
        foreach (var m in found)
        {
            var text = string.Join(' ', m.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            marks.Items.Add(text.Length == 0 ? "(picture, note or text box)" : text.Length > 50 ? text[..50] + "..." : text);
        }

        if (found.Count > 0) marks.SelectedIndex = Math.Clamp(chosen, 0, found.Count - 1);
        goTo.Enabled = unmark.Enabled = found.Count > 0;
    }

    public override bool PressEnter(Control field, bool shift)
    {
        if (field == marks) GoTo();
        return field == marks;
    }

    private void GoTo()
    {
        if (marks.SelectedIndex is var i && i >= 0 && i < found.Count) View.Select(found[i].Start, found[i].End);
    }

    internal void Unmark()
    {
        if (marks.SelectedIndex is not (>= 0 and var i) || i >= found.Count) return;
        Redaction.Unmark(View.Document, found[i]);
        Sync();
    }
}
