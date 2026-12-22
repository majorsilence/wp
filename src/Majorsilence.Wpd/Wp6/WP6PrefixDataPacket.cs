// Ported from libwpd (src/lib/WP6PrefixDataPacket.h, WP6PrefixDataPacket.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2007 Fridrich Strba (fridrich_strba@bluewin.ch)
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


internal abstract class WP6PrefixDataPacket
{
    internal uint m_dataSize;
    internal virtual void parse(WP6Listener _unnamed0)
    {

    }
    internal virtual WP6SubDocument getSubDocument()
    {
        return null;
    }
    internal uint getDataSize()
    {
        return m_dataSize;
    }
    internal WP6PrefixDataPacket(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {
        m_dataSize = 0;

    }
    internal static WP6PrefixDataPacket constructPrefixDataPacket(IRvngInputStream input, WpdEncryption encryption, WP6PrefixIndice prefixIndice)
    {
        try
        {
            switch (prefixIndice.getType())
            {
            case WP6_INDEX_HEADER_INITIAL_FONT:
                return new WP6DefaultInitialFontPacket(input, encryption, prefixIndice.getID(),
                                                                     prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_HYPERLINK:
                return new WP6HyperlinkPacket(input, encryption, prefixIndice.getID(),
                                                            prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_GENERAL_WORDPERFECT_TEXT:
                return new WP6GeneralTextPacket(input, encryption, prefixIndice.getID(),
                                                              prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_DESIRED_FONT_DESCRIPTOR_POOL:
                return new WP6FontDescriptorPacket(input, encryption, prefixIndice.getID(),
                                                                 prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_FILL_STYLE:
                return new WP6FillStylePacket(input, encryption, prefixIndice.getID(),
                                                            prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_EXTENDED_DOCUMENT_SUMMARY:
                return new WP6ExtendedDocumentSummaryPacket(input, encryption, prefixIndice.getID(),
                                                                          prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_OUTLINE_STYLE:
                return new WP6OutlineStylePacket(input, encryption, prefixIndice.getID(),
                                                               prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_GRAPHICS_FILENAME:
                return new WP6GraphicsFilenamePacket(input, encryption, prefixIndice.getID(), prefixIndice.getFlags(),
                                                                   prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_GRAPHICS_CACHED_FILE_DATA:
                return new WP6GraphicsCachedFileDataPacket(input, encryption, prefixIndice.getID(),
                                                                         prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_GRAPHICS_BOX_STYLE:
                return new WP6GraphicsBoxStylePacket(input, encryption, prefixIndice.getID(),
                                                                   prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_TABLE_STYLE:
                return new WP6TableStylePacket(input, encryption, prefixIndice.getID(),
                                                             prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            case WP6_INDEX_HEADER_COMMENT_ANNOTATION:
                return new WP6CommentAnnotationPacket(input, encryption, prefixIndice.getID(),
                                                                    prefixIndice.getDataOffset(), prefixIndice.getDataSize());
            default:
                break;
            }
        }
        catch (WpdFileException)
        {
        }
        return null;
    }
    internal void _read(IRvngInputStream input, WpdEncryption encryption, uint dataOffset, uint dataSize)
    {
        m_dataSize = dataSize;

        if (m_dataSize == 0)
            return;

        input.Seek(dataOffset, RvngSeek.Set);

        _readContents(input, encryption);
    }
    internal abstract void _readContents(IRvngInputStream input, WpdEncryption encryption);
}

