// Original code: a reader for the OLE2 "compound file" container ([MS-CFB]) that WordPerfect 6 and later use.
// Written for this project, not ported from POLE. It tolerates damage the way a recovery tool must: every chain walk is
// bounded, every sector index is checked, and a bad stream is reported as absent rather than throwing.

using System.Text;

namespace Majorsilence.Wpd.Streams;

/// <summary>A read-only view of an OLE2 compound file held in memory.</summary>
internal sealed class CompoundFile
{
    private const uint EndOfChain = 0xFFFFFFFE;
    private const uint FatSector = 0xFFFFFFFD;
    private const uint DifSector = 0xFFFFFFFC;
    private const uint Free = 0xFFFFFFFF;
    private const uint MaxRegular = 0xFFFFFFFA;
    private static readonly byte[] Signature = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    private readonly byte[] data;
    private readonly int sectorSize;
    private readonly int miniSectorSize;
    private readonly uint miniCutoff;
    private readonly uint[] fat;
    private uint[] miniFat = [];
    private byte[] miniStream = [];
    private readonly Dictionary<string, (uint Start, long Size)> streams = new(StringComparer.Ordinal);

    private CompoundFile(byte[] data, int sectorSize, int miniSectorSize, uint miniCutoff, uint[] fat)
    {
        this.data = data;
        this.sectorSize = sectorSize;
        this.miniSectorSize = miniSectorSize;
        this.miniCutoff = miniCutoff;
        this.fat = fat;
    }

    /// <summary>Gets the stream names (paths like <c>Storage/Stream</c>) in directory order.</summary>
    public List<string> StreamNames { get; } = [];

    /// <summary>Returns the container, or null when <paramref name="data"/> is not a usable compound file.</summary>
    public static CompoundFile? TryOpen(byte[] data)
    {
        try
        {
            return Open(data);
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentException or OverflowException or InvalidDataException)
        {
            return null;
        }
    }

    private static CompoundFile? Open(byte[] data)
    {
        if (data.Length < 512 || !data.AsSpan(0, 8).SequenceEqual(Signature)) return null;

        var sectorShift = BitConverter.ToUInt16(data, 0x1E);
        var miniShift = BitConverter.ToUInt16(data, 0x20);
        if (sectorShift is not (9 or 12) || miniShift is < 4 or > 9) return null;

        var sectorSize = 1 << sectorShift;
        var fatCount = BitConverter.ToUInt32(data, 0x2C);
        var dirStart = BitConverter.ToUInt32(data, 0x30);
        var miniCutoff = BitConverter.ToUInt32(data, 0x38);
        var miniFatStart = BitConverter.ToUInt32(data, 0x3C);
        var miniFatCount = BitConverter.ToUInt32(data, 0x40);
        var difStart = BitConverter.ToUInt32(data, 0x44);
        var difCount = BitConverter.ToUInt32(data, 0x48);

        var maxSectors = (data.Length - 512L) / sectorSize + 1;
        if (fatCount == 0 || fatCount > maxSectors) return null;

        // The list of FAT sectors: 109 in the header, then chained DIFAT sectors.
        var fatSectors = new List<uint>();
        for (var i = 0; i < 109 && fatSectors.Count < fatCount; i++)
        {
            var s = BitConverter.ToUInt32(data, 0x4C + 4 * i);
            if (s <= MaxRegular) fatSectors.Add(s);
        }

        var perDif = sectorSize / 4 - 1;
        var dif = difStart;
        for (uint n = 0; n < difCount && dif <= MaxRegular && fatSectors.Count < fatCount; n++)
        {
            var off = SectorOffset(dif, sectorSize, data.Length);
            if (off < 0) return null;
            for (var i = 0; i < perDif && fatSectors.Count < fatCount; i++)
            {
                var s = BitConverter.ToUInt32(data, (int)off + 4 * i);
                if (s <= MaxRegular) fatSectors.Add(s);
            }

            dif = BitConverter.ToUInt32(data, (int)off + 4 * perDif);
        }

        var perSector = sectorSize / 4;
        var fat = new uint[fatSectors.Count * perSector];
        for (var f = 0; f < fatSectors.Count; f++)
        {
            var off = SectorOffset(fatSectors[f], sectorSize, data.Length);
            if (off < 0) return null;
            for (var i = 0; i < perSector; i++)
                fat[f * perSector + i] = BitConverter.ToUInt32(data, (int)off + 4 * i);
        }

        var file = new CompoundFile(data, sectorSize, 1 << miniShift, miniCutoff, fat);

        var dir = file.ReadChain(dirStart, long.MaxValue);
        if (dir is null || dir.Length < 128) return null;

        if (miniFatCount > 0 && miniFatStart <= MaxRegular)
        {
            var mf = file.ReadChain(miniFatStart, long.MaxValue);
            if (mf is not null)
            {
                file.miniFat = new uint[mf.Length / 4];
                for (var i = 0; i < file.miniFat.Length; i++) file.miniFat[i] = BitConverter.ToUInt32(mf, 4 * i);
            }
        }

        // Entry 0 is the root; its data is the mini stream.
        var rootStart = BitConverter.ToUInt32(dir, 116);
        var rootSize = BitConverter.ToUInt32(dir, 120);
        if (rootStart <= MaxRegular) file.miniStream = file.ReadChain(rootStart, rootSize) ?? [];

        file.WalkDirectory(dir);
        return file;
    }

