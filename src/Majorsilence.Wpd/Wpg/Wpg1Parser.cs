// Ported from libwpg (src/lib/WPG1Parser.cpp), https://sourceforge.net/p/libwpg/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2006 Ariya Hidayat (ariya@kde.org)
// Copyright (C) 2005-2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004 Marc Oude Kotte (marc@solcon.nl)
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpg;

internal sealed partial class Wpg1Parser : WpgParserBase
{
    private long recordEnd;
    private long? groupEnd;
    private bool exit;
    private bool graphicsStarted;
    private int height;
    private readonly RvngPropertyList style = new();
    private RvngPropertyListVector gradient = new();
    private WpgColor fontColor = new();
    private uint fontSize;
    private uint averageCharWidth;
    private byte textAlign;

    public Wpg1Parser(IRvngInputStream input, IRvngDrawingInterface painter)
        : base(input, painter)
    {
        style.Insert("draw:fill", "solid");
        InsertPen(new WpgColor());
        InsertBrush(new WpgColor());
    }

    private void InsertPen(WpgColor color)
    {
        style.Insert("svg:stroke-color", color.ColorString);
        style.Insert("svg:stroke-opacity", color.Opacity, RvngUnit.Percent);
    }

    private void InsertBrush(WpgColor color)
    {
        style.Insert("draw:fill-color", color.ColorString);
        style.Insert("draw:opacity", color.Opacity, RvngUnit.Percent);
    }

    private double Flip(long y) => (height - y) / 1200.0;

    public bool Parse()
    {
        style.Insert("svg:stroke-width", 0.0);
        style.Insert("draw:stroke", "solid");
        InsertPen(new WpgColor());
        InsertBrush(new WpgColor());
        ResetPalette(Red, Green, Blue);

        while (!Input.IsEnd)
        {
            var recordType = ReadU8();
            if (recordType == 0) break;
            long recordLength = ReadVariableLengthInteger();
            recordLength = (int)Math.Min(recordLength, RemainingLength() + 1);
            recordEnd = Input.Tell() + recordLength - 1;
            if (recordEnd < 0) recordEnd = 0;

            CloseGroup();

            switch (recordType)
            {
                case 0x01: HandleFillAttributes(); break;
                case 0x02: HandleLineAttributes(); break;
                case 0x05: HandleLine(); break;
                case 0x06: HandlePolyline(); break;
                case 0x07: HandleRectangle(); break;
                case 0x08: HandlePolygon(); break;
                case 0x09: HandleEllipse(); break;
                case 0x0B: HandleBitmapTypeOne(); break;
                case 0x0C: HandleGraphicsTextTypeOne(); break;
                case 0x0D: HandleGraphicsTextAttributes(); break;
                case 0x0E: HandleColormap(); break;
                case 0x0F: HandleStartWpg(); break;
                case 0x10: HandleEndWpg(); break;
                case 0x11: HandlePostscriptTypeOne(); break;
                case 0x13: HandleCurvedPolyline(); break;
                case 0x14: HandleBitmapTypeTwo(); break;
                case 0x15: HandleGroup(); break;
                case 0x19: break;   // page format: nothing in it is drawn
                case 0x1B: HandlePostscriptTypeTwo(); break;
            }

            if (exit) break;
            Input.Seek(recordEnd + 1, RvngSeek.Set);
        }

        if (!exit) HandleEndWpg();
        return true;
    }

    private void HandleStartWpg()
    {
        if (graphicsStarted)
        {
            HandleEndWpg();
            return;
        }

        Skip(2);
        int width = ReadU16();
        height = ReadU16();

        var props = new RvngPropertyList();
        props.Insert("svg:width", width / 1200.0);
        props.Insert("svg:height", height / 1200.0);
        Painter.StartDocument(new RvngPropertyList());
        Painter.StartPage(props);
        graphicsStarted = true;
    }

    private void HandleEndWpg()
    {
        if (!graphicsStarted) return;
        CloseGroup(true);
        Painter.EndPage();
        Painter.EndDocument();
        exit = true;
    }

