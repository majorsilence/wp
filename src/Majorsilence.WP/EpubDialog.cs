using Majorsilence.Forms;
using Majorsilence.WP.Document.Formats;

namespace Majorsilence.WP;

/// <summary>Asks for the title, author, language and cover of an eBook.</summary>
internal sealed class EpubDialog : DialogForm
{
    private readonly TextBox title = new() { };
    private readonly TextBox author = new() { };
    private readonly TextBox language = new() { };
    private readonly TextBox cover = new() { };

    public EpubDialog(string initialTitle)
        : base("Publish to eBook", 388)
    {
        title.Text = initialTitle;
        var culture = System.Globalization.CultureInfo.CurrentCulture.Name;
        language.Text = EpubFormat.IsLanguage(culture) ? culture : "en";
        AddField("Title", title);
        AddField("Author", author);
        AddField("Language, such as en or fr-CA", language, width: 120);
        var browse = new Button { Text = "Browse..." };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Pictures (*.png;*.jpg;*.jpeg;*.gif)|*.png;*.jpg;*.jpeg;*.gif", Title = "Cover picture" };
            if (dialog.ShowDialog(this) == DialogResult.OK) cover.Text = dialog.FileName;
        };
        AddWithButton("Cover picture", cover, browse);
        AddNote("Chapters start at text in the Heading 1 style.");
        var ok = new Button { Text = "Save...", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        SetButtons(ok, cancel, [ok, cancel]);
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