    private static long SectorOffset(uint sector, int sectorSize, int length)
    {
        if (sector > MaxRegular) return -1;
        var off = (sector + 1L) * sectorSize;
        return off + sectorSize <= length ? off : -1;
    }

    /// <summary>Reads the named stream, or null when it is absent or its data is unreadable.</summary>
    public byte[]? ReadStream(string name)
    {
        if (!streams.TryGetValue(name, out var s)) return null;
        return s.Size < miniCutoff ? ReadMiniChain(s.Start, s.Size) : ReadChain(s.Start, s.Size);
    }

    // Follows a FAT chain, taking at most `limit` bytes. Returns null on a bad sector, a loop or a short chain.
    private byte[]? ReadChain(uint start, long limit)
    {
        if (limit == 0) return [];
        var needed = limit == long.MaxValue ? long.MaxValue : limit;
        var maxSectors = data.Length / sectorSize + 1;
        using var ms = new MemoryStream();
        var sector = start;
        for (var count = 0; sector != EndOfChain; count++)
        {
            if (count > maxSectors || sector > MaxRegular || sector >= fat.Length) return null;
            var off = SectorOffset(sector, sectorSize, data.Length);
            if (off < 0) return null;
            var take = (int)Math.Min(sectorSize, needed - ms.Length);
            ms.Write(data, (int)off, take);
            if (ms.Length >= needed) break;
            sector = fat[sector];
        }

        if (needed != long.MaxValue && ms.Length < needed) return null;
        return ms.ToArray();
    }

    private byte[]? ReadMiniChain(uint start, long size)
    {
        if (size == 0) return [];
        var result = new byte[size];
        var written = 0;
        var sector = start;
        var maxSectors = miniFat.Length + 1;
        for (var count = 0; written < size; count++)
        {
            if (count > maxSectors || sector > MaxRegular || sector >= miniFat.Length) return null;
            var off = (long)sector * miniSectorSize;
            if (off + miniSectorSize > miniStream.Length) return null;
            var take = (int)Math.Min(miniSectorSize, size - written);
            Array.Copy(miniStream, off, result, written, take);
            written += take;
            sector = miniFat[sector];
        }

        return result;
    }

    // Depth-first over the red-black tree of siblings, with a visited set so a damaged tree cannot loop.
    private void WalkDirectory(byte[] dir)
    {
        var count = dir.Length / 128;
        var visited = new bool[count];

        void Visit(int index, string prefix)
        {
            if (index < 0 || index >= count || visited[index]) return;
            visited[index] = true;
            var e = index * 128;
            var nameLen = BitConverter.ToUInt16(dir, e + 64);
            var type = dir[e + 66];
            var left = BitConverter.ToUInt32(dir, e + 68);
            var right = BitConverter.ToUInt32(dir, e + 72);
            var child = BitConverter.ToUInt32(dir, e + 76);
            var start = BitConverter.ToUInt32(dir, e + 116);
            var size = BitConverter.ToUInt32(dir, e + 120);

            var chars = Math.Clamp(nameLen / 2 - 1, 0, 31);
            var name = Encoding.Unicode.GetString(dir, e, chars * 2);

            Visit(left == Free ? -1 : (int)left, prefix);
            var path = prefix.Length == 0 ? name : prefix + "/" + name;
            if (type == 2)
            {
                if (streams.TryAdd(path, (start, size))) StreamNames.Add(path);
            }
            else if (type == 1)
            {
                Visit(child == Free ? -1 : (int)child, path);
            }

            Visit(right == Free ? -1 : (int)right, prefix);
        }

        // The root entry's child is the top of the tree; its own name is not part of any path.
        var rootChild = BitConverter.ToUInt32(dir, 76);
        visited[0] = true;
        Visit(rootChild == Free ? -1 : (int)rootChild, string.Empty);
    }
}
