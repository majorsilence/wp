using System.Buffers.Binary;
using System.Text;

namespace Majorsilence.WP.Document.Formats;

/// <summary>A decoded bitmap: <paramref name="Rgb"/> holds three bytes a pixel, rows from the top.</summary>
public sealed record RasterImage(int Width, int Height, byte[] Rgb);

/// <summary>
/// Builds the pieces a new box needs in a WordPerfect 6 file: an image as a WPG file, a graphics box style packet and the
/// box code. Laid out as libwpd and libwpg read them; no copy of WordPerfect has checked them.
/// </summary>
internal static class Wp6PictureWriter
{
    /// <summary>Box content type: text.</summary>
    public const byte Text = 1;

    /// <summary>Box content type: an image.</summary>
    public const byte Image = 3;

    /// <summary>A WPG 1 drawing of a black line across the middle of an area, in 1/1200 inch.</summary>
    public static byte[] LineWpg(int width, int height)
    {
        var o = new List<byte>(Header(1));
        o.AddRange([0x0F, 6, 1, 0]);                      // start
        Word(o, width);
        Word(o, height);
        o.AddRange([0x02, 4, 1, 0, 12, 0]);               // solid black line, 0.01 inch wide
        o.AddRange([0x05, 8]);
        foreach (var value in new[] { 0, height / 2, width, height / 2 }) Word(o, value);
        o.AddRange([0x10, 0]);                            // end
        return o.ToArray();
    }

    /// <summary>Gets whether an image is one <see cref="LineWpg"/> made.</summary>
    public static bool IsLine(byte[] image)
    {
        if (image.Length != 26 + 26) return false;
        var width = BinaryPrimitives.ReadUInt16LittleEndian(image.AsSpan(30));
        var height = BinaryPrimitives.ReadUInt16LittleEndian(image.AsSpan(32));
        return image.AsSpan().SequenceEqual(LineWpg(width, height));
    }

    /// <summary>The picture as a whole WPG file, or null when it cannot be made into one.</summary>
    public static byte[]? ToWpg(PictureData picture, Func<PictureData, RasterImage?>? decode)
    {
        if (picture.Drawing is not null)
        {
            var bytes = picture.Bytes;
            // A WordPerfect 5 document embeds WPG 1 records without the file header.
            return bytes is [0xFF, (byte)'W', (byte)'P', (byte)'C', ..] ? bytes : [.. Header(1), .. bytes];
        }

        if (decode?.Invoke(picture) is not { Width: > 0 and <= short.MaxValue, Height: > 0 and <= short.MaxValue } image
            || image.Rgb.Length != image.Width * image.Height * 3)
            return null;

        var o = new List<byte>(Header(2));

        // Start: units per inch, 16-bit coordinates, a viewport nobody reads, then the image's corners.
        var dpi = (ushort)Math.Clamp(Math.Round(image.Width / Math.Max(picture.Width / 72, 0.01)), 1, ushort.MaxValue);
        var start = new List<byte>();
        Word(start, dpi);
        Word(start, dpi);
        start.Add(0);
        foreach (var corner in new[] { 0, 0, image.Width, image.Height, 0, 0, image.Width, image.Height }) Word(start, corner);
        Record(o, 0x01, start);

        var placement = new List<byte>();
        foreach (var value in new[] { 0, 0, 0, image.Width, image.Height }) Word(placement, value);   // no characterization, then the box
        Record(o, 0x1B, placement);

        var data = new List<byte>(6 + image.Rgb.Length);
        Word(data, image.Width);
        Word(data, image.Height);
        data.Add(8);   // 24 bits a pixel
        data.Add(0);   // uncompressed
        data.AddRange(image.Rgb);
        Record(o, 0x0E, data);
        Record(o, 0x02, []);
        if (picture.Equation is { } equation)
        {
            Hide(o, EquationMark, (equation.Display ? "1" : "0") + "\n" + equation.DrawnAs + "\n" + equation.Source);
        }
        else if (picture.Field is { } field)
        {
            Hide(o, FieldMark, field.DrawnAs + "\n" + field.Pack());
        }

        return o.ToArray();
    }

    private static readonly byte[] EquationMark = "MWP equation\0"u8.ToArray();
    private static readonly byte[] FieldMark = "MWP form field\0"u8.ToArray();

    // Text after the end of the picture, where programs do not look.
    private static void Hide(List<byte> o, byte[] mark, string hidden)
    {
        var text = Encoding.UTF8.GetBytes(hidden);
        o.AddRange(mark);
        o.AddRange(text);
        o.AddRange(BitConverter.GetBytes(text.Length));
        o.AddRange(mark);
    }

