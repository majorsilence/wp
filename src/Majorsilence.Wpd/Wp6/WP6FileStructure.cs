// Ported from libwpd (src/lib/WP6FileStructure.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.

namespace Majorsilence.Wpd;

internal static class WP6FileStructure
{
    internal static readonly byte[] WP6_FIXED_LENGTH_FUNCTION_GROUP_SIZE = { 4, 5, 3, 3, 3, 3, 4, 4, 4, 5, 5, 6, 6, 8, 8, 255 };
}
