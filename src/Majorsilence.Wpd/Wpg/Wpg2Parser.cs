// Ported from libwpg (src/lib/WPG2Parser.cpp, WPG2Parser.h, WPGTextDataHandler.cpp), https://sourceforge.net/p/libwpg/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2006 Ariya Hidayat (ariya@kde.org)
// Copyright (C) 2005-2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004 Marc Oude Kotte (marc@solcon.nl)
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."
// A few evident slips in the original are kept, so that the output matches it.

using Majorsilence.Wpd;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpg;

internal sealed partial class Wpg2Parser : WpgParserBase
{
    private struct Matrix
    {
        public double E00, E01, E02, E10, E11, E12, E20, E21, E22;

        public static Matrix Identity => new() { E00 = 1, E11 = 1, E22 = 1 };

        // this = m * this
        public void TransformBy(in Matrix m)
        {
            var t = this;
            E00 = m.E00 * t.E00 + m.E01 * t.E10 + m.E02 * t.E20;
            E01 = m.E00 * t.E01 + m.E01 * t.E11 + m.E02 * t.E21;
            E02 = m.E00 * t.E02 + m.E01 * t.E12 + m.E02 * t.E22;
            E10 = m.E10 * t.E00 + m.E11 * t.E10 + m.E12 * t.E20;
            E11 = m.E10 * t.E01 + m.E11 * t.E11 + m.E12 * t.E21;
            E12 = m.E10 * t.E02 + m.E11 * t.E12 + m.E12 * t.E22;
            E20 = m.E20 * t.E00 + m.E21 * t.E10 + m.E22 * t.E20;
            E21 = m.E20 * t.E01 + m.E21 * t.E11 + m.E22 * t.E21;
            E22 = m.E20 * t.E02 + m.E21 * t.E12 + m.E22 * t.E22;
        }
    }

    private sealed class Characterization
    {
        public bool Rotate, WindingRule, Filled, Closed, Framed, Scale;
        public double RotationAngle;
        public int Sxcos, Sycos;
        public Matrix Matrix = Matrix.Identity;
    }

    private sealed class Group
    {
        public uint SubIndex;
        public int ParentType;
        public RvngPropertyListVector CompoundPath = new();
        public Matrix CompoundMatrix = Matrix.Identity;
        public bool CompoundFilled, CompoundFramed = true, CompoundClosed;
        public bool IsCompoundPolygon => ParentType == 0x1A;
    }

    private int recordLength;
    private long recordEnd;
    private bool success = true;
    private bool exit;
    private bool graphicsStarted;
    private uint xres = 1200, yres = 1200;
    private long xofs, yofs, width, height;
    private bool doublePrecision;
    private readonly RvngPropertyList style = new();
    private WpgColor penForeColor = new();
    private WpgColor brushForeColor = new();
    private WpgDashArray dashArray = new();
    private RvngPropertyListVector gradient = new();
    private readonly Dictionary<uint, WpgDashArray> dashStyles = [];
    private bool layerOpened;
    private Matrix matrix = Matrix.Identity;
    private double gradientAngle;
    private readonly RvngPropertyList gradientRef = new();
    private readonly Stack<Group> groups = new();
    private Matrix compoundMatrix = Matrix.Identity;
    private bool compoundFilled, compoundFramed = true, compoundClosed;
    private double bitmapX1, bitmapY1, bitmapX2, bitmapY2;
    private double objectX1, objectY1, objectX2, objectY2;
    private readonly List<string> mimeTypes = [];
    private int objectIndex;
    private bool hFlipped, vFlipped;
    private double textX1, textY1, textX2, textY2;
    private bool drawTextData;

    public Wpg2Parser(IRvngInputStream input, IRvngDrawingInterface painter)
        : base(input, painter)
    {
        style.Insert("draw:fill", "solid");
        style.Insert("svg:stroke-width", 0.0);
        style.Insert("draw:stroke", "solid");
        InsertPen();
        InsertBrush();
        ResetPalette(Red, Green, Blue);
    }

    private void InsertPen()
    {
        style.Insert("svg:stroke-color", penForeColor.ColorString);
        style.Insert("svg:stroke-opacity", penForeColor.Opacity, RvngUnit.Percent);
    }

    private void InsertBrush()
    {
        style.Insert("draw:fill-color", brushForeColor.ColorString);
        style.Insert("draw:opacity", brushForeColor.Opacity, RvngUnit.Percent);
    }

