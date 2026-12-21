// Replaces librevenge's RVNGMemoryInputStream / RVNGStringStream (src/lib/RVNGMemoryStream.cpp, RVNGStreamImplementation.cpp),
// MPL 2.0 / LGPLv2.1+, used under LGPL 2.1+. The OLE2 container reader is original, not a port of POLE.

namespace Majorsilence.Wpd.Streams;

/// <summary>An in-memory <see cref="IRvngInputStream"/>; detects and exposes an OLE2 compound file inside it.</summary>
public sealed class RvngMemoryInputStream : IRvngInputStream
{
    private readonly byte[] data;
    private long pos;
    private CompoundFile? compound;
    private bool probed;

    /// <summary>Wraps <paramref name="data"/> (not copied).</summary>
    public RvngMemoryInputStream(byte[] data) => this.data = data;

    /// <summary>Reads a whole file into a stream.</summary>
    public static RvngMemoryInputStream FromFile(string path) => new(File.ReadAllBytes(path));

    private CompoundFile? Compound
    {
        get
        {
            if (!probed)
            {
                probed = true;
                compound = CompoundFile.TryOpen(data);
            }

            return compound;
        }
    }

    /// <inheritdoc/>
    public bool IsStructured => Compound is not null;

    /// <inheritdoc/>
    public int SubStreamCount => Compound?.StreamNames.Count ?? 0;

    /// <inheritdoc/>
    public string? SubStreamName(int id)
        => Compound is { } c && id >= 0 && id < c.StreamNames.Count ? c.StreamNames[id] : null;

    /// <inheritdoc/>
    public bool ExistsSubStream(string name) => Compound?.StreamNames.Contains(name) ?? false;

    /// <inheritdoc/>
    public IRvngInputStream? GetSubStreamByName(string name)
    {
        var bytes = Compound?.ReadStream(name);
        return bytes is { Length: > 0 } ? new RvngMemoryInputStream(bytes) : null;
    }

    /// <inheritdoc/>
    public IRvngInputStream? GetSubStreamById(int id) => SubStreamName(id) is { } n ? GetSubStreamByName(n) : null;

    /// <inheritdoc/>
    public ReadOnlySpan<byte> Read(long numBytes)
    {
        if (numBytes <= 0 || pos < 0) return default;
        var remaining = pos < data.Length ? data.Length - pos : 0;
        var count = Math.Min(numBytes, remaining);
        if (count == 0) return default;
        var start = (int)pos;
        pos += count;
        return new ReadOnlySpan<byte>(data, start, (int)count);
    }

    /// <inheritdoc/>
    public int Seek(long offset, RvngSeek origin)
    {
        switch (origin)
        {
            case RvngSeek.Current: pos = SaturatingAdd(pos, offset); break;
            case RvngSeek.Set: pos = offset; break;
            case RvngSeek.End: pos = SaturatingAdd(data.Length, offset); break;
        }

        if (pos < 0)
        {
            pos = 0;
            return -1;
        }

        if (pos > data.Length)
        {
            pos = data.Length;
            return -1;
        }

        return 0;
    }

    /// <inheritdoc/>
    public long Tell() => pos;

    /// <inheritdoc/>
    public bool IsEnd => pos == data.Length;

    private static long SaturatingAdd(long a, long b)
    {
        try { return checked(a + b); }
        catch (OverflowException) { return b < 0 ? long.MinValue : long.MaxValue; }
    }
}