    private void HandleColormap()
    {
        if (!graphicsStarted) return;
        int startIndex = ReadU16();
        int entries = ReadU16();
        if (startIndex > 255 || entries > 256 || startIndex + entries > 256) return;
        for (var i = 0; i < entries; i++)
        {
            var red = ReadU8();
            var green = ReadU8();
            var blue = ReadU8();
            ColorPalette[startIndex + i] = new WpgColor(red, green, blue);
        }
    }

    private void HandleFillAttributes()
    {
        if (!graphicsStarted) return;
        var fill = ReadU8();
        var color = ReadU8();
        if (fill == 0) style.Insert("draw:fill", "none");
        if (fill == 1) style.Insert("draw:fill", "solid");
        InsertBrush(PaletteColor(color));
    }

    // Line styles 0-15: pairs of dash and gap lengths, measured in 85ths of 0.1 inch.
    private static readonly int[][] LineStyles =
    [
        [85, 0], [85, 0], [20, 5], [4, 4], [12, 5, 4, 5], [12, 12], [9, 4, 2, 4, 2, 4], [7, 7],
        [12, 4, 5, 4], [22, 4], [2, 2], [2, 4], [6, 6], [13, 4, 5, 4], [16, 4, 2, 4], [13, 3, 3, 3],
    ];

    private void HandleLineAttributes()
    {
        if (!graphicsStarted) return;
        var line = ReadU8();
        var color = ReadU8();
        var width = ReadU16();
        if (line >= 16) line = 1;

        if (line == 0 || width == 0) style.Insert("draw:stroke", "none");
        else if (line == 1) style.Insert("draw:stroke", "solid");
        else
        {
            style.Insert("draw:stroke", "dash");
            var dashes = new WpgDashArray();
            foreach (var d in LineStyles[line]) dashes.Add(d * 0.1 / 85.0);
            style.Insert("draw:dots1", dashes.Dots1);
            style.Insert("draw:dots1-length", 72 * dashes.Dots1Length, RvngUnit.Point);
            style.Insert("draw:dots2", dashes.Dots2);
            style.Insert("draw:dots2-length", 72 * dashes.Dots2Length, RvngUnit.Point);
            style.Insert("draw:distance", 72 * dashes.Distance, RvngUnit.Point);
        }

        InsertPen(PaletteColor(color));
        style.Insert("svg:stroke-width", width == 0 && line != 0 ? 0.0 : width / 1200.0);
    }

    // The current style, with the gradient when there is one.
    private void SetStyle()
    {
        var copy = style.Clone();
        if (gradient.Count != 0) copy.Insert("svg:linearGradient", gradient);
        Painter.SetStyle(copy);
    }

    private void DrawPoints(RvngPropertyListVector points, bool closed)
    {
        var props = new RvngPropertyList();
        props.Insert("svg:points", points);
        if (closed) Painter.DrawPolygon(props);
        else Painter.DrawPolyline(props);
    }

    private void HandleLine()
    {
        if (!graphicsStarted) return;
        int sx = ReadS16(), sy = ReadS16(), ex = ReadS16(), ey = ReadS16();
        var points = new RvngPropertyListVector();
        points.Append(Point(sx / 1200.0, Flip(sy)));
        points.Append(Point(ex / 1200.0, Flip(ey)));
        SetStyle();
        DrawPoints(points, false);
    }

    private RvngPropertyListVector ReadPoints()
    {
        long count = ReadU16();
        if (Input.Tell() + count > recordEnd) count = Math.Max(0, (recordEnd - Input.Tell()) / 4);
        var points = new RvngPropertyListVector();
        for (var i = 0; i < count; i++)
        {
            var x = ReadS16();
            var y = ReadS16();
            points.Append(Point(x / 1200.0, Flip(y)));
        }

        return points;
    }

    private void HandlePolyline()
    {
        if (!graphicsStarted) return;
        var points = ReadPoints();
        Painter.SetStyle(style);
        DrawPoints(points, false);
    }

