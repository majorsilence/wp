// Ported from libwpd (src/lib/WP5FileStructure.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2005-2007 Fridrich Strba (fridrich.strba@bluewin.ch)

namespace Majorsilence.Wpd;

internal static class WP5FileStructure
{
    internal static readonly byte[] WP5_FIXED_LENGTH_FUNCTION_GROUP_SIZE = {
	4,
	9,
	11,
	3,
	3,
	5,
	6,
	7,
	4,
	5,
	6,
	6,
	8,
	10,
	10,
	12
};
}
