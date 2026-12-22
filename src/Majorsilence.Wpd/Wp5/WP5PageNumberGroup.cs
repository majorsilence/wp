// Not in libwpd, which ignores this group: the page number inside a header or footer (group 0xD8, subgroup 3, inferred from
// the structure of real documents). Copyright (C) 2026 the Majorsilence.WP authors. LGPL-2.1-or-later; see NOTICE.

#nullable disable
using Majorsilence.Wpd.Streams;

namespace Majorsilence.Wpd;

internal sealed class WP5PageNumberGroup : WP5VariableLengthGroup
{
    internal WP5PageNumberGroup(IRvngInputStream input, WpdEncryption encryption) => _read(input, encryption);

    internal override void parse(WP5Listener listener)
    {
        if (getSubGroup() == 3) listener.insertPageNumber();
    }
}
