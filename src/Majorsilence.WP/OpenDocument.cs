using Majorsilence.WP.Document;

namespace Majorsilence.WP;

/// <summary>A document open in the window, with where its caret was when it was last shown.</summary>
internal sealed class OpenDocument(WpDocument document, string title)
{
    public WpDocument Document { get; } = document;

    public string Title { get; set; } = title;

    public int Caret { get; set; }
}