    private void HandlePolygon()
    {
        if (!graphicsStarted) return;
        var points = ReadPoints();
        SetStyle();
        DrawPoints(points, true);
    }

    private void HandleRectangle()
    {
        if (!graphicsStarted) return;
        int x = ReadS16(), y = ReadS16(), w = ReadS16(), h = ReadS16();
        var props = new RvngPropertyList();
        props.Insert("svg:x", x / 1200.0);
        props.Insert("svg:y", (height - h - y) / 1200.0);   // WPG gives the lower left corner
        props.Insert("svg:width", w / 1200.0);
        props.Insert("svg:height", h / 1200.0);
        SetStyle();
        Painter.DrawRectangle(props);
    }

    private void HandleEllipse()
    {
        if (!graphicsStarted) return;
        var props = new RvngPropertyList();
        props.Insert("svg:cx", ReadS16() / 1200.0);
        props.Insert("svg:cy", Flip(ReadS16()));
        props.Insert("svg:rx", ReadS16() / 1200.0);
        props.Insert("svg:ry", ReadS16() / 1200.0);
        props.Insert("librevenge:rotate", (double)ReadS16());
        SetStyle();
        Painter.DrawEllipse(props);
    }

    private void HandleCurvedPolyline()
    {
        if (!graphicsStarted) return;
        ReadU32();
        long count = ReadU16();
        if (Input.Tell() + count > recordEnd) count = Math.Max(0, (recordEnd - Input.Tell() - 4) / 12);
        if (count == 0) return;

        var path = new RvngPropertyListVector();
        var element = new RvngPropertyList();
        var xInitial = ReadS16();
        var yInitial = ReadS16();
        element.Insert("librevenge:path-action", "M");
        element.Insert("svg:x", xInitial / 1200.0);
        element.Insert("svg:y", Flip(yInitial));
        path.Append(element);
        for (var i = 1; i < (count - 1) / 3; i++)
        {
            int x1 = ReadS16(), y1 = ReadS16(), x2 = ReadS16(), y2 = ReadS16(), x = ReadS16(), y = ReadS16();
            element.Clear();
            element.Insert("librevenge:path-action", "C");
            element.Insert("svg:x1", x1 / 1200.0);
            element.Insert("svg:y1", Flip(y1));
            element.Insert("svg:x2", x2 / 1200.0);
            element.Insert("svg:y2", Flip(y2));
            element.Insert("svg:x", x / 1200.0);
            element.Insert("svg:y", Flip(y));
            path.Append(element);
        }

        SetStyle();
        var props = new RvngPropertyList();
        props.Insert("svg:d", path);
        Painter.DrawPath(props);
    }

    private void HandleGroup()
    {
        if (!graphicsStarted) return;
        CloseGroup(true);   // groups cannot be nested
        long endOffset = ReadU32();
        groupEnd = Input.Tell() + Math.Min(endOffset, RemainingLength());
        Painter.OpenGroup(new RvngPropertyList());
    }

    private void CloseGroup(bool force = false)
    {
        if (!graphicsStarted || groupEnd is not { } end) return;
        if (force || Input.Tell() >= end)
        {
            Painter.CloseGroup();
            groupEnd = null;
        }
    }

    private List<byte>? DecodeRle(int width, int rows, int depth)
    {
        if (depth is not (8 or 4 or 2 or 1) || recordEnd <= Input.Tell()) return null;
        var scanline = (width * depth + 7) / 8;
        var size = (long)scanline * rows;
        var maxSize = ((recordEnd - Input.Tell()) / 3 + 1) * 255;
        if (size > maxSize) return null;

        var buffer = new List<byte>((int)size);
        while (Input.Tell() < recordEnd && !Input.IsEnd && buffer.Count < size)
        {
            var opcode = ReadU8();
            var count = opcode & 0x7F;
            if ((opcode & 0x80) != 0)
            {
                var pixel = count > 0 ? ReadU8() : (byte)0xFF;
                if (count == 0) count = ReadU8();
                for (; count > 0; count--) buffer.Add(pixel);
            }
            else if (count > 0)
            {
                for (; count > 0; count--) buffer.Add(ReadU8());
            }
            else
            {
                count = ReadU8();   // repeat the whole previous scan line
                if (buffer.Count < scanline) break;
                var source = buffer.Count - scanline;
                for (; count > 0; count--)
                    for (var r = 0; r < scanline; r++) buffer.Add(buffer[source + r]);
            }
        }

        while (buffer.Count < size) buffer.Add(0);
        return buffer.Count > 0 ? buffer : null;
    }

