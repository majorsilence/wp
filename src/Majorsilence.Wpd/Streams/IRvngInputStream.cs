// Replaces librevenge's RVNGInputStream (inc/librevenge-stream/RVNGStream.h), MPL 2.0 / LGPLv2.1+, used under LGPL 2.1+.

namespace Majorsilence.Wpd.Streams;

/// <summary>How <see cref="IRvngInputStream.Seek"/> interprets its offset.</summary>
public enum RvngSeek
{
    /// <summary>Relative to the current position.</summary>
    Current,
    /// <summary>Relative to the start.</summary>
    Set,
    /// <summary>Relative to the end.</summary>
    End,
}

/// <summary>
/// The byte source the parsers read. A flat file, or an OLE2 compound file whose named streams are reachable through
/// <see cref="GetSubStreamByName"/>. Mirrors <c>RVNGInputStream</c>, including its clamping seek, because the parsers rely
/// on that behaviour on truncated files.
/// </summary>
public interface IRvngInputStream
{
    /// <summary>Gets whether this is an OLE2 compound file.</summary>
    bool IsStructured { get; }

    /// <summary>Gets the number of named streams in a structured file.</summary>
    int SubStreamCount { get; }

    /// <summary>Gets the name of a named stream by index, or null.</summary>
    string? SubStreamName(int id);

    /// <summary>Gets whether a named stream exists.</summary>
    bool ExistsSubStream(string name);

    /// <summary>Opens a named stream, or null when absent, empty or unreadable.</summary>
    IRvngInputStream? GetSubStreamByName(string name);

    /// <summary>Opens a named stream by index, or null.</summary>
    IRvngInputStream? GetSubStreamById(int id);

    /// <summary>Reads up to <paramref name="numBytes"/> bytes; returns fewer (possibly none) at the end.</summary>
    ReadOnlySpan<byte> Read(long numBytes);

    /// <summary>Moves the position. Returns 0, or -1 when the target was outside the stream and has been clamped to it.</summary>
    int Seek(long offset, RvngSeek origin);

    /// <summary>Gets the position of the next byte to read.</summary>
    long Tell();

    /// <summary>Gets whether the position is at the end.</summary>
    bool IsEnd { get; }
}
