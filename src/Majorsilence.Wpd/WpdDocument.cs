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

/// <summary>The answer of <see cref="WpdDocument.VerifyPassword"/>. Mirrors <c>WPDPasswordMatch</c>.</summary>
public enum WpdPasswordMatch
{
    /// <summary>The password is wrong, or the document is not encrypted.</summary>
    None,
    /// <summary>It cannot be told: no password, or a kind of encryption that is not supported (WP6 and later).</summary>
    DontKnow,
    /// <summary>The password opens the document.</summary>
    Ok,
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
    public static WpdConfidence IsFileFormatSupported(IRvngInputStream? input)
    {
        if (input is null) return WpdConfidence.None;
        try
        {
            var document = OpenDocumentStream(input);
            if (document is null) return WpdConfidence.None;

            var header = WpdHeader.Construct(document, null);
            if (header is null)
            {
                var wp1 = WP1Heuristics.isWP1FileFormat(document, null);
                var wp42 = WP42Heuristics.isWP42FileFormat(document, null);
                return wp1 != WpdConfidence.None && wp1 >= wp42 ? wp1 : wp42;
            }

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

    /// <summary>Says whether <paramref name="password"/> matches the check sum the document stores. Mirrors <c>WPDocument::verifyPassword</c>.</summary>
    public static WpdPasswordMatch VerifyPassword(IRvngInputStream? input, string? password)
    {
        if (password is null || input is null) return WpdPasswordMatch.DontKnow;
        try
        {
            input.Seek(0, RvngSeek.Set);
            var document = OpenDocumentStream(input);
            if (document is null) return WpdPasswordMatch.None;

            var header = WpdHeader.Construct(document, null);
            if (header is not null)
            {
                if (header.DocumentEncryption == 0) return WpdPasswordMatch.None;
                if (header.MajorVersion == 0x02 && header.FileType == 0x0A) return WpdPasswordMatch.DontKnow;
                return header.DocumentEncryption == new WpdEncryption(password, 0).GetCheckSum() ? WpdPasswordMatch.Ok : WpdPasswordMatch.None;
            }

            var match = WP1Heuristics.verifyPassword(document, password);
            if (match == WpdPasswordMatch.None)
                match = (WpdPasswordMatch)Math.Max((int)match, (int)WP42Heuristics.verifyPassword(document, password));
            return match;
        }
        catch (Exception)
        {
            return WpdPasswordMatch.DontKnow;
        }
    }

    /// <summary>
    /// Parses <paramref name="input"/> and reports its content to <paramref name="documentInterface"/>. Mirrors <c>WPDocument::parse</c>.
    /// </summary>
    public static WpdResult Parse(IRvngInputStream? input, Revenge.IRvngTextInterface documentInterface, string? password = null)
    {
        ArgumentNullException.ThrowIfNull(documentInterface);
        if (input is null) return WpdResult.FileAccessError;
        try
        {
            if (password is not null && VerifyPassword(input, password) != WpdPasswordMatch.Ok) return WpdResult.PasswordMismatchError;

            input.Seek(0, RvngSeek.Set);
            var document = OpenDocumentStream(input);
            if (document is null) return WpdResult.OleError;

            WpdEncryption? Decryptor(long start) => password is null ? null : new WpdEncryption(password, start);

            var header = WpdHeader.Construct(document, null);
            // Files before WordPerfect 5 have no header; their format is guessed from their content.
            if (header is null)
            {
                if (WP1Heuristics.isWP1FileFormat(document, password) == WpdConfidence.Excellent)
                    new WP1Parser(document, Decryptor(6)).parse(documentInterface);
                else if (WP42Heuristics.isWP42FileFormat(document, password) == WpdConfidence.Excellent)
                    new WP42Parser(document, Decryptor(6)).parse(documentInterface);
                else
                    return WpdResult.FileAccessError;
                return WpdResult.Ok;
            }

            if (header.FileType == 0x2C && header.MajorVersion is 0x02 or 0x03 or 0x04)
            {
                new WP3Parser(document, header, Decryptor(header.DocumentOffset)).parse(documentInterface);
                return WpdResult.Ok;
            }

            if (header.FileType != 0x0A) return WpdResult.UnknownError;

            WpxParser parser;
            switch (header.MajorVersion)
            {
                case 0x00: parser = new WP5Parser(document, header, Decryptor(16)); break;
                case 0x02 when password is null: parser = new WP6Parser(document, header, null); break;
                case 0x02: return WpdResult.UnsupportedEncryptionError;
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