    public bool Parse()
    {
        while (!Input.IsEnd)
        {
            ReadU8();
            int recordType = ReadU8();
            if (recordType == 0 || recordType > 0x3F) break;
            var extension = (int)ReadVariableLengthInteger();
            long length = ReadVariableLengthInteger();
            length = Math.Min(length, RemainingLength());
            recordLength = (int)Math.Min(length, int.MaxValue);
            recordEnd = Input.Tell() + recordLength - 1;

            // inside a subgroup, one less sub record
            if (groups.TryPeek(out var current)) current.SubIndex--;

            Handle(recordType);

            // the last subgroup
            if (groups.TryPeek(out var context) && context.SubIndex == 0)
            {
                if (context.IsCompoundPolygon) FlushCompoundPolygon();
                groups.Pop();
            }

            // another subgroup: save the context
            if (extension > 0)
            {
                var group = new Group { ParentType = recordType, SubIndex = (uint)extension };
                if (group.IsCompoundPolygon)
                {
                    group.CompoundMatrix = compoundMatrix;
                    group.CompoundFilled = compoundFilled;
                    group.CompoundFramed = compoundFramed;
                    group.CompoundClosed = compoundClosed;
                }

                groups.Push(group);
            }

            if (exit) break;
            Input.Seek(recordEnd + 1, RvngSeek.Set);
        }

        if (!exit) HandleEndWpg();
        return success;
    }

    private void Handle(int recordType)
    {
        if (recordType == 0x01) { HandleStartWpg(); return; }
        if (recordType == 0x02) { HandleEndWpg(); return; }
        if (!graphicsStarted) return;
        switch (recordType)
        {
            case 0x06: HandleLayer(); break;
            case 0x08: HandlePenStyleDefinition(); break;
            case 0x0C: HandleColorPalette(false); break;
            case 0x0D: HandleColorPalette(true); break;
            case 0x0E: HandleBitmapData(); break;
            case 0x0F: HandleTextData(); break;
            case 0x12: HandleObjectImage(); break;
            case 0x15 or 0x16: HandlePolyline(); break;   // no polyspline has been seen; it is drawn as a polyline
            case 0x17: HandlePolycurve(); break;
            case 0x18: HandleRectangle(); break;
            case 0x19: HandleArc(); break;
            case 0x1A: HandleCompoundPolygon(); break;
            case 0x1B: HandleBitmap(); break;
            case 0x1C: HandleTextLine(); break;
            case 0x1D: HandleTextBlock(); break;
            case 0x1E: drawTextData = false; break;
            case 0x21: HandleObjectCapsule(); break;
            case 0x25: if (!SkipStyle()) HandlePenForeColor(false); break;
            case 0x26: if (!SkipStyle()) HandlePenForeColor(true); break;
            case 0x27: if (!InCompound) HandlePenBackColor(false); break;
            case 0x28: if (!InCompound) HandlePenBackColor(true); break;
            case 0x29: if (!SkipStyle()) HandlePenStyle(); break;
            case 0x2B: if (!SkipStyle()) style.Insert("svg:stroke-width", ToDouble(ReadU16()) / xres); break;
            case 0x2C: if (!SkipStyle()) style.Insert("svg:stroke-width", ToDouble(ReadU32()) / xres / 256); break;
            case 0x2F: if (!SkipStyle()) HandleBrushGradient(false); break;
            case 0x30: if (!SkipStyle()) HandleBrushGradient(true); break;
            case 0x31: if (!SkipStyle()) HandleBrushForeColor(); break;
            case 0x32: if (!SkipStyle()) HandleDpBrushForeColor(); break;
            case 0x33: if (!InCompound) HandleBrushBackColor(false); break;
            case 0x34: if (!InCompound) HandleBrushBackColor(true); break;
        }
    }

    private bool InCompound => groups.TryPeek(out var g) && g.IsCompoundPolygon;

    // Style records are ignored inside a compound polygon and in page attributes.
    private bool SkipStyle() => groups.TryPeek(out var g) && (g.IsCompoundPolygon || g.ParentType == 0x01);

    private long ReadCoordinate() => doublePrecision ? ReadS32() : ReadS16();

    private double ToDouble(long x) => doublePrecision ? x / 65536.0 : x;

    private double InchesX(long x) => ToDouble(x) / xres;

    private double InchesY(long y) => ToDouble(y) / yres;

    private uint RemainingRecordLength() => recordEnd < Input.Tell() ? 0 : (uint)(recordEnd - Input.Tell() + 1);

    private static long ToLong(double d) => d > long.MaxValue ? long.MaxValue : d < long.MinValue ? long.MinValue : (long)d;

    private static long SafeSubtract(long left, long right)
    {
        if (right > 0) return left > long.MinValue + right ? left - right : long.MinValue;
        if (right < 0) return left < long.MaxValue + right ? left - right : long.MaxValue;
        return left;
    }

    private void TransformXY(ref long x, ref long y)
    {
        var rx = matrix.E00 * x + matrix.E10 * y + matrix.E20;
        var ry = matrix.E01 * x + matrix.E11 * y + matrix.E21;
        x = SafeSubtract(ToLong(rx), xofs);
        y = SafeSubtract(height, SafeSubtract(ToLong(ry), yofs));
    }

    private (long X, long Y) ReadTransformed()
    {
        var x = ReadCoordinate();
        var y = ReadCoordinate();
        TransformXY(ref x, ref y);
        return (x, y);
    }

