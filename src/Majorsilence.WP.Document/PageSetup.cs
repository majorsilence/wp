namespace Majorsilence.WP.Document;

/// <summary>Paper size and margins, in inches.</summary>
public sealed class PageSetup
{
    /// <summary>Gets or sets the paper width.</summary>
    public double Width { get; set; } = 8.5;

    /// <summary>Gets or sets the paper height.</summary>
    public double Height { get; set; } = 11;

    /// <summary>Gets or sets the left margin.</summary>
    public double Left { get; set; } = 1;

    /// <summary>Gets or sets the right margin.</summary>
    public double Right { get; set; } = 1;

    /// <summary>Gets or sets the top margin.</summary>
    public double Top { get; set; } = 1;

    /// <summary>Gets or sets the bottom margin.</summary>
    public double Bottom { get; set; } = 1;

    /// <summary>Gets or sets whether the user changed the margins, so a file writer must write margin codes instead of keeping the ones it read.</summary>
    public bool Edited { get; set; }

    /// <summary>Gets the width of the text area.</summary>
    public double TextWidth => Math.Max(0.5, Width - Left - Right);

    /// <summary>Gets the height of the text area.</summary>
    public double TextHeight => Math.Max(0.5, Height - Top - Bottom);

    /// <summary>Copies the setup.</summary>
    public PageSetup Clone() => (PageSetup)MemberwiseClone();
}
