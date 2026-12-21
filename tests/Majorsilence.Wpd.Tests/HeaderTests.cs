using Majorsilence.Wpd.Streams;
using Xunit;

namespace Majorsilence.Wpd.Tests;

public class HeaderTests
{
    // Builds the smallest header WpdHeader reads: "WPC" at 1, document pointer at 4, product/file/major/minor at 8..11,
    // encryption at 12, then the WP6 index pointer at 14 and size at 20.
    private static RvngMemoryInputStream Wp6(byte minor = 1, ushort encryption = 0, int indexOffset = 30, ushort numIndices = 7)
    {
        var b = new byte[64];
        b[1] = (byte)'W'; b[2] = (byte)'P'; b[3] = (byte)'C';
        BitConverter.GetBytes(0x200u).CopyTo(b, 4);
        b[8] = 1; b[9] = 0x0A; b[10] = 2; b[11] = minor;
        BitConverter.GetBytes(encryption).CopyTo(b, 12);
        BitConverter.GetBytes((ushort)indexOffset).CopyTo(b, 14);
        BitConverter.GetBytes(0x1234u).CopyTo(b, 20);
        BitConverter.GetBytes(numIndices).CopyTo(b, indexOffset + 2);
        return new RvngMemoryInputStream(b);
    }

    [Fact]
    public void Wp61_header_reads_size_and_index_count()
    {
        var h = Assert.IsType<Wp61Header>(WpdHeader.Construct(Wp6(minor: 1), null));
        Assert.Equal(0x200u, h.DocumentOffset);
        Assert.Equal(0x1234u, h.DocumentSize);
        Assert.Equal(7, h.NumPrefixIndices);
        Assert.Equal(WpdConfidence.Excellent, WpdDocument.IsFileFormatSupported(Wp6()));
    }

    [Fact]
    public void Wp60_header_has_no_size_field()
    {
        var h = Assert.IsType<Wp60Header>(WpdHeader.Construct(Wp6(minor: 0), null));
        Assert.Equal(7, h.NumPrefixIndices);
    }

    [Fact]
    public void Index_pointer_below_sixteen_is_taken_as_sixteen()
    {
        var b = new byte[64];
        b[1] = (byte)'W'; b[2] = (byte)'P'; b[3] = (byte)'C';
        b[9] = 0x0A; b[10] = 2; b[11] = 0;
        BitConverter.GetBytes((ushort)3).CopyTo(b, 14);   // pointer 3 -> 16
        BitConverter.GetBytes((ushort)9).CopyTo(b, 16 + 2);
        var h = Assert.IsType<Wp60Header>(WpdHeader.Construct(new RvngMemoryInputStream(b), null));
        Assert.Equal(9, h.NumPrefixIndices);
    }

    [Fact]
    public void Encrypted_wp6_is_refused_by_the_header_and_reported_none()
    {
        Assert.Throws<WpdUnsupportedEncryptionException>(() => WpdHeader.Construct(Wp6(encryption: 0x1111), null));
        // Upstream traps the exception in isFileFormatSupported and answers "none".
        Assert.Equal(WpdConfidence.None, WpdDocument.IsFileFormatSupported(Wp6(encryption: 0x1111)));
    }

    [Fact]
    public void Wrong_magic_or_a_short_file_is_not_a_document()
    {
        Assert.Null(WpdHeader.Construct(new RvngMemoryInputStream(new byte[64]), null));
        Assert.Equal(WpdConfidence.None, WpdDocument.IsFileFormatSupported(new RvngMemoryInputStream([0xFF, (byte)'W', (byte)'P', (byte)'C'])));
        Assert.Equal(WpdConfidence.None, WpdDocument.IsFileFormatSupported(new RvngMemoryInputStream([])));
        Assert.Equal(WpdConfidence.None, WpdDocument.IsFileFormatSupported(null));
    }

    [Fact]
    public void Wp5_encryption_check_sum_is_byte_swapped_and_reported_as_supported()
    {
        var b = new byte[64];
        b[1] = (byte)'W'; b[2] = (byte)'P'; b[3] = (byte)'C';
        b[9] = 0x0A; b[10] = 0; b[12] = 0x34; b[13] = 0x12;
        var h = Assert.IsType<Wp5Header>(WpdHeader.Construct(new RvngMemoryInputStream(b), null));
        Assert.Equal(0x3412, h.DocumentEncryption);
        Assert.Equal(WpdConfidence.SupportedEncryption, WpdDocument.IsFileFormatSupported(new RvngMemoryInputStream(b)));
    }

    [Theory]
    [InlineData("WP3")]
    [InlineData("WP5")]
    [InlineData("WP6")]
    public void Every_regression_document_with_a_header_is_recognised(string format)
    {
        TestSet.RequireOrSkip();
        var unsupported = new List<string>();
        var checkedCount = 0;
        foreach (var file in TestSet.Documents(format))
        {
            if (Path.GetFileName(file).StartsWith('.')) continue;
            checkedCount++;
            var c = WpdDocument.IsFileFormatSupported(RvngMemoryInputStream.FromFile(file));
            if (c is not (WpdConfidence.Excellent or WpdConfidence.SupportedEncryption))
                unsupported.Add($"{Path.GetFileName(file)}: {c}");
        }

        Assert.True(checkedCount > 0);
        Assert.True(unsupported.Count == 0, string.Join("\n", unsupported));
    }

    [Fact]
    public void Encryption_check_sum_matches_wordperfects_rotate_and_xor()
    {
        // 'A' = 0x41: ((0 >> 1) | (0 << 15)) ^ 0x4100 = 0x4100; then 'B': ((0x4100 >> 1) | (0x4100 << 15)) ^ 0x4200 = 0x6280.
        Assert.Equal(0x6280, new WpdEncryption("ab", 0).GetCheckSum());
        Assert.Equal(0, new WpdEncryption(null, 0).GetCheckSum());
    }

    [Fact]
    public void Decryption_xors_from_the_start_offset_only()
    {
        // password "A": base 2; byte at offset n >= start is data ^ ('A' ^ (byte)(2 + (n - start))).
        var enc = new WpdEncryption("a", 2);
        var stream = new RvngMemoryInputStream([0x10, 0x20, 0x30, 0x40]);
        var read = enc.ReadAndDecrypt(stream, 4).ToArray();
        Assert.Equal([0x10, 0x20, 0x30 ^ (0x41 ^ 2), 0x40 ^ (0x41 ^ 3)], read);
    }
}
