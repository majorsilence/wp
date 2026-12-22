// Ported from libwpd (src/lib/WP3FileStructure.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2004-2005 Fridrich Strba (fridrich.strba@bluewin.ch)

namespace Majorsilence.Wpd;

internal static class WP3FileStructure
{
    internal static readonly byte[] WP3_FIXED_LENGTH_FUNCTION_GROUP_SIZE = {
	5,
	8,
	7,
	4,
	4,
	7,
	10,
	7,
	4,
	5,
	6,
	6,
	7,
	9,
	7,
	4
};
}
