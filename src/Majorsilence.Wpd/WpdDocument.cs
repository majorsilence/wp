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
    /// <remarks>Of libwpd's two guesses for headerless files, only WP 4.2 is ported; WP 1 (Mac) is not yet.</remarks>
    public static WpdConfidence IsFileFormatSupported(IRvngInputStream? input)
    {
        if (input is null) return WpdConfidence.None;
        try
        {
            var document = OpenDocumentStream(input);
            if (document is null) return WpdConfidence.None;

            var header = WpdHeader.Construct(document, null);
            if (header is null) return WP42Heuristics.isWP42FileFormat(document, null);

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

    /// <summary>
    /// Parses <paramref name="input"/> and reports its content to <paramref name="documentInterface"/>. Mirrors <c>WPDocument::parse</c>.
    /// All but WP 1 (Mac) is ported so far; other formats answer <see cref="WpdResult.UnknownError"/>.
    /// </summary>
    public static WpdResult Parse(IRvngInputStream? input, Revenge.IRvngTextInterface documentInterface)
    {
        ArgumentNullException.ThrowIfNull(documentInterface);
        if (input is null) return WpdResult.FileAccessError;
        try
        {
            input.Seek(0, RvngSeek.Set);
            var document = OpenDocumentStream(input);
            if (document is null) return WpdResult.OleError;

            var header = WpdHeader.Construct(document, null);
            // Files before WordPerfect 5 have no header; their format is guessed from their content.
            if (header is null)
            {
                if (WP42Heuristics.isWP42FileFormat(document, null) != WpdConfidence.Excellent) return WpdResult.FileAccessError;
                new WP42Parser(document, null).parse(documentInterface);
                return WpdResult.Ok;
            }

            if (header.FileType == 0x2C && header.MajorVersion is 0x02 or 0x03 or 0x04)
            {
                new WP3Parser(document, header, null).parse(documentInterface);
                return WpdResult.Ok;
            }

            if (header.FileType != 0x0A) return WpdResult.UnknownError;

            WpxParser parser;
            switch (header.MajorVersion)
            {
                case 0x00: parser = new WP5Parser(document, header, null); break;
                case 0x02: parser = new WP6Parser(document, header, null); break;
                default: return WpdResult.UnknownError;
            }

            parser.parse(documentInterface);
            return WpdResult.Ok;
        }
        catch (WpdFileException) { return WpdResult.FileAccessError; }
        catch (WpdParseException) { return WpdResult.ParseError; }
        catch (WpdUnsupportedEncryptionException) { return WpdResult.UnsupportedEncryptionError; }
        catch (Exception) { return WpdResult.UnknownError; }   // upstream's catch (...): a damaged file must not crash the caller
    }

    /// <summary>The WP5 table or box WordPerfect for Mac can embed in a WP3 document.</summary>
    internal static void ParseEmbeddedWp5(IRvngInputStream? input, Revenge.IRvngTextInterface documentInterface)
    {
        if (input is null) return;
        try
        {
            new WP5Parser(input, null, null).parseSubDocument(documentInterface);
        }
        catch (Exception) { }   // upstream answers with an error code its caller ignores
    }
}
