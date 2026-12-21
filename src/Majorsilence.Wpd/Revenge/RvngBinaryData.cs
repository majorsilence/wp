// Ported from librevenge (src/lib/RVNGBinaryData.cpp), https://sourceforge.net/p/libwpd/librevenge
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 William Lachance, 2005 Net Integration Technologies, and other librevenge contributors.

namespace Majorsilence.Wpd.Revenge;

/// <summary>A byte buffer that prints as base64, as <c>RVNGBinaryData</c> does.</summary>
public sealed class RvngBinaryData
{
    private byte[] buffer;

    /// <summary>Creates an empty buffer.</summary>
    public RvngBinaryData() => buffer = [];

    /// <summary>Creates a buffer holding a copy of <paramref name="data"/>.</summary>
    public RvngBinaryData(ReadOnlySpan<byte> data) => buffer = data.ToArray();

    /// <summary>Gets the number of bytes.</summary>
    public int Length => buffer.Length;

    /// <summary>Gets whether the buffer is empty.</summary>
    public bool Empty => buffer.Length == 0;

    /// <summary>Gets the bytes.</summary>
    public ReadOnlySpan<byte> Bytes => buffer;

    /// <summary>Appends bytes.</summary>
    public void Append(ReadOnlySpan<byte> data)
    {
        var grown = new byte[buffer.Length + data.Length];
        buffer.CopyTo(grown, 0);
        data.CopyTo(grown.AsSpan(buffer.Length));
        buffer = grown;
    }

    /// <summary>Removes the contents.</summary>
    public void Clear() => buffer = [];

    /// <summary>Gets the contents as standard base64 without line breaks.</summary>
    public string GetBase64Data() => Convert.ToBase64String(buffer);
}