    private static string? Hidden(byte[] image, byte[] text)
    {
        var mark = text.Length;
        if (image.Length < 2 * mark + 4 || !image.AsSpan(image.Length - mark).SequenceEqual(text)) return null;
        var end = image.Length - mark - 4;
        var length = BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(end));
        if (length <= 0 || length > end - mark || !image.AsSpan(end - length - mark, mark).SequenceEqual(text)) return null;
        return Encoding.UTF8.GetString(image, end - length, length);
    }

    /// <summary>Gets the form field a picture written by <see cref="ToWpg"/> is a drawing of, or null.</summary>
    public static FormFieldData? ReadField(byte[] image)
        => Hidden(image, FieldMark)?.Split('\n', 2) is [var look, var packed] && FormFieldData.Unpack(packed) is { } field ? field with { DrawnAs = look } : null;

    /// <summary>Gets the equation a picture written by <see cref="ToWpg"/> is a drawing of, or null.</summary>
    public static EquationData? ReadEquation(byte[] image)
        => Hidden(image, EquationMark)?.Split('\n', 3) is [var display, var look, { Length: > 0 } source] ? new EquationData(source, display == "1") { DrawnAs = look } : null;

    private static byte[] Header(byte majorVersion)
    {
        var h = new byte[26];
        h[0] = 0xFF;
        h[1] = (byte)'W';
        h[2] = (byte)'P';
        h[3] = (byte)'C';
        BinaryPrimitives.WriteUInt32LittleEndian(h.AsSpan(4), (uint)h.Length);
        h[8] = 1;                // WordPerfect
        h[9] = 0x16;             // graphics
        h[10] = majorVersion;
        return h;
    }

    private static void Word(List<byte> o, int value)
    {
        o.Add((byte)value);
        o.Add((byte)(value >> 8));
    }

    private static void Record(List<byte> o, byte type, List<byte> body)
    {
        o.Add(0);      // record class
        o.Add(type);
        o.Add(0);      // no sub-records
        var length = body.Count;
        if (length <= 0xFE) o.Add((byte)length);
        else
        {
            o.Add(0xFF);
            if (length < 0x8000) Word(o, length);
            else
            {
                Word(o, 0x8000 | (length >> 16));
                Word(o, length & 0xFFFF);
            }
        }

        o.AddRange(body);
    }

    /// <summary>The data of the graphics filename packet: one child, the cached image, and an empty file name.</summary>
    public static byte[] FilenamePacket(int imagePacket)
    {
        var o = new List<byte>();
        Word(o, 1);
        Word(o, imagePacket);
        Word(o, 1);
        Word(o, 0);
        return o.ToArray();
    }

    /// <summary>The kind of box code: in the line, or anchored to its paragraph or to the page.</summary>
    public static byte BoxKind(IFloating? floating) => (byte)(floating is null ? 0 : floating.PageTop is null ? 1 : 2);

    /// <summary>A minimal box style: the box sits on the line like a character.</summary>
    public static byte[] BoxStylePacket(int width, int height, byte contentType)
    {
        var box = new List<byte>();

        void Block(params byte[] bytes)
        {
            Word(box, bytes.Length);
            box.AddRange(bytes);
        }

        Block(0, 0, 0, 0);                                        // name: not a library style, the default "Figure Box"
        Block();                                                  // counter
        Block(0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, (byte)width, (byte)(width >> 8), 0, (byte)height, (byte)(height >> 8));   // position: as a character
        if (contentType == Image) Block(0, Image, 0, 5, 0, 1, (byte)width, (byte)(width >> 8), (byte)height, (byte)(height >> 8));   // an image and its size
        else Block(0, contentType, 0);
        for (var i = 0; i < 5; i++) Block();                      // caption, border, fill, wrapping, hypertext

        var o = new List<byte>();
        Word(o, 0);   // no child packets
        Word(o, box.Count);
        o.AddRange(box);
        return o.ToArray();
    }

    /// <summary>
    /// The contents of a box code, overriding the style with this box's size, place across the line (0 left, 1 centre,
    /// 2 right) and content. The box sits in the line like a character unless <paramref name="floating"/> says where it floats.
    /// </summary>
    public static byte[] BoxContents(int width, int height, byte contentType, int alignment, IFloating? floating = null, int textWidth = 0)
    {
        var o = new List<byte>(new byte[18]);
        Word(o, 0x6000);   // overrides: positioning and content

        var position = new List<byte>();
        static int Units(double points) => (int)Math.Clamp(Math.Round(points / 72 * 1200), short.MinValue, short.MaxValue);
        var offset = Units(floating?.FloatOffset ?? 0);
        // A centred box takes no offset: one that has some is counted from the left.
        if (alignment == 1 && offset != 0) (alignment, offset) = (0, offset + (textWidth - width) / 2);
        Word(position, floating is null ? 0x6C00 : 0x7C00);   // general flags, horizontal and perhaps vertical position, width and height
        // Anchored as a character, to the paragraph or to the page.
        position.AddRange(floating is null ? [0x03, 0x02] : floating.PageTop is null ? [0x13, 0x11] : [0x13, 0x10]);
        position.Add(alignment switch { 1 => 0x09, 2 => 0x05, _ => 0x01 });   // from the margins
        Word(position, offset);
        position.AddRange([0, 0]);             // no columns
        if (floating is not null)
        {
            position.Add(0x01);                // from the paragraph or the top margin
            Word(position, Units(floating.PageTop ?? floating.FloatDrop));
        }

        position.Add(0);
        Word(position, width);
        position.Add(0);
        Word(position, height);
        Word(o, position.Count);
        o.AddRange(position);

        var content = new List<byte>();
        Word(content, contentType == Image ? 0x6000 : 0x4000);   // content type, and for an image its settings
        content.Add(contentType);
        if (contentType == Image)
        {
            Word(content, 6);
            Word(content, 0x4000);             // its own size
            Word(content, width);
            Word(content, height);
        }
        Word(o, content.Count);
        o.AddRange(content);
        return o.ToArray();
    }
}
