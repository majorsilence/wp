// Ported from libwpd (src/lib/WP6CommentAnnotationPacket.h, WP6CommentAnnotationPacket.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2007 Fridrich Strba (fridrich.strba@bluewin.ch)
// Copyright (C) 2007 Novell Inc. (http://www.novell.com)
// First pass produced by a script, then fixed by hand.
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

#nullable disable
#pragma warning disable
using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using static Majorsilence.Wpd.Defs;
using static Majorsilence.Wpd.Cxx;

namespace Majorsilence.Wpd;


internal class WP6CommentAnnotationPacket : WP6PrefixDataPacket
{
    internal ushort m_textPID;
    internal byte m_flags;
    internal override void parse(WP6Listener _unnamed0)
    {

    }
    internal byte getAnnotationFlag()
    {
        return m_flags;
    }
    internal ushort getTextPID()
    {
        return m_textPID;
    }
    internal WP6CommentAnnotationPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_textPID = 0;
        m_flags = 0;
        _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        ushort tmpNumPrefixIDs = Wpx.U16(input, encryption);
        if (tmpNumPrefixIDs != 0x0001)
            return;
        m_textPID = Wpx.U16(input, encryption);
        m_flags = Wpx.U8(input, encryption);
    }
}