    private void FillPixels(WpgBitmap bitmap, List<byte> buffer, int width, int rows, int depth)
    {
        var scanline = (width * depth + 7) / 8;
        if (depth == 1)
        {
            var black = new WpgColor();
            var white = new WpgColor(255, 255, 255);
            for (var y = 0; y < rows; y++)
                for (var x = 0; x < width; x++)
                    bitmap.SetPixel(x, y, (buffer[y * scanline + x / 8] & (0x80 >> (x & 7))) != 0 ? white : black);
        }
        else if (depth is 2 or 4)
        {
            var perByte = 8 / depth;
            var i = 0;
            for (var y = 0; y < rows; y++)
                for (var x = 0; x < width; x++, i++)
                {
                    if (x == 0 && i % perByte != 0) i = (i / perByte + 1) * perByte;
                    var shift = depth * (perByte - 1 - i % perByte);
                    bitmap.SetPixel(x, y, PaletteColor((buffer[i / perByte] >> shift) & ((1 << depth) - 1)));
                }
        }
        else
        {
            for (var y = 0; y < rows; y++)
                for (var x = 0; x < width; x++)
                    bitmap.SetPixel(x, y, PaletteColor(buffer[y * scanline + x]));
        }
    }

    private void DrawBitmap(WpgBitmap bitmap, double x, double y, double width, double rows)
    {
        var props = new RvngPropertyList();
        props.Insert("svg:x", x);
        props.Insert("svg:y", y);
        props.Insert("svg:width", width);
        props.Insert("svg:height", rows);
        props.Insert("librevenge:mime-type", "image/bmp");
        props.Insert("office:binary-data", bitmap.GetDib());
        Painter.DrawGraphicObject(props);
    }

    private void HandleBitmapTypeOne()
    {
        if (!graphicsStarted) return;
        int width = ReadS16(), rows = ReadS16(), depth = ReadS16(), hres = ReadS16(), vres = ReadS16();
        if (depth is not (1 or 2 or 4 or 8)) return;
        if (hres <= 0) hres = 72;
        if (vres <= 0) vres = 72;
        width = Math.Max(width, 0);
        rows = Math.Max(rows, 0);

        if (DecodeRle(width, rows, depth) is not { } buffer) return;
        var bitmap = new WpgBitmap(width, rows, vres, hres);
        FillPixels(bitmap, buffer, width, rows, depth);
        DrawBitmap(bitmap, 0.0, 0.0, (double)width / hres, (double)rows / vres);   // this record has no position
    }

    private void HandleBitmapTypeTwo()
    {
        if (!graphicsStarted) return;
        int rotation = ReadS16(), x1 = ReadS16(), y1 = ReadS16(), x2 = ReadS16(), y2 = ReadS16();
        int width = ReadS16(), rows = ReadS16(), depth = ReadS16(), hres = ReadS16(), vres = ReadS16();
        if (rotation is < 0 or > 359 || depth is not (1 or 2 or 4 or 8)) return;
        if (hres <= 0) hres = 72;
        if (vres <= 0) vres = 72;
        width = Math.Max(width, 0);
        rows = Math.Max(rows, 0);
        y1 = height - y1;
        y2 = height - y2;
        long xs1 = Math.Min(x1, x2), xs2 = Math.Max(x1, x2), ys1 = Math.Min(y1, y2), ys2 = Math.Max(y1, y2);

        if (DecodeRle(width, rows, depth) is not { } buffer) return;
        var bitmap = new WpgBitmap(width, rows, vres, hres);
        FillPixels(bitmap, buffer, width, rows, depth);
        DrawBitmap(bitmap, (double)xs1 / hres, (double)ys1 / vres, (double)(xs2 - xs1) / hres, (double)(ys2 - ys1) / vres);
    }

