// Ported from libwpd (src/lib/WP6ExtendedDocumentSummaryPacket.h, WP6ExtendedDocumentSummaryPacket.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP6ExtendedDocumentSummaryPacket : WP6PrefixDataPacket
{
    internal uint m_dataSize;
    internal List<byte> m_streamData = new();
    internal RvngMemoryInputStream m_stream;
    internal WP6ExtendedDocumentSummaryPacket(IRvngInputStream input, WpdEncryption encryption, int _unnamed2, uint dataOffset, uint dataSize) : base(input, encryption)
    {
        m_dataSize = dataSize;
        if (dataSize > 0)
            _read(input, encryption, dataOffset, dataSize);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        if (m_dataSize == 0)
            return;
        if (m_dataSize > (uint.MaxValue / 2))
            m_dataSize = (uint.MaxValue / 2);
        for (uint i=0; i<(uint)m_dataSize; i++)
            m_streamData.Add(Wpx.U8(input, encryption));

        m_stream = new RvngMemoryInputStream(m_streamData.ToArray());
    }
    internal override void parse(WP6Listener listener)
    {
        if (m_stream == null)
            return;
        ushort groupLength = 0;

        for (uint i=0; i < (uint)m_dataSize && !m_stream.IsEnd; i+=groupLength)
        {
            try
            {
                groupLength = Wpx.U16(m_stream, null);
            }
            catch (WpdFileException)
            {
                return;
            }
            if ((groupLength == 0) || m_stream.IsEnd)
                return;
            ushort tagID = Wpx.U16(m_stream, null);
            if (m_stream.IsEnd)
                return;
            if ((m_stream.Seek(2, RvngSeek.Current)) != 0)
                return;

            string name = "";
            ushort wpChar = 0;
            if (!m_stream.IsEnd)
                wpChar = Wpx.U16(m_stream, null);
            for (; wpChar != 0 && !m_stream.IsEnd; wpChar = Wpx.U16(m_stream, null))
            {
                var character = (byte)(wpChar & 0x00FF);
                var characterSet = (byte)((wpChar >> 8) & 0x00FF);
                int len = WpdCharMaps.ExtendedCharacterWP6ToUCS4(character,
                                                     characterSet, out var chars);
                for (int j = 0; j < len; j++)
                    Wpx.AppendUcs4(ref name, chars[j]);
            }

            if (tagID == WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_CREATION_DATE ||
                    tagID == WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_DATE_COMPLETED ||
                    tagID == WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_RECORDED_DATE ||
                    tagID == WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_REVISION_DATE ||
                    tagID == WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY_VERSION_DATE)
            {
                try
                {
                    ushort year = Wpx.U16(m_stream, null);
                    byte month = Wpx.U8(m_stream, null);
                    byte day = Wpx.U8(m_stream, null);
                    byte hour = Wpx.U8(m_stream, null);
                    byte minute = Wpx.U8(m_stream, null);
                    byte second = Wpx.U8(m_stream, null);
                    byte dayOfWeek = Wpx.U8(m_stream, null);
                    byte timeZone = Wpx.U8(m_stream, null);
                    byte unused = Wpx.U8(m_stream, null);
                    if (month > 0 && day > 0 && year >= 1900)
                        listener.setDate(tagID, year, month, day, hour, minute, second, dayOfWeek, timeZone, unused);
                }
                catch (WpdFileException)
                {
                    return;
                }
            }
            else
            {
                string data = "";
                if (!m_stream.IsEnd)
                    wpChar = Wpx.U16(m_stream, null);
                for (; wpChar != 0 && !m_stream.IsEnd; wpChar = Wpx.U16(m_stream, null))
                {
                    var character = (byte)(wpChar & 0x00FF);
                    var characterSet = (byte)((wpChar >> 8) & 0x00FF);
                    int len = WpdCharMaps.ExtendedCharacterWP6ToUCS4(character,
                                                         characterSet, out var chars);
                    for (int j = 0; j < len; j++)
                        Wpx.AppendUcs4(ref data, chars[j]);
                }
                if (data.Length != 0)
                    listener.setExtendedInformation(tagID, data);
            }
            m_stream.Seek((i+groupLength), RvngSeek.Set);
        }
    }
}

