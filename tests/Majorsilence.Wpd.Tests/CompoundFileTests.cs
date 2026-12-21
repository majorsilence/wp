using System.Text;
using Majorsilence.Wpd.Streams;
using Xunit;

namespace Majorsilence.Wpd.Tests;

public class CompoundFileTests
{
    private const uint EndOfChain = 0xFFFFFFFE;
    private const uint Free = 0xFFFFFFFF;

    // A version-3 container (512-byte sectors): FAT, directory, mini FAT, mini stream, then a 4096-byte regular stream.
    //   sector 0 FAT | 1 directory | 2 mini FAT | 3 mini stream (root data) | 4..11 "Big"
    // "PerfectOffice_MAIN" is 100 bytes, so it lives in the mini stream (cut-off is 4096), over two 64-byte mini sectors.
    private static byte[] Build(out byte[] mainBytes, out byte[] bigBytes)
    {
        mainBytes = Enumerable.Range(0, 100).Select(i => (byte)(i + 1)).ToArray();
        bigBytes = Enumerable.Range(0, 4096).Select(i => (byte)(i * 7)).ToArray();

        var file = new byte[512 * 13];
        void U16(int o, int v) => BitConverter.GetBytes((ushort)v).CopyTo(file, o);
        void U32(int o, uint v) => BitConverter.GetBytes(v).CopyTo(file, o);

        new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }.CopyTo(file, 0);
        U16(0x18, 0x3E); U16(0x1A, 3); U16(0x1C, 0xFFFE);
        U16(0x1E, 9); U16(0x20, 6);
        U32(0x2C, 1); U32(0x30, 1); U32(0x38, 4096); U32(0x3C, 2); U32(0x40, 1); U32(0x44, EndOfChain); U32(0x48, 0);
        U32(0x4C, 0);
        for (var i = 1; i < 109; i++) U32(0x4C + 4 * i, Free);

        int Sector(int n) => 512 * (n + 1);

        // FAT
        for (var i = 0; i < 128; i++) U32(Sector(0) + 4 * i, Free);
        U32(Sector(0), 0xFFFFFFFD); U32(Sector(0) + 4, EndOfChain); U32(Sector(0) + 8, EndOfChain); U32(Sector(0) + 12, EndOfChain);
        for (var s = 4; s < 11; s++) U32(Sector(0) + 4 * s, (uint)(s + 1));
        U32(Sector(0) + 4 * 11, EndOfChain);

        // Directory: root, PerfectOffice_MAIN (mini), Big (regular); Big is the right sibling of MAIN.
        void Entry(int index, string name, byte type, uint left, uint right, uint child, uint start, uint size)
        {
            var o = Sector(1) + 128 * index;
            Encoding.Unicode.GetBytes(name).CopyTo(file, o);
            U16(o + 64, (name.Length + 1) * 2);
            file[o + 66] = type; file[o + 67] = 1;
            U32(o + 68, left); U32(o + 72, right); U32(o + 76, child); U32(o + 116, start); U32(o + 120, size);
        }

        Entry(0, "Root Entry", 5, Free, Free, 1, 3, 128);
        Entry(1, "PerfectOffice_MAIN", 2, Free, 2, Free, 0, 100);
        Entry(2, "Big", 2, Free, Free, Free, 4, 4096);
        Entry(3, string.Empty, 0, Free, Free, Free, 0, 0);

        // Mini FAT: MAIN occupies mini sectors 0 and 1.
        for (var i = 0; i < 128; i++) U32(Sector(2) + 4 * i, Free);
        U32(Sector(2), 1); U32(Sector(2) + 4, EndOfChain);

        mainBytes.CopyTo(file, Sector(3));
        bigBytes.CopyTo(file, Sector(4));
        return file;
    }

    [Fact]
    public void Lists_and_reads_mini_and_regular_streams()
    {
        var stream = new RvngMemoryInputStream(Build(out var main, out var big));

        Assert.True(stream.IsStructured);
        Assert.Equal(2, stream.SubStreamCount);
        Assert.True(stream.ExistsSubStream("PerfectOffice_MAIN"));
        Assert.False(stream.ExistsSubStream("perfectoffice_main"));

        var mini = stream.GetSubStreamByName("PerfectOffice_MAIN")!;
        Assert.Equal(main, mini.Read(1000).ToArray());

        var regular = stream.GetSubStreamByName("Big")!;
        Assert.Equal(big, regular.Read(5000).ToArray());
    }

    [Fact]
    public void A_flat_or_damaged_file_is_not_structured_and_never_throws()
    {
        Assert.False(new RvngMemoryInputStream(new byte[2000]).IsStructured);
        Assert.False(new RvngMemoryInputStream([]).IsStructured);

        var file = Build(out _, out _);
        Assert.Null(Record.Exception(() => new RvngMemoryInputStream(file[..1024]).IsStructured));   // truncated: must not throw

        // A FAT chain that loops back on itself while the stream still wants more data must end the walk, not hang.
        BitConverter.GetBytes(4u).CopyTo(file, 512 + 4 * 11);                    // sector 11 -> 4
        BitConverter.GetBytes(20000u).CopyTo(file, 512 * 2 + 128 * 2 + 120);     // "Big" now claims 20000 bytes
        var looped = new RvngMemoryInputStream(file);
        Assert.Null(looped.GetSubStreamByName("Big"));
        Assert.NotNull(looped.GetSubStreamByName("PerfectOffice_MAIN"));
    }

    [Fact]
    public void Truncated_data_makes_the_stream_absent_not_short()
    {
        var file = Build(out _, out _);
        var cut = new RvngMemoryInputStream(file[..(512 * 8)]);   // "Big" runs past the end of the file
        Assert.Null(cut.GetSubStreamByName("Big"));
    }

    [Fact]
    public void The_clamping_seek_matches_librevenge()
    {
        var s = new RvngMemoryInputStream([1, 2, 3, 4]);
        Assert.Equal(-1, s.Seek(10, RvngSeek.Set));
        Assert.Equal(4, s.Tell());
        Assert.True(s.IsEnd);
        Assert.Equal(-1, s.Seek(-9, RvngSeek.Current));
        Assert.Equal(0, s.Tell());
        Assert.Equal(0, s.Seek(-1, RvngSeek.End));
        Assert.Equal([4], s.Read(10).ToArray());
        Assert.Empty(s.Read(10).ToArray());
        Assert.Equal(-1, s.Seek(long.MaxValue, RvngSeek.Current));
    }
}
