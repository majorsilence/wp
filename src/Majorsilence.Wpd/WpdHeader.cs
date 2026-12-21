// Ported from libwpd (src/lib/WPXHeader.cpp, WP3Header.cpp, WP5Header.cpp, WP6Header.cpp, WP60Header.cpp, WP61Header.cpp, WPXFileStructure.h), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002-2006 William Lachance, Marc Maurer, Fridrich Strba and other libwpd contributors.

using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

/// <summary>
/// The fixed header at the start of a WordPerfect 5 / 6+ / Macintosh file: the "WPC" magic, where the document body starts,
/// the product, file type and version, and an encryption check sum. <see cref="Construct"/> picks the right subclass.
/// </summary>
public abstract class WpdHeader
{
    private const int MagicOffset = 1;
    private const int DocumentPointerOffset = 4;
    private const int ProductTypeOffset = 8;
    private const int EncryptionOffset = 12;

    /// <summary>Creates the header fields. Subclasses read their extra fields from the stream.</summary>
    protected WpdHeader(uint documentOffset, byte productType, byte fileType, byte majorVersion, byte minorVersion, ushort documentEncryption)
    {
        DocumentOffset = documentOffset;
        ProductType = productType;
        FileType = fileType;
        MajorVersion = majorVersion;
        MinorVersion = minorVersion;
        DocumentEncryption = documentEncryption;
    }

    /// <summary>Gets the offset where the document body starts.</summary>
    public uint DocumentOffset { get; }

    /// <summary>Gets the product type byte.</summary>
    public byte ProductType { get; }

    /// <summary>Gets the file type byte: 0x0A WordPerfect document, 0x2C Macintosh document.</summary>
    public byte FileType { get; }

    /// <summary>Gets the major version byte (0 = WP5, 2 = WP6 and later; 2-4 for Macintosh).</summary>
    public byte MajorVersion { get; }

    /// <summary>Gets the minor version byte.</summary>
    public byte MinorVersion { get; }

    /// <summary>Gets the encryption check sum, or 0 for an unencrypted document.</summary>
    public ushort DocumentEncryption { get; }

    /// <summary>
    /// Reads the header at the start of <paramref name="input"/>. Returns null when the magic is wrong or the version is not
    /// one the port reads; throws <see cref="WpdFileException"/> when the file is too short and
    /// <see cref="WpdUnsupportedEncryptionException"/> for an encrypted WP6 document.
    /// </summary>
    public static WpdHeader? Construct(IRvngInputStream input, WpdEncryption? encryption)
    {
        input.Seek(MagicOffset, RvngSeek.Set);
        Span<char> magic = stackalloc char[3];
        for (var i = 0; i < 3 && !input.IsEnd; i++)
            magic[i] = (char)WpdIo.ReadU8(input, encryption);
        if (!magic.SequenceEqual("WPC")) return null;

        input.Seek(DocumentPointerOffset, RvngSeek.Set);
        var documentOffset = WpdIo.ReadU32(input, encryption);

        input.Seek(ProductTypeOffset, RvngSeek.Set);
        var productType = WpdIo.ReadU8(input, encryption);
        var fileType = WpdIo.ReadU8(input, encryption);
        var major = WpdIo.ReadU8(input, encryption);
        var minor = WpdIo.ReadU8(input, encryption);

        input.Seek(EncryptionOffset, RvngSeek.Set);
        var documentEncryption = WpdIo.ReadU16(input, encryption);

        switch (fileType)
        {
            case 0x0A:
                switch (major)
                {
                    case 0x00: // WP5, whose check sum is stored byte-swapped
                        documentEncryption = (ushort)(((documentEncryption & 0xFF00) >> 8) | ((documentEncryption & 0x00FF) << 8));
                        input.Seek(2, RvngSeek.Current); // the reserved 2 bytes
                        return new Wp5Header(documentOffset, productType, fileType, major, minor, documentEncryption);
                    case 0x02:
                        return minor == 0x00
                            ? new Wp60Header(input, encryption, documentOffset, productType, fileType, major, minor, documentEncryption)
                            : new Wp61Header(input, encryption, documentOffset, productType, fileType, major, minor, documentEncryption);
                    default:
                        return null;
                }

            case 0x2C:
                return major is 0x02 or 0x03 or 0x04
                    ? new Wp3Header(documentOffset, productType, fileType, major, minor, documentEncryption)
                    : null;
            default:
                return null;
        }
    }
}

