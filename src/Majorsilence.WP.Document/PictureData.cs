using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace Majorsilence.WP.Document;

/// <summary>An image kept in the document: its file bytes (PNG, JPEG, GIF, BMP or, from a WordPerfect file, WPG) and the size it is shown at.</summary>
/// <param name="Bytes">The image file.</param>
/// <param name="Width">The width on the page, in points.</param>
/// <param name="Height">The height on the page, in points.</param>
public sealed record PictureData(byte[] Bytes, double Width, double Height) : IFloating
{
    // Kept beside the bytes rather than in a field, which would take part in the record's equality.
    private static readonly ConditionalWeakTable<byte[], Tuple<VectorDrawing?>> Drawings = [];

    /// <summary>Gets the picture as shapes when the bytes are a WPG image, or null for a bitmap file.</summary>
    public VectorDrawing? Drawing
        => Drawings.GetValue(Bytes, static b => Tuple.Create(PixelSize(b) is null ? VectorDrawing.FromWpg(b) : null)).Item1;

    /// <summary>Gets how far, in points, a floating picture sits right of where its alignment would put it.</summary>
    public double FloatOffset { get; init; }

    /// <summary>Gets how far, in points, a floating picture sits below the top of its paragraph.</summary>
    public double FloatDrop { get; init; }

    /// <summary>Gets where a floating picture placed on the page sits, in points below the top margin, or null when it goes with its paragraph.</summary>
    public double? PageTop { get; init; }

    /// <summary>
    /// Gets the picture with another size, sitting where its side puts it. What was kept of the file's own code is dropped,
    /// so that a saved file says the new size and place.
    /// </summary>
    public PictureData Changed(double width, double height) => this with { Width = width, Height = height, FloatOffset = 0, FloatDrop = 0, PageTop = null, Wp6 = null };

    internal PictureData At(FloatPlace place) => this with { FloatOffset = place.Offset, FloatDrop = place.Drop, PageTop = place.PageTop };

    // The box code a picture was read from in a WordPerfect 6 file, and that file's header and packets, which the code
    // refers to by number: saving the same document writes the code back.
    internal Wp6Source? Wp6 { get; init; }

    // The equation this is a drawing of, which a WordPerfect 6 file keeps beside it.
    internal EquationData? Equation { get; init; }

    // The same for a form field.
    internal FormFieldData? Field { get; init; }

    // What DOCX and ODT can hold: a bitmap file as it is, a WPG drawing only once the caller has turned it into one.
    internal PictureData? ForExport(Func<PictureData, byte[]?>? rasterize)
        => Drawing is null ? this : rasterize?.Invoke(this) is { } png ? this with { Bytes = png } : null;

    /// <summary>
    /// Reads the pixel size from the file header (without decoding it) and sizes the picture at 96 dpi, shrunk to fit
    /// <paramref name="maxWidth"/> points. Returns null when the bytes are not a PNG, JPEG, GIF or BMP.
    /// </summary>
    public static PictureData? FromBytes(byte[] bytes, double maxWidth)
    {
        var size = PixelSize(bytes);
        if (size is not { } px || px.Width <= 0 || px.Height <= 0) return null;
        var w = px.Width * 0.75;
        var h = px.Height * 0.75;
        if (w > maxWidth && maxWidth > 0) { h *= maxWidth / w; w = maxWidth; }
        return new PictureData(bytes, w, h);
    }

    /// <summary>Gets the pixel width and height from an image file's header, or null if it is not recognised.</summary>
    public static (int Width, int Height)? PixelSize(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 24 && b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G')
            return ((int)BinaryPrimitives.ReadUInt32BigEndian(b[16..]), (int)BinaryPrimitives.ReadUInt32BigEndian(b[20..]));
        if (b.Length >= 10 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F')
            return (BinaryPrimitives.ReadUInt16LittleEndian(b[6..]), BinaryPrimitives.ReadUInt16LittleEndian(b[8..]));
        if (b.Length >= 26 && b[0] == 'B' && b[1] == 'M')
            return (BinaryPrimitives.ReadInt32LittleEndian(b[18..]), Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(b[22..])));
        if (b.Length >= 4 && b[0] == 0xFF && b[1] == 0xD8)
        {
            var i = 2;
            while (i + 9 < b.Length)
            {
                if (b[i] != 0xFF) { i++; continue; }
                var marker = b[i + 1];
                if (marker is 0xFF) { i++; continue; }
                if (marker is 0xD8 or 0x01 or (>= 0xD0 and <= 0xD7)) { i += 2; continue; }
                var len = BinaryPrimitives.ReadUInt16BigEndian(b[(i + 2)..]);
                if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
                    return (BinaryPrimitives.ReadUInt16BigEndian(b[(i + 7)..]), BinaryPrimitives.ReadUInt16BigEndian(b[(i + 5)..]));
                if (len < 2) return null;
                i += 2 + len;
            }
        }

        return null;
    }
}
