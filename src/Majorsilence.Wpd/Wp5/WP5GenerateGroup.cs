using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

// Not in libwpd, which skips this group (0xD7): the marks around text for a table of contents.
internal class WP5GenerateGroup : WP5VariableLengthGroup
{
    private byte flags = 0xFF;

    internal WP5GenerateGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }

    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        if (getSubGroup() <= 1) flags = Wpx.U8(input, encryption);
    }

    internal override void parse(WP5Listener listener)
    {
        // 0 to 4 are the five levels of the table of contents; higher values mark for lists, which are not read.
        if (getSubGroup() <= 1 && flags < 5) listener.contentsMark(getSubGroup() == 0, flags + 1);
    }
}
