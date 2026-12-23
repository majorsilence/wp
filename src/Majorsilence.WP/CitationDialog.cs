using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>Marks a citation for the table of authorities: here, or everywhere it stands.</summary>
internal sealed class CitationDialog : Form
{
    private readonly DocumentView view;
    private readonly TextBox full = new() { Left = 110, Top = 12, Width = 330 };
    private readonly TextBox brief = new() { Left = 110, Top = 44, Width = 330 };
    private readonly ComboBox category = new() { Left = 110, Top = 76, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label status = new() { Left = 12, Top = 112, Width = 430, Height = 36, Text = "Mark All finds both forms in the body text." };

    public CitationDialog(DocumentView view)
    {
        this.view = view;
        Text = "Mark Citation";
        Width = 466;
        Height = 232;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        foreach (var (text, y) in new[] { ("Long form:", 15), ("Short form:", 47), ("Category:", 79) }) Controls.Add(new Label { Text = text, Left = 12, Top = y, Width = 96 });
        foreach (var name in Marks.Categories) category.Items.Add(name);
        category.SelectedIndex = 0;
        full.Text = Marks.Tidy(view.SelectedText);
        Controls.Add(full);
        Controls.Add(brief);
        Controls.Add(category);
        Controls.Add(status);
        var mark = new Button { Text = "Mark", Left = 176, Top = 154, Width = 80 };
        mark.Click += (_, _) => MarkHere();
        var all = new Button { Text = "Mark All", Left = 264, Top = 154, Width = 80 };
        all.Click += (_, _) => MarkAll();
        var close = new Button { Text = "Close", Left = 360, Top = 154, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(mark);
        Controls.Add(all);
        Controls.Add(close);
        AcceptButton = all;
        CancelButton = close;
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
