// Ported from libwpd (src/lib/WP6CharacterGroup.h, WP6CharacterGroup.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002 William Lachance (wrlach@gmail.com)
// Copyright (C) 2002 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2004 Fridrich Strba (fridrich.strba@bluewin.ch)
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


internal class WP6CharacterGroup_SetAlignmentCharacterSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal byte m_character;
    internal byte m_characterSet;
    internal WP6CharacterGroup_SetAlignmentCharacterSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_character = 0;
        m_characterSet = 0;
        ushort charWord = Wpx.U16(input, encryption);
        m_characterSet = (byte)((charWord >> 8) & 0x00FF);
        m_character = (byte)(charWord & 0x00FF);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        WpdCharMaps.ExtendedCharacterWP6ToUCS4(m_character, m_characterSet, out var chars);

        listener.setAlignmentCharacter(chars[0]);
    }
}

internal class WP6CharacterGroup_ColorSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal byte m_red;
    internal byte m_green;
    internal byte m_blue;
    internal WP6CharacterGroup_ColorSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_red = 0;
        m_green = 0;
        m_blue = 0;
        m_red = Wpx.U8(input, encryption);
        m_green = Wpx.U8(input, encryption);
        m_blue = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.characterColorChange(m_red, m_green, m_blue);
    }
}

internal class WP6CharacterGroup_CharacterShadingChangeSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal byte m_shading;
    internal WP6CharacterGroup_CharacterShadingChangeSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_shading = 0;
        m_shading = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.characterShadingChange(m_shading);
    }
}

internal class WP6CharacterGroup_FontFaceChangeSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal ushort m_oldMatchedPointSize;
    internal ushort m_hash;
    internal ushort m_matchedFontIndex;
    internal ushort m_matchedFontPointSize;
    internal WP6FontDescriptorPacket m_packet;
    internal WP6CharacterGroup_FontFaceChangeSubGroup(IRvngInputStream input, WpdEncryption encryption, ushort sizeDeletable)
    {
        m_oldMatchedPointSize = 0;
        m_hash = 0;
        m_matchedFontIndex = 0;
        m_matchedFontPointSize = 0;
        m_oldMatchedPointSize = Wpx.U16(input, encryption);
        m_hash = Wpx.U16(input, encryption);
        m_matchedFontIndex = Wpx.U16(input, encryption);
        m_matchedFontPointSize = Wpx.U16(input, encryption);


        if (sizeDeletable > 24)
        {
            m_packet = new WP6FontDescriptorPacket(input, encryption, 0, (uint)input.Tell(), sizeDeletable);


        }
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] prefixIDs)
    {
        if (prefixIDs == null)
            return;
        listener.fontChange(m_matchedFontPointSize, prefixIDs[0], m_packet != null ? m_packet.getFontName() : "");
    }
}

internal class WP6CharacterGroup_FontSizeChangeSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal ushort m_desiredFontPointSize;
    internal WP6CharacterGroup_FontSizeChangeSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_desiredFontPointSize = 0;
        m_desiredFontPointSize = Wpx.U16(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] prefixIDs)
    {
        if (prefixIDs == null)
            return;
        listener.fontChange(m_desiredFontPointSize, prefixIDs[0], "");
    }
}

internal class WP6CharacterGroup_SetDotLeaderCharactersSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal byte m_character;
    internal byte m_characterSet;
    internal byte m_numberOfSpaces;
    internal WP6CharacterGroup_SetDotLeaderCharactersSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_character = 0;
        m_characterSet = 0;
        m_numberOfSpaces = 0;
        ushort charWord = Wpx.U16(input, encryption);
        m_characterSet = (byte)((charWord >> 8) & 0x00FF);
        m_character = (byte)(charWord & 0x00FF);
        m_numberOfSpaces = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        WpdCharMaps.ExtendedCharacterWP6ToUCS4(m_character, m_characterSet, out var chars);

        listener.setLeaderCharacter(chars[0], m_numberOfSpaces);
    }
}

internal class WP6CharacterGroup_ParagraphNumberOnSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal ushort m_outlineHash;
    internal byte m_level;
    internal byte m_flag;
    internal WP6CharacterGroup_ParagraphNumberOnSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_outlineHash = 0;
        m_level = 0;
        m_flag = 0;
        m_outlineHash = Wpx.U16(input, encryption);
        m_level = Wpx.U8(input, encryption);
        if (m_level > WP6_NUM_LIST_LEVELS)
            m_level = WP6_NUM_LIST_LEVELS - 1;
        m_flag = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.paragraphNumberOn(m_outlineHash, m_level, m_flag);
    }
}

internal class WP6CharacterGroup_TableDefinitionOnSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal byte m_flags;
    internal byte m_position;
    internal ushort m_leftOffset;
    internal WP6CharacterGroup_TableDefinitionOnSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_flags = 0;
        m_position = 0;
        m_leftOffset = 0;
        m_flags = Wpx.U8(input, encryption);
        m_position = Wpx.U8(input, encryption);
        m_leftOffset = Wpx.U16(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.defineTable(m_position, m_leftOffset);
    }
}

internal class WP6CharacterGroup_TableDefinitionOffSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal WP6CharacterGroup_TableDefinitionOffSubGroup(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.startTable();
    }
}

