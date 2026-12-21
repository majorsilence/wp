// Ported from libwpd (src/lib/libwpd_internal.cpp (read helpers)), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002-2006 William Lachance, Marc Maurer, Fridrich Strba and other libwpd contributors.

using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

/// <summary>
/// The primitive reads every parser uses (<c>readU8</c>, <c>readU16</c>...), optionally through a <see cref="WpdEncryption"/>.
/// Like upstream they throw <see cref="WpdFileException"/> when the stream cannot supply the bytes, which is how a parser
/// learns a file is truncated.
/// </summary>
internal static class WpdIo
{
    private static ReadOnlySpan<byte> Take(IRvngInputStream input, WpdEncryption? encryption, int count)
    {
        var bytes = encryption is null ? input.Read(count) : encryption.ReadAndDecrypt(input, count);
        if (bytes.Length != count) throw new WpdFileException();
        return bytes;
    }

    public static byte ReadU8(IRvngInputStream input, WpdEncryption? encryption) => Take(input, encryption, 1)[0];

    public static ushort ReadU16(IRvngInputStream input, WpdEncryption? encryption, bool bigEndian = false)
    {
        var p = Take(input, encryption, 2);
        return bigEndian ? (ushort)(p[1] | (p[0] << 8)) : (ushort)(p[0] | (p[1] << 8));
    }

    public static short ReadS16(IRvngInputStream input, WpdEncryption? encryption, bool bigEndian = false)
        => (short)ReadU16(input, encryption, bigEndian);

    public static uint ReadU32(IRvngInputStream input, WpdEncryption? encryption, bool bigEndian = false)
    {
        var p = Take(input, encryption, 4);
        return bigEndian
            ? p[3] | ((uint)p[2] << 8) | ((uint)p[1] << 16) | ((uint)p[0] << 24)
            : p[0] | ((uint)p[1] << 8) | ((uint)p[2] << 16) | ((uint)p[3] << 24);
    }

    /// <summary>Bytes left after the current position, or <see cref="ulong.MaxValue"/> if the stream cannot seek to its end.</summary>
    public static ulong GetRemainingLength(IRvngInputStream input)
    {
        var position = input.Tell();
        if (input.Seek(0, RvngSeek.End) != 0)
        {
            input.Seek(position, RvngSeek.Set);
            return ulong.MaxValue;
        }

        var end = input.Tell();
        input.Seek(position, RvngSeek.Set);
        return end > position ? (ulong)(end - position) : 0;
    }
}