    private RvngBinaryData ReadRestOfRecord()
    {
        var bytes = new List<byte>();
        while (!Input.IsEnd && Input.Tell() <= recordEnd) bytes.Add(ReadU8());
        return new RvngBinaryData(bytes.ToArray());
    }

    private void HandlePostscriptTypeOne()
    {
        if (!graphicsStarted) return;
        double x1 = ReadS16(), y1 = ReadS16(), x2 = ReadS16(), y2 = ReadS16();
        var props = new RvngPropertyList();
        props.Insert("svg:x", x1 / 72.0);
        props.Insert("svg:y", height / 1200.0 - y1 / 72.0);
        props.Insert("svg:width", (x2 - x1) / 72.0);
        props.Insert("svg:height", (y1 - y2) / 72.0);
        props.Insert("librevenge:mime-type", "application/x-postscript");
        var data = ReadRestOfRecord();
        if (data.Empty) return;
        props.Insert("office:binary-data", data);
        Painter.DrawGraphicObject(props);
    }

    private void HandlePostscriptTypeTwo()
    {
        if (!graphicsStarted) return;
        ReadU32();
        ReadS16();
        int x1 = ReadS16(), y1 = ReadS16(), x2 = ReadS16(), y2 = ReadS16();
        y1 = height - y1;
        y2 = height - y2;
        double xs1 = Math.Min(x1, x2), xs2 = Math.Max(x1, x2), ys1 = Math.Min(y1, y2), ys2 = Math.Max(y1, y2);
        var props = new RvngPropertyList();
        props.Insert("svg:x", xs1 / 1200.0);
        props.Insert("svg:y", ys1 / 1200.0);
        props.Insert("svg:width", (xs2 - xs1) / 1200.0);
        props.Insert("svg:height", (ys2 - ys1) / 1200.0);
        props.Insert("librevenge:mime-type", "image/x-eps");
        Skip(48);
        var data = ReadRestOfRecord();
        if (data.Empty) return;
        props.Insert("office:binary-data", data);
        Painter.DrawGraphicObject(props);
    }

    private void HandleGraphicsTextAttributes()
    {
        if (!graphicsStarted) return;
        averageCharWidth = ReadU16();
        fontSize = ReadU16();
        Skip(13);
        textAlign = ReadU8();
        if (textAlign > 2) textAlign = 0;
        Skip(1);
        fontColor = PaletteColor(ReadU8());
    }

    private void HandleGraphicsTextTypeOne()
    {
        if (!graphicsStarted) return;
        var length = ReadU16();
        int x = ReadS16(), y = ReadS16();
        var bytes = new byte[length];
        for (var i = 0; i < length; i++) bytes[i] = ReadU8();
        y = height - y;

        uint align = 0;
        if (averageCharWidth > 0)
        {
            var width = length * averageCharWidth;
            align = textAlign == 1 ? width / 2 : textAlign == 2 ? width : 0;
        }

        var props = new RvngPropertyList();
        // The mixed signed and unsigned arithmetic of the original: a negative difference wraps round.
        props.Insert("svg:x", unchecked((uint)x - align) / 1200.0);
        props.Insert("svg:y", unchecked((uint)y - fontSize) / 1200.0);
        Painter.StartTextObject(props);
        Painter.OpenParagraph(new RvngPropertyList());

        var span = new RvngPropertyList();
        span.Insert("fo:color", fontColor.ColorString);
        if (fontSize > 0) span.Insert("fo:font-size", 72 * fontSize / 1200.0, RvngUnit.Point);
        Painter.OpenSpan(span);
        var terminator = Array.IndexOf(bytes, (byte)0);
        Painter.InsertText(Encoding.Latin1.GetString(bytes, 0, terminator < 0 ? bytes.Length : terminator));
        Painter.CloseSpan();
        Painter.CloseParagraph();
        Painter.EndTextObject();
    }
}
