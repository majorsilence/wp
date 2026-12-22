// Ported from libwpg (src/lib/WPGraphics.cpp, WPGHeader.cpp), https://sourceforge.net/p/libwpg/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2006 Ariya Hidayat (ariya@kde.org)
// Copyright (C) 2005-2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2004 Marc Oude Kotte (marc@solcon.nl)
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

using System.Buffers.Binary;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpg;

/// <summary>How <see cref="WpgDocument.Parse"/> treats data without a WordPerfect file header.</summary>
public enum WpgFileFormat
{
    /// <summary>Require a supported header.</summary>
    AutoDetect,
    /// <summary>Parse headerless data as WPG 1 (what a WordPerfect 5 document embeds).</summary>
    Wpg1,
    /// <summary>Parse headerless data as WPG 2.</summary>
    Wpg2,
}

/// <summary>Entry points of the libwpg port (WordPerfect Graphics). Mirrors <c>libwpg::WPGraphics</c>.</summary>
public static class WpgDocument
{
    private const int HeaderSize = 26;

    private readonly record struct Header(uint StartOfDocument, int MajorVersion, bool Supported);

    private static Header? Load(IRvngInputStream input)
    {
        var p = input.Read(HeaderSize);
        if (p.Length < HeaderSize) return null;
        var supported = p[0] == 0xFF && p[1] == (byte)'W' && p[2] == (byte)'P' && p[3] == (byte)'C'
            && p[8] == 0x01 && p[9] == 0x16 && BinaryPrimitives.ReadUInt16LittleEndian(p[12..]) == 0   // encryption is not supported
            && p[10] is 1 or 2 && p[11] == 0;
        return new Header(BinaryPrimitives.ReadUInt32LittleEndian(p[4..]), p[10], supported);
    }

    /// <summary>Returns whether the data starts with a WPG header this port can read.</summary>
    public static bool IsSupported(IRvngInputStream? input)
    {
        if (input is null) return false;
        var graphics = input.IsStructured ? input.GetSubStreamByName("PerfectOffice_MAIN") : input;
        if (graphics is null) return false;
        graphics.Seek(0, RvngSeek.Set);
        return Load(graphics)?.Supported ?? false;
    }

    /// <summary>Parses a WPG image, reporting its drawing to <paramref name="painter"/>. Returns false when it could not be read.</summary>
    public static bool Parse(IRvngInputStream? input, IRvngDrawingInterface painter, WpgFileFormat format = WpgFileFormat.AutoDetect)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (input is null) return false;
        try
        {
            var graphics = input.IsStructured ? input.GetSubStreamByName("PerfectOffice_MAIN") : input;
            if (graphics is null) return false;
            graphics.Seek(0, RvngSeek.Set);
            var version = format == WpgFileFormat.Wpg1 ? 1 : format == WpgFileFormat.Wpg2 ? 2 : 0;
            if (Load(graphics) is not { } header) return false;
            if (!header.Supported && format == WpgFileFormat.AutoDetect) return false;
            if (header.Supported)
            {
                graphics.Seek(header.StartOfDocument, RvngSeek.Set);
                version = header.MajorVersion;
                if (version == 1)
                {
                    // Some producers put a second header where the records should start.
                    if (Load(graphics) is { Supported: true } second)
                    {
                        graphics.Seek(second.StartOfDocument + 16L, RvngSeek.Set);
                        version = second.MajorVersion;
                    }
                    else graphics.Seek(header.StartOfDocument, RvngSeek.Set);
                }
            }
            else graphics.Seek(0, RvngSeek.Set);   // force headerless data through

            return version switch
            {
                1 => new Wpg1Parser(graphics, painter).Parse(),
                2 => new Wpg2Parser(graphics, painter).Parse(),
                _ => false,
            };
        }
        catch (Exception)
        {
            return false;   // damaged input must not take the caller down
        }
    }
}
