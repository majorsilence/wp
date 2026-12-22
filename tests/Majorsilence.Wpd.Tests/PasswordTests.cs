using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using Xunit;

namespace Majorsilence.Wpd.Tests;

public class PasswordTests
{
    /// <summary>WordPerfect's XOR scheme is its own inverse, so this both encrypts and decrypts.</summary>
    private static void Xor(byte[] data, string password, int start)
    {
        var key = password.ToUpperInvariant();
        var maskBase = (byte)(key.Length + 1);
        for (var i = start; i < data.Length; i++)
            data[i] ^= (byte)(key[(i - start) % key.Length] ^ (byte)(maskBase + (i - start)));
    }

    private static (WpdResult, string) Dump(byte[] data, string? password)
    {
        var writer = new StringWriter();
        WpdResult result;
        using (var generator = new RvngRawTextGenerator(writer))
            result = WpdDocument.Parse(new RvngMemoryInputStream(data), generator, password);
        return (result, writer.ToString());
    }

    /// <summary>A WP5 regression document, encrypted here, reads the same with its password as it did in the clear.</summary>
    [Fact]
    public void Encrypted_wp5_document_opens_with_its_password()
    {
        TestSet.RequireOrSkip();
        var file = TestSet.Documents("WP5").First(f => File.Exists(f + ".raw"));
        var data = File.ReadAllBytes(file);
        var checkSum = new WpdEncryption("secret", 16).GetCheckSum();
        Xor(data, "secret", 16);
        data[12] = (byte)(checkSum >> 8);   // WP5 stores the check sum byte-swapped
        data[13] = (byte)checkSum;

        Assert.Equal(WpdPasswordMatch.Ok, WpdDocument.VerifyPassword(new RvngMemoryInputStream(data), "Secret"));
        Assert.Equal(WpdPasswordMatch.None, WpdDocument.VerifyPassword(new RvngMemoryInputStream(data), "wrong"));
        Assert.Equal(WpdResult.PasswordMismatchError, Dump(data, "wrong").Item1);

        var (result, raw) = Dump(data, "secret");
        Assert.Equal(WpdResult.Ok, result);
        Assert.Equal(File.ReadAllText(file + ".raw"), raw);
    }
}
