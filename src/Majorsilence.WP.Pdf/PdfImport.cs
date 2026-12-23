using System.Globalization;
using Majorsilence.WP.Document;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;

namespace Majorsilence.WP.Pdf;

/// <summary>What came out of a PDF file.</summary>
/// <param name="Document">The document rebuilt from it.</param>
/// <param name="Notes">What was left out or is in doubt, as sentences to show.</param>
public sealed record PdfImportResult(WpDocument Document, IReadOnlyList<string> Notes);

/// <summary>
/// Rebuilds a document from a PDF file. Such a file has letters at places on pages and nothing about words, lines, paragraphs or
/// columns, so those are worked out from the distances between letters: the text is meant to be readable and in order, not to
/// look the same.
/// </summary>
public static class PdfImport
{
    /// <summary>Gets whether bytes are a PDF file.</summary>
    public static bool CanRead(byte[] data) => data.AsSpan(0, Math.Min(data.Length, 1024)).IndexOf("%PDF-"u8) >= 0;

    /// <summary>
    /// Reads a PDF file. <paramref name="askPassword"/> is called when it needs a password. Throws
    /// <see cref="InvalidDataException"/> when it cannot be read.
    /// </summary>
    public static PdfImportResult Read(byte[] data, Func<string?>? askPassword = null)
    {
        try
        {
            try
            {
                using var pdf = PdfDocument.Open(data, new ParsingOptions { SkipMissingFonts = true });
                return Build(pdf);
            }
            catch (PdfDocumentEncryptedException)
            {
                var password = askPassword?.Invoke() ?? throw new InvalidDataException("This PDF file is password-protected.");
                using var pdf = PdfDocument.Open(data, new ParsingOptions { SkipMissingFonts = true, Password = password });
                return Build(pdf);
            }
        }
        catch (PdfDocumentEncryptedException)
        {
            throw new InvalidDataException("The password is wrong.");
        }
        catch (Exception e) when (e is not (InvalidDataException or OutOfMemoryException))
        {
            // The library lets all kinds of errors out of a damaged file.
            throw new InvalidDataException("This PDF file could not be read: " + e.Message, e);
        }
    }

    private static PdfImportResult Build(PdfDocument pdf)
    {
        var pages = new List<PdfPage>();
        for (var n = 1; n <= pdf.NumberOfPages; n++) pages.Add(new PdfPage(pdf.GetPage(n)));
        return new PdfRebuilder(pages).Build();
    }
}

/// <summary>How a letter looks.</summary>
internal readonly record struct Look(string Font, double Size, uint Attributes, int Color);

/// <summary>A letter; Y is its baseline, down from the top of the page.</summary>
internal readonly record struct Glyph(string Text, double X, double Right, double Y, Look Look, bool SpaceBefore);

/// <summary>A picture at a place on a page.</summary>
internal sealed record PlacedPicture(PictureData Picture, double X, double Y);

/// <summary>What is on a page, in points from its top-left corner.</summary>
internal sealed class PdfPage
{
    public double Width { get; }
    public double Height { get; }
    public List<Glyph> Glyphs { get; } = [];
    public List<PlacedPicture> Pictures { get; } = [];

    /// <summary>Gets the number of letters that do not run left to right across the page.</summary>
    public int Turned { get; }

    /// <summary>Gets the number of letters the file gives no character for.</summary>
    public int Unknown { get; }

    /// <summary>Gets whether the page is one picture without text, as a scanner makes.</summary>
    public bool Scanned { get; }

    /// <summary>Gets the number of straight lines or boxes, which a ruled table has.</summary>
    public int Rules { get; }