    // Two corners, sorted.
    private (long X1, long Y1, long X2, long Y2) ReadBox()
    {
        var x1 = ReadCoordinate();
        var y1 = ReadCoordinate();
        var x2 = ReadCoordinate();
        var y2 = ReadCoordinate();
        TransformXY(ref x1, ref y1);
        TransformXY(ref x2, ref y2);
        return (Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2));
    }

    private void HandleStartWpg()
    {
        if (graphicsStarted)   // a second start is probably corruption
        {
            HandleEndWpg();
            return;
        }

        uint horizontalUnit = ReadU16();
        uint verticalUnit = ReadU16();
        var precision = ReadU8();
        xres = horizontalUnit;
        yres = verticalUnit;
        if (horizontalUnit == 0 || verticalUnit == 0) xres = yres = 1200;
        if (precision is not (0 or 1))
        {
            success = false;
            exit = true;
            return;
        }

        doublePrecision = precision == 1;
        Skip(doublePrecision ? 16 : 8);   // viewport
        var x1 = ReadCoordinate();
        var y1 = ReadCoordinate();
        var x2 = ReadCoordinate();
        var y2 = ReadCoordinate();
        xofs = Math.Min(x1, x2);
        yofs = y1 < y2 ? y1 : x2;
        width = Math.Abs(x2 - x1);
        height = Math.Abs(y2 - y1);

        var props = new RvngPropertyList();
        props.Insert("svg:width", InchesX(width));
        props.Insert("svg:height", InchesY(height));
        Painter.StartDocument(new RvngPropertyList());
        Painter.StartPage(props);

        for (var i = 0; i < DefaultPenDashes.Length; i++)
        {
            var dashes = new WpgDashArray();
            foreach (var d in DefaultPenDashes[i]) dashes.Add(d * 3.6 / 218.0);
            dashStyles[(uint)i] = dashes;
        }

        graphicsStarted = true;
    }

    private static readonly int[][] DefaultPenDashes =
    [
        [291, 0], [218, 73], [145, 73], [73, 73], [36, 36], [18, 18], [18, 55], [18, 55, 18, 55, 18, 127],
        [164, 55, 18, 55], [145, 36, 18, 36, 18, 36], [91, 55, 91, 55, 18, 55], [91, 36, 91, 36, 18, 36, 18, 36],
        [182, 73, 73, 73], [182, 36, 55, 36, 55, 36], [255, 73, 266, 73, 73, 73], [273, 36, 273, 36, 55, 36, 55, 36],
    ];

    private void HandleEndWpg()
    {
        if (!graphicsStarted) return;
        if (layerOpened) Painter.EndLayer();
        Painter.EndPage();
        Painter.EndDocument();
        exit = true;
    }

    private void HandleLayer()
    {
        var props = new RvngPropertyList();
        props.Insert("svg:id", (int)ReadU16());
        if (layerOpened) Painter.EndLayer();
        Painter.StartLayer(props);
        layerOpened = true;
    }

    private void HandleCompoundPolygon()
    {
        var ch = ParseCharacterization();
        compoundMatrix = ch.Matrix;
        compoundFilled = ch.Filled;
        compoundFramed = ch.Framed;
        compoundClosed = ch.Closed;
    }

    private void FlushCompoundPolygon()
    {
        if (!graphicsStarted) return;
        var context = groups.Peek();
        var copy = style.Clone();
        if (!context.CompoundFilled) copy.Insert("draw:fill", "none");
        if (!context.CompoundFramed) copy.Insert("draw:stroke", "none");
        copy.Insert("svg:fill-rule", "evenodd");   // upstream never carries the compound's winding rule over
        if (context.CompoundFilled || gradient.Count != 0) copy.Insert("svg:linearGradient", gradient);
        Painter.SetStyle(copy);

        if (context.CompoundClosed) context.CompoundPath.Append(Action("Z"));
        var props = new RvngPropertyList();
        props.Insert("svg:d", context.CompoundPath);
        Painter.DrawPath(props);
    }

    private static RvngPropertyList Action(string action)
    {
        var element = new RvngPropertyList();
        element.Insert("librevenge:path-action", action);
        return element;
    }

    private void HandlePenStyleDefinition()
    {
        uint number = ReadU16();
        uint segments = ReadU16();
        segments = Math.Min(segments, RemainingRecordLength() / (doublePrecision ? 4u : 2u) / 2);
        var dashes = new WpgDashArray();
        for (var i = 0; i < segments; i++)
        {
            var p = doublePrecision ? ReadU32() : ReadU16();
            var q = doublePrecision ? ReadU32() : ReadU16();
            dashes.Add(ToDouble(p) * 3.6 / 218.0);
            dashes.Add(ToDouble(q) * 3.6 / 218.0);
        }

        dashStyles[number] = dashes;
    }

    private void HandleColorPalette(bool wide)
    {
        int startIndex = ReadU16();
        int entries = ReadU16();
        for (var i = 0; i < entries && !Input.IsEnd; i++)
        {
            int Component() => wide ? ReadU16() >> 8 : ReadU8();
            var red = Component();
            var green = Component();
            var blue = Component();
            var alpha = (byte)(0xFF - Component());
            ColorPalette[startIndex + i] = new WpgColor(red, green, blue, alpha);
        }
    }

    // A colour as four components; the "DP" records use 16-bit ones when the file is in double precision.
    private WpgColor ReadColor(bool wide)
    {
        int Component() => wide && doublePrecision ? ReadU16() >> 8 : ReadU8();
        var red = Component();
        var green = Component();
        var blue = Component();
        var alpha = (byte)(0xFF - Component());
        return new WpgColor(red, green, blue, alpha);
    }

    private void HandlePenForeColor(bool wide)
    {
        penForeColor = ReadColor(wide);
        InsertPen();
    }

    private void HandlePenBackColor(bool wide)
    {
        ReadColor(wide);
        InsertPen();   // upstream re-applies the foreground colour
    }

    private void HandlePenStyle()
    {
        uint number = ReadU16();
        dashArray = dashStyles.GetValueOrDefault(number) ?? new WpgDashArray();
        style.Insert("draw:stroke", dashArray.Dots1 == 0 || dashArray.Dots2 == 0 ? "solid" : "dash");
        if (style["draw:stroke"]?.Str != "dash") return;
        var strokeWidth = style["svg:stroke-width"]?.DoubleValue ?? 0.0;
        style.Insert("draw:dots1", dashArray.Dots1);
        style.Insert("draw:dots1-length", 72.0 * 72.0 * strokeWidth * dashArray.Dots1Length, RvngUnit.Point);
        style.Insert("draw:dots2", dashArray.Dots2);
        style.Insert("draw:dots2-length", 72.0 * 72.0 * strokeWidth * dashArray.Dots2Length, RvngUnit.Point);
        style.Insert("draw:distance", 72.0 * 72.0 * strokeWidth * dashArray.Distance, RvngUnit.Point);
    }

    private void HandleBrushGradient(bool wide)
    {
        uint fraction = ReadU16();
        uint integer = ReadU16();
        uint xref = ReadU16();
        uint yref = ReadU16();
        ReadU16();
        gradientAngle = wide ? fraction + integer / 65536.0 : integer + fraction / 65536.0;
        gradientRef.Insert("svg:cx", (double)xref);
        gradientRef.Insert("svg:cy", (double)yref);
    }

    private List<WpgColor> ReadGradientColors(bool wide, out uint count)
    {
        count = ReadU16();
        var colors = new List<WpgColor>();
        for (var i = 0; i < count && !Input.IsEnd; i++) colors.Add(ReadColor(wide));
        for (var j = 0; j + 1 < count && !Input.IsEnd; j++) ReadU16();   // positions, unused
        return colors;
    }

    // Corel's two-colour gradients are stored the other way round.
    private void BuildGradient(List<WpgColor> colors, bool guardNegativeTangent)
    {
        var cx = gradientRef["svg:cx"]?.IntValue ?? 65535;
        var cy = gradientRef["svg:cy"]?.IntValue ?? 65535;
        var xref = cx / 65536.0;
        var yref = cy / 65536.0;
        var tangent = Math.Tan(gradientAngle * Math.PI / 180.0);
        var reference = tangent < 1e2 && (!guardNegativeTangent || tangent > -1e2) ? (yref + xref * tangent) / (1 + tangent) : xref;
        style.Insert("draw:angle", (int)-gradientAngle);

        var stops = new RvngPropertyListVector();
        void Stop(double offset, WpgColor color)
        {
            var p = new RvngPropertyList();
            p.Insert("svg:offset", offset, RvngUnit.Percent);
            p.Insert("svg:stop-color", color.ColorString);
            p.Insert("svg:stop-opacity", color.Opacity, RvngUnit.Percent);
            stops.Append(p);
        }

        Stop(0.0, colors[1]);
        Stop(reference, colors[0]);
        if (cx != 65535 && cy != 65535) Stop(1.0, colors[1]);
        gradient = stops;
    }

    private void HandleBrushForeColor()
    {
        if (ReadU8() == 0)
        {
            brushForeColor = ReadColor(false);
            InsertBrush();
            if (style["draw:fill"]?.Str != "gradient") style.Insert("draw:fill", "solid");
            return;
        }

        var colors = ReadGradientColors(false, out var count);
        if (count != 2 || colors.Count != 2) return;
        BuildGradient(colors, true);
        style.Insert("draw:fill", "gradient");
    }

    private void HandleDpBrushForeColor()
    {
        if (ReadU8() == 0)
        {
            brushForeColor = ReadColor(true);
            InsertBrush();
            if (style["draw:fill"]?.Str != "none") style.Insert("draw:fill", "solid");
            return;
        }

        var colors = ReadGradientColors(true, out var count);
        if (count == 2 && colors.Count == 2) BuildGradient(colors, false);
        style.Insert("draw:fill", "gradient");
    }

    private void HandleBrushBackColor(bool wide)
    {
        // Upstream's "0xff - doublePrecision ? a : b" always reads a 16-bit alpha in the DP record.
        ReadColor(wide);
        if (wide && !doublePrecision) ReadU8();
        InsertBrush();
        if (style["draw:fill"]?.Str == "none") style.Insert("draw:fill", "solid");
    }

    private Characterization ParseCharacterization()
    {
        var ch = new Characterization();
        uint flags = ReadU16();
        var taper = (flags & 0x01) != 0;
        var translate = (flags & 0x02) != 0;
        var skew = (flags & 0x04) != 0;
        ch.Scale = (flags & 0x08) != 0;
        ch.Rotate = (flags & 0x10) != 0;
        var hasObjectId = (flags & 0x20) != 0;
        var editLock = (flags & 0x80) != 0;
        ch.WindingRule = (flags & (1 << 12)) != 0;
        ch.Filled = (flags & (1 << 13)) != 0;
        ch.Closed = (flags & (1 << 14)) != 0;
        ch.Framed = (flags & (1 << 15)) != 0;

        if (editLock) ReadU32();
        if (hasObjectId && (ReadU16() >> 15) != 0) ReadU16();   // an object ID of 2 or 4 bytes
        if (ch.Rotate)
        {
            var v = ReadU32();
            var whole = (short)(v >> 16);
            var part = (v & 0xFFFF) / (double)0xFFFF;
            ch.RotationAngle = whole >= 0 ? whole + part : whole - part;
        }

        if (ch.Rotate || ch.Scale)
        {
            ch.Sxcos = ReadS32();
            ch.Sycos = ReadS32();
            ch.Matrix.E00 = ch.Sxcos / 65536.0;
            ch.Matrix.E11 = ch.Sxcos / 65536.0;
        }

        if (ch.Rotate || skew)
        {
            ch.Matrix.E10 = ReadS32() / 65536.0;
            ch.Matrix.E01 = ReadS32() / 65536.0;
        }

        if (translate)
        {
            ReadU16();
            ch.Matrix.E20 = ReadS32();
            ReadU16();
            ch.Matrix.E21 = ReadS32();
        }

        if (taper)
        {
            ch.Matrix.E02 = ReadS32();
            ch.Matrix.E12 = ReadS32();
        }

        return ch;
    }

    // The characterization of a shape, the style it is to be drawn with, and its matrix as the current one.
    private (Characterization, RvngPropertyList) BeginShape()
    {
        var ch = ParseCharacterization();
        matrix = ch.Matrix;
        var copy = style.Clone();
        if (!ch.Filled) copy.Insert("draw:fill", "none");
        if (!ch.Framed) copy.Insert("draw:stroke", "none");
        return (ch, copy);
    }

    private void Set(RvngPropertyList shapeStyle, bool filled)
    {
        if (filled || gradient.Count != 0) shapeStyle.Insert("svg:linearGradient", gradient);
        Painter.SetStyle(shapeStyle);
    }

    private void HandlePolyline()
    {
        var (ch, shapeStyle) = BeginShape();
        var compound = InCompound;
        if (compound) matrix.TransformBy(groups.Peek().CompoundMatrix);

        long count = ReadU16();
        count = Math.Min(count, RemainingRecordLength() / (doublePrecision ? 4u : 2u) / 2);
        var points = new RvngPropertyListVector();
        for (var i = 0; i < count; i++)
        {
            var (x, y) = ReadTransformed();
            points.Append(Point(InchesX(x), InchesY(y)));
        }

        if (compound)
        {
            // Compound polygons are collected as one path.
            var path = groups.Peek().CompoundPath;
            for (var i = 0; i < count; i++)
            {
                var element = points[i].Clone();
                element.Insert("librevenge:path-action", i == 0 ? "M" : "L");
                path.Append(element);
            }

            return;
        }

        var props = new RvngPropertyList();
        props.Insert("svg:points", points);
        if (count > 2)
        {
            shapeStyle.Insert("svg:fill-rule", ch.WindingRule ? "nonzero" : "evenodd");
            Set(shapeStyle, ch.Filled);
            if (ch.Filled || ch.Closed) Painter.DrawPolygon(props);
            else Painter.DrawPolyline(props);
        }
        else
        {
            Painter.SetStyle(shapeStyle);
            Painter.DrawPolyline(props);
        }
    }

    private void HandlePolycurve()
    {
        var (ch, shapeStyle) = BeginShape();
        var compound = InCompound;
        if (compound) matrix.TransformBy(groups.Peek().CompoundMatrix);

        long count = ReadU16();
        count = Math.Min(count, RemainingRecordLength() / (doublePrecision ? 4u : 2u) / 6);
        var path = new RvngPropertyListVector();
        var element = new RvngPropertyList();
        for (var i = 0; i < count; i++)
        {
            var (ix, iy) = ReadTransformed();   // incoming control point
            var (ax, ay) = ReadTransformed();   // anchor
            var (tx, ty) = ReadTransformed();   // outgoing control point
            element.Insert("svg:x", InchesX(ax));
            element.Insert("svg:y", InchesY(ay));
            if (i == 0) element.Insert("librevenge:path-action", "M");
            else
            {
                element.Insert("svg:x2", InchesX(ix));
                element.Insert("svg:y2", InchesY(iy));
                element.Insert("librevenge:path-action", "C");
            }

            path.Append(element);
            element.Insert("svg:x1", InchesX(tx));
            element.Insert("svg:y1", InchesY(ty));
        }

        if (ch.Closed) path.Append(Action("Z"));

        if (compound)
        {
            groups.Peek().CompoundPath.Append(path);
            return;
        }

        shapeStyle.Insert("svg:fill-rule", ch.WindingRule ? "nonzero" : "evenodd");
        Set(shapeStyle, ch.Filled);
        var props = new RvngPropertyList();
        props.Insert("svg:d", path);
        Painter.DrawPath(props);
    }

    private void HandleRectangle()
    {
        var (ch, shapeStyle) = BeginShape();
        var (x1, y1, x2, y2) = ReadBox();
        var rx = ReadCoordinate();
        var ry = ReadCoordinate();

        var props = new RvngPropertyList();
        props.Insert("svg:x", InchesX(x1));
        props.Insert("svg:width", InchesX(x2 - x1));
        props.Insert("svg:y", InchesY(y1));
        props.Insert("svg:height", InchesY(y2 - y1));
        props.Insert("svg:rx", InchesX(rx));
        props.Insert("svg:ry", InchesY(ry));
        Set(shapeStyle, ch.Filled);
        Painter.DrawRectangle(props);
    }

    private void HandleArc()
    {
        var (ch, shapeStyle) = BeginShape();
        var cx = ReadCoordinate();
        var cy = ReadCoordinate();
        var rx = ReadCoordinate();
        var ry = ReadCoordinate();
        var ix = ReadCoordinate() + cx;
        var iy = ReadCoordinate() + cy;
        var ex = ReadCoordinate() + cx;
        var ey = ReadCoordinate() + cy;
        TransformXY(ref cx, ref cy);
        TransformXY(ref ix, ref iy);
        TransformXY(ref ex, ref ey);
        Set(shapeStyle, ch.Filled);

        var props = new RvngPropertyList();
        if (ix == ex && iy == ey)
        {
            props.Insert("svg:cx", InchesX(cx));
            props.Insert("svg:cy", InchesX(cy));
            props.Insert("svg:rx", InchesX(rx));
            props.Insert("svg:ry", InchesX(ry));
            if (ch.Rotate) props.Insert("librevenge:rotate", ch.RotationAngle, RvngUnit.Generic);
            Painter.DrawEllipse(props);
            return;
        }

        var path = new RvngPropertyListVector();
        var element = Action("M");
        element.Insert("svg:x", InchesX(ix));
        element.Insert("svg:y", InchesY(iy));
        path.Append(element);
        element = Action("A");
        element.Insert("svg:rx", InchesX(rx));
        element.Insert("svg:ry", InchesY(ry));
        element.Insert("svg:x", InchesX(ex));
        element.Insert("svg:y", InchesY(ey));
        if (ch.Rotate) element.Insert("librevenge:rotate", ch.RotationAngle, RvngUnit.Generic);
        path.Append(element);
        props.Insert("svg:d", path);
        Painter.DrawPath(props);
    }

    private void HandleBitmap()
    {
        var ch = ParseCharacterization();
        if (ch.Scale)
        {
            if (ch.Sxcos < 0) hFlipped = true;
            if (ch.Sycos < 0) vFlipped = true;
        }

        matrix = ch.Matrix;
        var (x1, y1, x2, y2) = ReadBox();
        bitmapX1 = InchesX(x1);
        bitmapY1 = InchesY(y1);
        bitmapX2 = InchesX(x2);
        bitmapY2 = InchesY(y2);
    }

    private bool CheckRleSize(uint bytes) => bytes < (ulong)((RemainingRecordLength() + 1) / 2) * 256;

    private void HandleBitmapData()
    {
        uint w = ReadU16();
        uint h = ReadU16();
        var format = ReadU8();
        var compression = ReadU8();
        if (format > 12) return;

        uint size;
        var raster = w;
        unchecked
        {
            switch (format)
            {
                case 1: size = (w / 8 + 1) * h; raster = w / 8 + (w % 8 != 0 ? 1u : 0); break;
                case 2: size = (w / 4 + 1) * h; raster = w / 4 + (w % 4 != 0 ? 1u : 0); break;
                case 3: size = (w / 2 + 1) * h; raster = w / 2 + (w % 2 != 0 ? 1u : 0); break;
                case 5 or 6 or 7: size = 2 * w * h; break;
                case 8: size = 3 * w * h; break;
                case 9: size = 4 * w * h; break;
                case 10: size = 6 * w * h; break;
                case 11: size = 8 * w * h; break;
                default: size = w * h; break;
            }
        }

        var buffer = new List<byte>();
        if (compression == 0)
        {
            if (size > RemainingLength()) return;
            for (var i = 0u; i < size && !Input.IsEnd && Input.Tell() <= recordEnd; i++) buffer.Add(ReadU8());
        }
        else if (compression == 1 && !DecodeRle(buffer, w, h, ref size, raster)) return;

        if (buffer.Count == 0) return;
        while (buffer.Count < size) buffer.Add(0);

        // Upstream passes the flip flags where the resolutions go.
        var bitmap = new WpgBitmap((int)w, (int)h, vFlipped ? 1 : 0, hFlipped ? 1 : 0);
        if (!FillBitmap(bitmap, buffer, (int)w, (int)h, format)) return;
        var props = new RvngPropertyList();
        props.Insert("svg:x", bitmapX1);
        props.Insert("svg:y", bitmapY1);
        props.Insert("svg:width", bitmapX2 - bitmapX1);
        props.Insert("svg:height", bitmapY2 - bitmapY1);
        props.Insert("librevenge:mime-type", "image/bmp");
        props.Insert("office:binary-data", bitmap.GetDib());
        Painter.DrawGraphicObject(props);
    }

    // Returns false where upstream gives up on the whole bitmap.
    private bool DecodeRle(List<byte> buffer, uint w, uint h, ref uint size, uint raster)
    {
        const int Limit = 1 << 26;   // a damaged file must not ask for gigabytes
        var data = new byte[256];
        var xor = false;
        long nextScanline = 0;
        var dataSize = 1u;
        if (!CheckRleSize(size) || size > Limit) return false;

        void Repeat(int count)
        {
            for (; count > 0; count--)
                for (var j = 0; j < dataSize; j++) buffer.Add(data[j]);
        }

        void Fill(int count, byte value)
        {
            for (; count > 0; count--)
                for (var j = 0; j < dataSize; j++) buffer.Add(value);
        }

        while (Input.Tell() <= recordEnd && !Input.IsEnd && buffer.Count < size)
        {
            var opcode = ReadU8();
            if (opcode == 0x7D)   // the size of a data item
            {
                uint newSize = ReadU8();
                if (newSize != dataSize)
                {
                    dataSize = newSize;
                    Array.Clear(data, 0, (int)dataSize);
                    if (size < unchecked(dataSize * w * h))
                    {
                        size = unchecked(dataSize * w * h);
                        if (!CheckRleSize(size) || size > Limit) return false;
                    }

                    raster = unchecked(dataSize * w);
                }
            }
            else if (opcode == 0x7F) Fill(1 + ReadU8(), 0);
            else if (opcode == 0xFF) Fill(1 + ReadU8(), 255);
            else if (opcode == 0xFD) Repeat(1 + ReadU8());
            else if (opcode == 0xFE)   // repeat the previous raster line
            {
                var count = 1 + ReadU8();
                if (buffer.Count < raster) break;
                var source = buffer.Count - (int)raster;
                for (; count > 0 && buffer.Count < Limit; count--)
                    for (var r = 0; r < raster; r++) buffer.Add(buffer[source + r]);
            }
            else if (opcode == 0x7E)   // XOR the next raster line with the one before
            {
                xor = true;
                nextScanline = buffer.Count + raster;
            }
            else if (opcode >= 0x80)   // a run of one item
            {
                var count = 1 + (opcode & 0x7F);
                var i = 0;
                for (; i < dataSize && !Input.IsEnd; i++) data[i] = ReadU8();
                while (i < dataSize) data[i++] = 0;
                Repeat(count);
            }
            else   // literal items
            {
                for (var count = opcode + 1; count > 0; count--)
                    for (var j = 0; j < dataSize && !Input.IsEnd; j++) buffer.Add(ReadU8());
            }

            if (xor && buffer.Count >= nextScanline)
            {
                xor = false;
                if (raster > nextScanline / 2) return false;
                var current = (int)(nextScanline - raster);
                var previous = current - (int)raster;
                for (var r = 0; r < raster; r++) buffer[current++] ^= buffer[previous++];
            }
        }

        return true;
    }

    private bool FillBitmap(WpgBitmap bitmap, List<byte> b, int w, int h, int format)
    {
        if (format is 0 or 10 or 11) return false;   // no conversion for these
        var i = 0;
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++, i++)
            {
                WpgColor color;
                if (format is 1 or 2 or 3)
                {
                    var depth = format == 3 ? 4 : format;
                    var perByte = 8 / depth;
                    if (x == 0 && i % perByte != 0) i = (i / perByte + 1) * perByte;
                    var shift = depth * (perByte - 1 - i % perByte);
                    color = PaletteColor((b[i / perByte] >> shift) & ((1 << depth) - 1));
                }
                else if (format == 4) color = PaletteColor(b[i]);
                else if (format == 5) color = new WpgColor(b[2 * i + 1], b[2 * i + 1], b[2 * i + 1]);
                else if (format is 6 or 7)
                {
                    var v = b[2 * i] | (b[2 * i + 1] << 8);
                    color = format == 6
                        ? new WpgColor((v >> 10) & 0x1F, (v >> 5) & 0x1F, v & 0x1F)
                        : new WpgColor(v & 0x0F, (v >> 4) & 0x0F, (v >> 8) & 0x0F, (v >> 12) & 0x0F);
                }
                else if (format == 8) color = new WpgColor(b[3 * i], b[3 * i + 1], b[3 * i + 2]);
                else if (format == 9) color = new WpgColor(b[4 * i], b[4 * i + 1], b[4 * i + 2], b[4 * i + 3]);
                else color = new WpgColor(b[i], b[i], b[i]);
                bitmap.SetPixel(x, y, color);
            }

        return true;
    }

    private void HandleObjectCapsule()
    {
        var ch = ParseCharacterization();
        matrix = ch.Matrix;
        var (x1, y1, x2, y2) = ReadBox();
        objectX1 = InchesX(x1);
        objectY1 = InchesY(y1);
        objectX2 = InchesX(x2);
        objectY2 = InchesY(y2);

        int descriptions = ReadU16();
        mimeTypes.Clear();
        for (var i = 0; Input.Tell() <= recordEnd && !Input.IsEnd && i < descriptions; i++)
        {
            var description = ReadU8();
            if (description < 0x27) mimeTypes.Add(MimeType(description));
            Skip(7);
        }

        objectIndex = 0;
    }

    private static string MimeType(int description) => description switch
    {
        0x06 => "image/bmp",
        0x07 => "image/cgm",
        0x09 => "image/x-dxf",
        0x0A => "image/x-eps",
        0x0C => "image/gif",
        0x0D => "application/vnd.hp-hpgl",
        0x13 => "image/x-pcx ",
        0x14 => "image/x-lotus-pic",
        0x17 => "image/x-quicktime",
        0x19 => "application/x-postscript",
        0x1C => "image/x-targa",
        0x1D => "image/tiff",
        0x1F => "image/wmf",
        0x25 => "image/png",
        0x26 => "image/gif",
        _ => "",
    };

    private RvngBinaryData ReadToRecordEnd()
        => !Input.IsEnd && Input.Tell() <= recordEnd ? new RvngBinaryData(Input.Read(recordEnd - Input.Tell())) : new RvngBinaryData();

    private void HandleObjectImage()
    {
        if (objectIndex >= mimeTypes.Count) return;
        Skip(ReadU16());
        var props = new RvngPropertyList();
        props.Insert("svg:x", objectX1);
        props.Insert("svg:y", objectY1);
        props.Insert("svg:width", objectX2 - objectX1);
        props.Insert("svg:height", objectY2 - objectY1);
        props.Insert("librevenge:mime-type", mimeTypes[objectIndex]);
        props.Insert("office:binary-data", ReadToRecordEnd());
        Painter.DrawGraphicObject(props);
        objectIndex++;
    }

    private void HandleTextLine()
    {
        var ch = ParseCharacterization();
        matrix = ch.Matrix;
        ReadU16();   // text flags
        var (x, y) = ReadTransformed();
        ReadU8();    // horizontal alignment
        ReadU8();    // vertical alignment
        ReadU32();   // baseline angle
        textX1 = textX2 = InchesX(x);
        textY1 = textY2 = InchesY(y);
        drawTextData = true;
    }

    private void HandleTextBlock()
    {
        var ch = ParseCharacterization();
        matrix = ch.Matrix;
        var (x1, y1, x2, y2) = ReadBox();
        textX1 = InchesX(x1);
        textY1 = InchesY(y1);
        textX2 = InchesX(x2);
        textY2 = InchesY(y2);
        drawTextData = false;
    }

    private void HandleTextData()
    {
        if (!drawTextData || Input.IsEnd || Input.Tell() >= recordEnd) return;
        var text = Input.Read(recordEnd - Input.Tell()).ToArray();

        var props = new RvngPropertyList();
        props.Insert("svg:x", textX1);
        props.Insert("svg:y", textY1);
        if (textX1 != textX2 && textY1 != textY2)
        {
            props.Insert("svg:width", textX2 - textX1);
            props.Insert("svg:height", textY2 - textY1);
        }

        Painter.StartTextObject(props);
        try
        {
            // The text is a WordPerfect 6 sub-document.
            new WP6Parser(new RvngMemoryInputStream(text), null!, null!).parseSubDocument(new TextHandler(Painter));
        }
        catch (Exception) { }   // upstream ignores the error code it gets back

        Painter.EndTextObject();
        drawTextData = false;
    }
}
