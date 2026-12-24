using Majorsilence.Forms;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Layout;

namespace Majorsilence.WP;

public sealed partial class MainForm
{
    private BatesStamp bates = new("");

    private ToolStripMenuItem ReferencesMenu() => SubMenu("Re&ferences and Legal",
        SubMenu("&Mark for Contents",
            Item("Mark.Contents1", "Level &1", () => MarkForContents(1)),
            Item("Mark.Contents2", "Level &2", () => MarkForContents(2)),
            Item("Mark.Contents3", "Level &3", () => MarkForContents(3))),
        Item("Tools.TableOfContents", "Table of &Contents", () => GenerateTable(GeneratedTables.Contents)),
        Sep(),
        Item("Mark.Citation", "Mark C&itation...", () => { using var dialog = new CitationDialog(view); dialog.ShowDialog(this); }),
        Item("Tools.TableOfAuthorities", "Table of &Authorities", () => GenerateTable(GeneratedTables.Authorities)),
        Sep(),
        Item("Format.PleadingPaper", "&Pleading Paper...", () => ShowProperties(panel.PageProperties.PleadingBox, 1)),
        Item("File.Bates", "&Bates Numbering...", ShowBates));

    private void MarkForContents(int level)
    {
        var text = Marks.Tidy(view.SelectedText);
        if (text.Length == 0) MessageBox.Show(this, "Select the text to list first.", "Table of Contents", MessageBoxButtons.OK, MessageBoxIcon.Information);
        else view.InsertMark(new MarkData(MarkKind.Contents, text, Category: level));
    }

    private void GenerateTable(int table)
    {
        var title = table == GeneratedTables.Contents ? "Table of Contents" : "Table of Authorities";
        if (view.GenerateTable(table) is not { } entries)
            MessageBox.Show(this, "Put the caret outside the table first.", title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        else if (entries == 0)
            MessageBox.Show(this, table == GeneratedTables.Contents ? "There is nothing to list. Give headings the Heading 1 style, or mark text for the contents." : "There is nothing to list. Mark some citations first.",
                title, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowBates()
    {
        if (!ConfirmMarks("Bates Numbering")) return;
        var pages = view.TextLayout.Pages.Count;
        using var dialog = new BatesDialog(bates, pages);
        var answer = dialog.ShowDialog(this);
        if (answer is not (DialogResult.Yes or DialogResult.No)) return;
        var stamp = dialog.Stamp;
        try
        {
            if (answer == DialogResult.Yes)
            {
                using var save = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", Title = "Save as PDF", FileName = stamp.For(0), DefaultExt = "pdf" };
                if (save.ShowDialog(this) != DialogResult.OK) return;
                WritePdf(Path.HasExtension(save.FileName) ? save.FileName : save.FileName + ".pdf", stamp);
            }
            else
            {
                using var printDoc = DocumentPrinter.Create(current.Document, view.TextLayout, current.Title, stamp);
                printDoc.Print();
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, e.Message, "Bates Numbering", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        bates = stamp with { Start = stamp.Start + pages };   // the next document goes on from here
    }
}
