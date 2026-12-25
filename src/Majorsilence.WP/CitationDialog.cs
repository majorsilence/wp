using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Marks a citation for the table of authorities: here, or everywhere it stands.</summary>
internal sealed class CitationDialog : DialogForm
{
    private readonly DocumentView view;
    private readonly TextBox full = new() { };
    private readonly TextBox brief = new() { };
    private readonly ComboBox category = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label status = new() { Text = "Mark All finds both forms in the body text." };

    public CitationDialog(DocumentView view)
        : base("Mark Citation", 420)
    {
        this.view = view;
        foreach (var name in Marks.Categories) category.Items.Add(name);
        category.SelectedIndex = 0;
        full.Text = Marks.Tidy(view.SelectedText);
        AddField("Long form", full);
        AddField("Short form", brief);
        AddField("Category", category);
        AddWide(status, 36);
        var mark = new Button { Text = "Mark" };
        mark.Click += (_, _) => MarkHere();
        var all = new Button { Text = "Mark All" };
        all.Click += (_, _) => MarkAll();
        var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel };
        SetButtons(all, close, [mark, all, close]);
    }

    internal TextBox LongBox => full;

    internal TextBox ShortBox => brief;

    internal ComboBox CategoryBox => category;

    internal string Status => status.Text;

    private MarkData? Citation
    {
        get
        {
            var text = Marks.Tidy(full.Text);
            if (text.Length > 0) return new MarkData(MarkKind.Authority, text, Marks.Tidy(brief.Text), category.SelectedIndex + 1);
            status.Text = "Type the long form: it is what the table shows.";
            return null;
        }
    }

    internal void MarkHere()
    {
        if (Citation is not { } c) return;
        view.InsertMark(c);
        status.Text = "Marked at the selection.";
    }

    internal void MarkAll()
    {
        if (Citation is not { } c) return;
        var n = Marks.MarkAll(view.Document, c);
        status.Text = n == 0 ? "No places that are not marked already." : n == 1 ? "1 place marked." : n + " places marked.";
    }
}