internal class WP6CharacterGroup_TableColumnSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal byte m_flags;
    internal ushort m_width;
    internal ushort m_leftGutter;
    internal ushort m_rightGutter;
    internal uint m_attributes;
    internal byte m_alignment;
    internal ushort m_absPosFromRight;
    internal ushort m_numberType;
    internal byte m_currencyIndex;
    internal WP6CharacterGroup_TableColumnSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_flags = 0;
        m_width = 0;
        m_leftGutter = 0;
        m_rightGutter = 0;
        m_attributes = 0;
        m_alignment = 0;
        m_absPosFromRight = 0;
        m_numberType = 0;
        m_currencyIndex = 0;
        m_flags = Wpx.U8(input, encryption);
        m_width = Wpx.U16(input, encryption);

        m_leftGutter = Wpx.U16(input, encryption);
        m_rightGutter = Wpx.U16(input, encryption);
        m_attributes = (Wpx.U32(input, encryption) & 0x0003FFFF);
        m_alignment = ((byte)(Wpx.U8(input, encryption) & 0x07));
        m_absPosFromRight = Wpx.U16(input, encryption);
        m_numberType = Wpx.U16(input, encryption);
        m_currencyIndex = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.addTableColumnDefinition(m_width, m_leftGutter, m_rightGutter, m_attributes, m_alignment);
    }
}

internal class WP6CharacterGroup_CommentSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal WP6CharacterGroup_CommentSubGroup(IRvngInputStream _unnamed0, WpdEncryption _unnamed1)
    {

    }
    internal override void parse(WP6Listener listener, byte numPrefixIDs, ushort[] prefixIDs)
    {
        ushort textPID = 0;
        for (byte i=0; i<numPrefixIDs; i++)
        {
            if (listener.getPrefixDataPacket(prefixIDs[i]) is WP6CommentAnnotationPacket caPacket)
            {
                textPID = caPacket.getTextPID();
                break;
            }
        }
        if (textPID != 0)
            listener.commentAnnotation(textPID);
    }
}

internal class WP6CharacterGroup : WP6VariableLengthGroup
{
    internal WP6VariableLengthGroup_SubGroup m_subGroupData;
    internal WP6CharacterGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP6_CHARACTER_GROUP_FONT_FACE_CHANGE:
            m_subGroupData = new WP6CharacterGroup_FontFaceChangeSubGroup(input, encryption, getSizeDeletable());
            break;
        case WP6_CHARACTER_GROUP_FONT_SIZE_CHANGE:
            m_subGroupData = new WP6CharacterGroup_FontSizeChangeSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_SET_ALIGNMENT_CHARACTER:
            m_subGroupData = new WP6CharacterGroup_SetAlignmentCharacterSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_COLOR:
            m_subGroupData = new WP6CharacterGroup_ColorSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_CHARACTER_SHADING_CHANGE:
            m_subGroupData = new WP6CharacterGroup_CharacterShadingChangeSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_SET_DOT_LEADER_CHARACTERS:
            m_subGroupData = new WP6CharacterGroup_SetDotLeaderCharactersSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_PARAGRAPH_NUMBER_ON:
            m_subGroupData = new WP6CharacterGroup_ParagraphNumberOnSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_TABLE_DEFINITION_ON:
            m_subGroupData = new WP6CharacterGroup_TableDefinitionOnSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_TABLE_DEFINITION_OFF:
            m_subGroupData = new WP6CharacterGroup_TableDefinitionOffSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_TABLE_COLUMN:
            m_subGroupData = new WP6CharacterGroup_TableColumnSubGroup(input, encryption);
            break;
        case WP6_CHARACTER_GROUP_COMMENT:
            m_subGroupData = new WP6CharacterGroup_CommentSubGroup(input, encryption);
            break;
        default:
            break;
        }
    }
    internal override void parse(WP6Listener listener)
    {
        switch (getSubGroup())
        {
        case WP6_CHARACTER_GROUP_FONT_FACE_CHANGE:
        case WP6_CHARACTER_GROUP_FONT_SIZE_CHANGE:
        case WP6_CHARACTER_GROUP_SET_ALIGNMENT_CHARACTER:
        case WP6_CHARACTER_GROUP_COLOR:
        case WP6_CHARACTER_GROUP_CHARACTER_SHADING_CHANGE:
        case WP6_CHARACTER_GROUP_SET_DOT_LEADER_CHARACTERS:
        case WP6_CHARACTER_GROUP_PARAGRAPH_NUMBER_ON:
        case WP6_CHARACTER_GROUP_COMMENT:
            m_subGroupData.parse(listener, getNumPrefixIDs(), getPrefixIDs());
            break;
        case WP6_CHARACTER_GROUP_PARAGRAPH_NUMBER_OFF:
            listener.paragraphNumberOff();
            break;
        case WP6_CHARACTER_GROUP_TABLE_DEFINITION_ON:

            m_subGroupData.parse(listener, getNumPrefixIDs(), getPrefixIDs());
            break;
        case WP6_CHARACTER_GROUP_TABLE_DEFINITION_OFF:

            m_subGroupData.parse(listener, getNumPrefixIDs(), getPrefixIDs());
            break;
        case WP6_CHARACTER_GROUP_TABLE_COLUMN:

            m_subGroupData.parse(listener, getNumPrefixIDs(), getPrefixIDs());
            break;
        default:
            break;
        }
    }
}