/// <summary>Header of a WordPerfect for Macintosh 2.x to 3.5e document (libwpd <c>WP3Header</c>).</summary>
public sealed class Wp3Header(uint documentOffset, byte productType, byte fileType, byte major, byte minor, ushort encryption)
    : WpdHeader(documentOffset, productType, fileType, major, minor, encryption);

/// <summary>Header of a WordPerfect 5.x document (libwpd <c>WP5Header</c>).</summary>
public sealed class Wp5Header(uint documentOffset, byte productType, byte fileType, byte major, byte minor, ushort encryption)
    : WpdHeader(documentOffset, productType, fileType, major, minor, encryption);

/// <summary>Common part of the WordPerfect 6.0 and 6.1+ headers: where the index of prefix packets sits (libwpd <c>WP6Header</c>).</summary>
public abstract class Wp6Header : WpdHeader
{
    private const int IndexHeaderPointerOffset = 14;
    private const int IndexHeaderNumIndicesPosition = 2;
    private const int IndexHeaderIndicesPosition = 14;

    private readonly ushort indexHeaderOffset;

    /// <summary>Reads the index header pointer. WP6 encryption is not supported, as upstream.</summary>
    protected Wp6Header(IRvngInputStream input, WpdEncryption? encryption, uint documentOffset, byte productType, byte fileType,
        byte major, byte minor, ushort documentEncryption)
        : base(documentOffset, productType, fileType, major, minor, documentEncryption)
    {
        input.Seek(IndexHeaderPointerOffset, RvngSeek.Set);
        indexHeaderOffset = WpdIo.ReadU16(input, encryption);
        // The WP6.0 specification says a pointer below 16 means 16; assumed to hold for 6.1 too.
        if (indexHeaderOffset < 16) indexHeaderOffset = 16;
        if (documentEncryption != 0) throw new WpdUnsupportedEncryptionException();
    }

    /// <summary>Gets the number of prefix indices (packets) the file declares. Valid after construction.</summary>
    public ushort NumPrefixIndices { get; private set; }

    /// <summary>Reads the index header and leaves the stream at the first index entry.</summary>
    protected void ReadIndexInformation(IRvngInputStream input, WpdEncryption? encryption)
    {
        input.Seek(indexHeaderOffset + IndexHeaderNumIndicesPosition, RvngSeek.Set);
        NumPrefixIndices = WpdIo.ReadU16(input, encryption);
        input.Seek(indexHeaderOffset + IndexHeaderIndicesPosition, RvngSeek.Set);
    }
}

/// <summary>Header of a WordPerfect 6.0 document (libwpd <c>WP60Header</c>).</summary>
public sealed class Wp60Header : Wp6Header
{
    internal Wp60Header(IRvngInputStream input, WpdEncryption? encryption, uint documentOffset, byte productType, byte fileType,
        byte major, byte minor, ushort documentEncryption)
        : base(input, encryption, documentOffset, productType, fileType, major, minor, documentEncryption)
        => ReadIndexInformation(input, encryption);
}

/// <summary>Header of a WordPerfect 6.1 and later document, which also records the document size (libwpd <c>WP61Header</c>).</summary>
public sealed class Wp61Header : Wp6Header
{
    private const int DocumentSizeOffset = 20;

    internal Wp61Header(IRvngInputStream input, WpdEncryption? encryption, uint documentOffset, byte productType, byte fileType,
        byte major, byte minor, ushort documentEncryption)
        : base(input, encryption, documentOffset, productType, fileType, major, minor, documentEncryption)
    {
        input.Seek(DocumentSizeOffset, RvngSeek.Set);
        DocumentSize = WpdIo.ReadU32(input, encryption);
        ReadIndexInformation(input, encryption);
    }

    /// <summary>Gets the position of the end of the document.</summary>
    public uint DocumentSize { get; }
}
