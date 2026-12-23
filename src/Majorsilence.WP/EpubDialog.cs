using Majorsilence.Forms;
using Majorsilence.WP.Document.Formats;

namespace Majorsilence.WP;

/// <summary>Asks for the title, author, language and cover of an eBook.</summary>
internal sealed class EpubDialog : Form
{
    private readonly TextBox title = new() { Left = 110, Top = 12, Width = 290 };
    private readonly TextBox author = new() { Left = 110, Top = 44, Width = 290 };
    private readonly TextBox language = new() { Left = 110, Top = 76, Width = 80 };
    private readonly TextBox cover = new() { Left = 110, Top = 108, Width = 200 };

    public EpubDialog(string initialTitle)
    {
        Text = "Publish to eBook";
        Width = 428;
        Height = 250;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        title.Text = initialTitle;
        var culture = System.Globalization.CultureInfo.CurrentCulture.Name;
        language.Text = EpubFormat.IsLanguage(culture) ? culture : "en";
        foreach (var (text, box, y) in new[] { ("Title:", title, 15), ("Author:", author, 47), ("Language:", language, 79), ("Cover picture:", cover, 111) })
        {
            Controls.Add(new Label { Text = text, Left = 12, Top = y, Width = 96 });
            Controls.Add(box);
        }

        Controls.Add(new Label { Text = "such as en or fr-CA", Left = 200, Top = 79, Width = 200 });
        var browse = new Button { Text = "Browse...", Left = 318, Top = 107, Width = 82 };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Pictures (*.png;*.jpg;*.jpeg;*.gif)|*.png;*.jpg;*.jpeg;*.gif", Title = "Cover picture" };
            if (dialog.ShowDialog(this) == DialogResult.OK) cover.Text = dialog.FileName;
        };
        Controls.Add(browse);
        Controls.Add(new Label { Text = "Chapters start at text in the Heading 1 style.", Left = 12, Top = 142, Width = 388 });
        var ok = new Button { Text = "Save...", Left = 224, Top = 172, Width = 84, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 316, Top = 172, Width = 84, DialogResult = DialogResult.Cancel };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    internal TextBox LanguageBox => language;

    internal TextBox CoverBox => cover;

    /// <summary>Gets what was typed, or null and the reason why it cannot be used.</summary>
    public EpubInfo? Read(out string problem)
    {
        problem = "";
        var tag = language.Text.Trim();
        if (!EpubFormat.IsLanguage(tag)) { problem = "Give the language as a tag such as en or fr-CA."; return null; }
        byte[]? picture = null;
        if (cover.Text.Trim() is { Length: > 0 } path)
        {
            try { picture = File.ReadAllBytes(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { problem = "The cover picture could not be read: " + e.Message; return null; }
            if (!EpubFormat.IsCover(picture)) { problem = "The cover picture must be a PNG, JPEG or GIF file."; return null; }
        }

        return new EpubInfo(title.Text.Trim(), author.Text.Trim(), tag, picture);
    }
}
