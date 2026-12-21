// Ported from libwpd (inc/libwpd/WPDocument.h, src/lib/WPDocument.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002-2006 William Lachance, Marc Maurer, Fridrich Strba and other libwpd contributors.

using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

/// <summary>How sure <see cref="WpdDocument.IsFileFormatSupported"/> is that a stream can be parsed. Mirrors <c>WPDConfidence</c>.</summary>
public enum WpdConfidence
{
    /// <summary>Not a document this library reads.</summary>
    None,
    /// <summary>Probably readable (only the headerless WP1 / WP4.2 heuristics give this).</summary>
    Poor,
    /// <summary>A WP6+ document that is encrypted: unreadable.</summary>
    UnsupportedEncryption,
    /// <summary>A WP5 / Macintosh document that is encrypted: readable with the password.</summary>
    SupportedEncryption,
    /// <summary>Readable.</summary>
    Excellent,
}

/// <summary>The outcome of a parse. Mirrors <c>WPDResult</c>.</summary>
public enum WpdResult
{
    /// <summary>Parsed.</summary>
    Ok,
    /// <summary>The file could not be read.</summary>
    FileAccessError,
    /// <summary>The file is damaged.</summary>
    ParseError,
    /// <summary>The OLE container has no WordPerfect stream.</summary>
    OleError,
    /// <summary>The file is encrypted in a way that cannot be handled.</summary>
    UnsupportedEncryptionError,
    /// <summary>The password is wrong.</summary>
    PasswordMismatchError,
    /// <summary>Any other failure.</summary>
    UnknownError,
}

/// <summary>Entry points of the libwpd port. Mirrors <c>libwpd::WPDocument</c>.</summary>
public static class WpdDocument
{
    /// <summary>Returns the stream holding the document: the <c>PerfectOffice_MAIN</c> sub-stream of an OLE file, or the input itself.</summary>
    internal static IRvngInputStream? OpenDocumentStream(IRvngInputStream input)
        => input.IsStructured ? input.GetSubStreamByName("PerfectOffice_MAIN") : input;

    /// <summary>
    /// Says whether <paramref name="input"/> looks like a document the port can parse.
    /// </summary>
    /// <remarks>
    /// Headerless WP1 and WP4.2 detection (libwpd's <c>WP1Heuristics</c> and <c>WP42Heuristics</c>) is not ported yet, so those
    /// report <see cref="WpdConfidence.None"/> for now.
    /// </remarks>
    public static WpdConfidence IsFileFormatSupported(IRvngInputStream? input)
    {
        if (input is null) return WpdConfidence.None;
        try
        {
            var document = OpenDocumentStream(input);
            if (document is null) return WpdConfidence.None;

            var header = WpdHeader.Construct(document, null);
            if (header is null) return WpdConfidence.None;

            var confidence = header.FileType switch
            {
                0x0A => header.MajorVersion is 0x00 or 0x02 ? WpdConfidence.Excellent : WpdConfidence.None,
                0x2C => header.MajorVersion is 0x02 or 0x03 or 0x04 ? WpdConfidence.Excellent : WpdConfidence.None,
                _ => WpdConfidence.None,
            };

            if (header.DocumentEncryption != 0)
                confidence = header.MajorVersion == 0x02 ? WpdConfidence.UnsupportedEncryption : WpdConfidence.SupportedEncryption;
            return confidence;
        }
        catch (WpdException)
        {
            // Upstream traps every exception here and answers "not supported"; a truncated file is simply not a document.
            return WpdConfidence.None;
        }
    }
}