    public PdfPage(Page page)
    {
        var box = page.CropBox.Bounds;
        Width = page.Width;
        Height = page.Height;
        Rules = page.Paths.Count;
        var space = false;
        foreach (var letter in page.Letters)
        {
            if (string.IsNullOrWhiteSpace(letter.Value)) { space |= letter.Value is { Length: > 0 }; continue; }
            if (letter.TextOrientation != TextOrientation.Horizontal) { Turned++; continue; }
            if (letter.Value.Any(c => c is '\uFFFD' or < ' ')) { Unknown++; continue; }
            var x = letter.StartBaseLine.X - box.Left;
            var right = Math.Max(letter.EndBaseLine.X - box.Left, x);
            Glyphs.Add(new Glyph(Ligatures(letter.Value), x, right, Height - (letter.StartBaseLine.Y - box.Bottom), LookOf(letter), space));
            space = false;
        }

        foreach (var image in page.GetImages())
        {
            var (w, h) = (Math.Abs(image.BoundingBox.Width), Math.Abs(image.BoundingBox.Height));
            if (w < 12 || h < 12 || image.IsImageMask) continue;
            var whole = w > 0.8 * Width && h > 0.8 * Height;
            if (whole && Glyphs.Count > 0) continue;   // the paper, or a scan whose words are there as text
            var bytes = image.RawBytes is [0xFF, 0xD8, ..] ? image.RawBytes.ToArray() : image.TryGetPng(out var png) ? png : null;
            if (bytes is null || PictureData.FromBytes(bytes, double.MaxValue) is null) { LostPictures++; continue; }
            Scanned |= whole;
            Pictures.Add(new PlacedPicture(new PictureData(bytes, w, h), image.BoundingBox.Left - box.Left, Height - (Math.Max(image.BoundingBox.Top, image.BoundingBox.Bottom) - box.Bottom)));
        }
    }

    /// <summary>Gets the number of pictures that could not be taken over.</summary>
    public int LostPictures { get; }

    private static string Ligatures(string text) => text.Any(c => c is >= '\uFB00' and <= '\uFB06') ? text.Normalize(System.Text.NormalizationForm.FormKC) : text;

    private static Look LookOf(Letter letter)
    {
        var name = letter.FontName ?? "";
        if (name.Length > 7 && name[6] == '+') name = name[7..];
        bool Says(params string[] words) => words.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));
        var attributes = 0u;
        if (letter.FontDetails.IsBold || Says("bold", "black", "heavy")) attributes |= 1u << Attr.Bold;
        if (letter.FontDetails.IsItalic || Says("italic", "oblique")) attributes |= 1u << Attr.Italic;
        return new Look(FontName(name), Math.Clamp(Math.Round(letter.PointSize * 2) / 2, 1, 400), attributes, ColorOf(letter));
    }

    private static int ColorOf(Letter letter)
    {
        double r, g, b;
        try { (r, g, b) = letter.Color.ToRGBValues(); }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or NotImplementedException) { return 0; }
        // White is for a dark background, which does not come along; nearly black is black.
        if (Math.Min(r, Math.Min(g, b)) > 0.85 || Math.Max(r, Math.Max(g, b)) < 0.2) return 0;
        static int Byte(double v) => (int)Math.Round(Math.Clamp(v, 0, 1) * 255);
        return Byte(r) << 16 | Byte(g) << 8 | Byte(b);
    }

    private static readonly (string Start, string Name)[] Fonts =
    [
        ("TimesNewRoman", "Times New Roman"), ("Times", "Times New Roman"), ("ArialNarrow", "Arial Narrow"), ("Arial", "Arial"), ("Helvetica", "Arial"), ("CourierNew", "Courier New"), ("Courier", "Courier New"),
        ("DejaVuSansMono", "DejaVu Sans Mono"), ("DejaVuSans", "DejaVu Sans"), ("DejaVuSerif", "DejaVu Serif"),
    ];

    // "TimesNewRomanPS-BoldMT" is Times New Roman.
    internal static string FontName(string postScript)
    {
        var name = postScript.Replace(" ", "", StringComparison.Ordinal);
        foreach (var (start, known) in Fonts) if (name.StartsWith(start, StringComparison.OrdinalIgnoreCase)) return known;
        var end = name.IndexOfAny(['-', ',']);
        if (end > 0) name = name[..end];
        if (name.Length == 0) return TextState.DefaultFont;
        var words = new System.Text.StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && char.IsLower(name[i - 1])) words.Append(' ');
            words.Append(name[i]);
        }

        return words.ToString();
    }

    internal static string Number(int n) => n.ToString(CultureInfo.InvariantCulture);
}
