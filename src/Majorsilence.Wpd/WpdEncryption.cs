// Ported from libwpd (src/lib/WPXEncryption.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002-2006 William Lachance, Marc Maurer, Fridrich Strba and other libwpd contributors.

using System.Text;
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

/// <summary>The XOR scheme old WordPerfect versions use for password-protected files. Mirrors <c>WPXEncryption</c>.</summary>
public sealed class WpdEncryption
{
    private readonly byte[] password;
    private long encryptionStartOffset;
    private byte encryptionMaskBase;

    // WP3 resource forks restart the key stream for their picture resources.
    internal long EncryptionStartOffset { get => encryptionStartOffset; set => encryptionStartOffset = value; }
    internal byte EncryptionMaskBase { get => encryptionMaskBase; set => encryptionMaskBase = value; }

    /// <summary>Creates the decryptor. The password is upper-cased as WordPerfect does; an empty one decrypts nothing.</summary>
    public WpdEncryption(string? password, long encryptionStartOffset)
    {
        this.encryptionStartOffset = encryptionStartOffset;
        var bytes = Encoding.UTF8.GetBytes(password ?? string.Empty);
        for (var i = 0; i < bytes.Length; i++)
            if (bytes[i] is >= (byte)'a' and <= (byte)'z') bytes[i] = (byte)(bytes[i] - 'a' + 'A');
        this.password = bytes;
        encryptionMaskBase = (byte)(bytes.Length + 1);
    }

    /// <summary>Gets the 16-bit check sum of the password, which the file header stores to verify it.</summary>
    public ushort GetCheckSum()
    {
        if (password.Length == 0) return 0;
        ushort checkSum = 0;
        foreach (var b in password)
            checkSum = (ushort)(((checkSum >> 1) | (checkSum << 15)) ^ (b << 8));
        return checkSum;
    }

    /// <summary>Reads bytes from <paramref name="input"/> and decrypts those past the encryption start offset.</summary>
    public ReadOnlySpan<byte> ReadAndDecrypt(IRvngInputStream input, long numBytes)
    {
        if (password.Length == 0 || encryptionStartOffset > input.Tell() + numBytes)
            return input.Read(numBytes);

        var readStart = input.Tell();
        var encrypted = input.Read(numBytes);
        var buffer = new byte[encrypted.Length];
        for (var i = 0; i < buffer.Length; i++)
        {
            if (readStart + i < encryptionStartOffset)
            {
                buffer[i] = encrypted[i];
            }
            else
            {
                var rel = readStart + i - encryptionStartOffset;
                var mask = (byte)(encryptionMaskBase + rel);
                buffer[i] = (byte)(encrypted[i] ^ (password[(int)(rel % password.Length)] ^ mask));
            }
        }

        return buffer;
    }
}
