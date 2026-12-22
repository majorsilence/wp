// Ported from libwpg (src/lib/WPGColor.cpp, WPGBitmap.cpp, WPGDashArray.cpp, WPGXParser.cpp, libwpg_utils.cpp),
// https://sourceforge.net/p/libwpg/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2006 Ariya Hidayat (ariya@kde.org)
// Copyright (C) 2005-2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004 Marc Oude Kotte (marc@solcon.nl)
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

using System.Buffers.Binary;
using System.Globalization;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpg;

internal sealed record WpgColor(int Red = 0, int Green = 0, int Blue = 0, int Alpha = 0xFF)
{
    public string ColorString => string.Create(CultureInfo.InvariantCulture, $"#{Red:x2}{Green:x2}{Blue:x2}");

    public double Opacity => Alpha / 255.0;
}

/// <summary>A decoded bitmap, turned into the 32-bit BMP file librevenge consumers get.</summary>
internal sealed class WpgBitmap
{
    // Upstream allocates whatever the file asks for; this stops a damaged file from asking for gigabytes.
    private const long MaxPixels = 1 << 24;

    private readonly WpgColor?[] pixels;
    private readonly int width, height, vres, hres;

    public WpgBitmap(int width, int height, int verticalResolution, int horizontalResolution)
    {
        if (width < 0 || height < 0 || (long)width * height > MaxPixels) throw new InvalidDataException("The bitmap is too large.");
        this.width = width;
        this.height = height;
        vres = verticalResolution;
        hres = horizontalResolution;
        pixels = new WpgColor?[width * height];
    }

    public void SetPixel(int x, int y, WpgColor color)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return;
        pixels[y * width + x] = color;
    }

    public RvngBinaryData GetDib()
    {
        if (width <= 0 || height <= 0) return new RvngBinaryData();
        var imageSize = width * height * 4;
        var b = new byte[54 + imageSize];
        var s = b.AsSpan();
        b[0] = (byte)'B';
        b[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(s[2..], b.Length);
        BinaryPrimitives.WriteInt32LittleEndian(s[10..], 54);
        BinaryPrimitives.WriteInt32LittleEndian(s[14..], 40);
        BinaryPrimitives.WriteInt32LittleEndian(s[18..], width);
        BinaryPrimitives.WriteInt32LittleEndian(s[22..], height);
        BinaryPrimitives.WriteInt16LittleEndian(s[26..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(s[28..], 32);
        BinaryPrimitives.WriteInt32LittleEndian(s[34..], imageSize);
        BinaryPrimitives.WriteInt32LittleEndian(s[38..], (int)(hres * 100.0 / 2.54));
        BinaryPrimitives.WriteInt32LittleEndian(s[42..], (int)(vres * 100.0 / 2.54));
        var at = 54;
        for (var y = height - 1; y >= 0; y--)
        {
            for (var x = 0; x < width; x++)
            {
                var c = pixels[y * width + x] ?? new WpgColor();
                b[at++] = (byte)c.Blue;
                b[at++] = (byte)c.Green;
                b[at++] = (byte)c.Red;
                b[at++] = (byte)c.Alpha;
            }
        }

        return new RvngBinaryData(b);
    }
}

/// <summary>A dash pattern, summed up as ODF's two kinds of dot and the gap between them.</summary>
internal sealed class WpgDashArray
{
    private readonly List<double> dashes = [];

    public int Dots1 { get; private set; }
    public double Dots1Length { get; private set; }
    public int Dots2 { get; private set; }
    public double Dots2Length { get; private set; }
    public double Distance { get; private set; }

    public void Add(double p)
    {
        dashes.Add(p);
        Recalculate();
    }

    private void Recalculate()
    {
        Dots1 = Dots2 = 0;
        Dots1Length = Dots2Length = Distance = 0;
        if (dashes.Count >= 2)
        {
            Dots1Length = dashes[0];
            Distance = dashes[1];
        }

        var count = dashes.Count / 2;
        var i = 0;
        for (; i < count; i++)
        {
            if (dashes[2 * i] != Dots1Length) break;
            Dots1++;
            Distance = Math.Max(Distance, dashes[2 * i + 1]);
        }

        if (i < count)
        {
            Dots2Length = dashes[2 * i];
            Distance = Math.Max(Distance, dashes[2 * i + 1]);
        }

        for (; i < count; i++)
        {
            if (dashes[2 * i] != Dots2Length) break;
            Dots2++;
            Distance = Math.Max(Distance, dashes[2 * i + 1]);
        }

        if (Dots2 == 0)
        {
            Dots2 = Dots1;
            Dots2Length = Dots1Length;
        }
    }
}

/// <summary>What the WPG 1 and WPG 2 parsers share: little-endian reading (zero past the end) and the colour palette.</summary>
internal abstract class WpgParserBase(IRvngInputStream input, IRvngDrawingInterface painter)
{
    protected readonly IRvngInputStream Input = input;
    protected readonly IRvngDrawingInterface Painter = painter;
    private protected readonly Dictionary<int, WpgColor> ColorPalette = [];

    private protected WpgColor PaletteColor(int index) => ColorPalette.GetValueOrDefault(index) ?? new WpgColor();

    private protected void ResetPalette(ReadOnlySpan<byte> red, ReadOnlySpan<byte> green, ReadOnlySpan<byte> blue)
    {
        ColorPalette.Clear();
        for (var i = 0; i < 256; i++) ColorPalette[i] = new WpgColor(red[i], green[i], blue[i]);
    }

    protected byte ReadU8()
    {
        if (Input.IsEnd) return 0;
        var p = Input.Read(1);
        return p.Length == 1 ? p[0] : (byte)0;
    }

    protected ushort ReadU16()
    {
        var p0 = ReadU8();
        return (ushort)(p0 | (ReadU8() << 8));
    }

    protected uint ReadU32()
    {
        uint p0 = ReadU16();
        return p0 | ((uint)ReadU16() << 16);
    }

    protected short ReadS16() => (short)ReadU16();

    protected int ReadS32() => (int)ReadU32();

    protected uint ReadVariableLengthInteger()
    {
        var value8 = ReadU8();
        if (value8 <= 0xFE) return value8;
        var value16 = ReadU16();
        if ((value16 >> 15) == 0) return value16;
        uint low = ReadU16();
        return ((uint)(value16 & 0x7FFF) << 16) + low;
    }

    protected void Skip(long count) => Input.Seek(count, RvngSeek.Current);

    protected long RemainingLength()
    {
        var begin = Input.Tell();
        Input.Seek(0, RvngSeek.End);
        var end = Input.Tell();
        Input.Seek(begin, RvngSeek.Set);
        return end - begin;
    }

    protected static RvngPropertyList Point(double x, double y)
    {
        var p = new RvngPropertyList();
        p.Insert("svg:x", x);
        p.Insert("svg:y", y);
        return p;
    }
}
