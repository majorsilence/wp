// Ported from libwpd (src/lib/WP6ParagraphGroup.h, WP6ParagraphGroup.cpp), https://sourceforge.net/p/libwpd/code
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


internal class WP6ParagraphGroup_LineSpacingSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal double m_lineSpacing;
    internal WP6ParagraphGroup_LineSpacingSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_lineSpacing = 0;
        uint lineSpacing = Wpx.U32(input, encryption);
        var lineSpacingIntegerPart = (short)((lineSpacing & 0xFFFF0000) >> 16);
        double lineSpacingFractionalPart = (double)(lineSpacing & 0xFFFF)/(double)0xFFFF;

        m_lineSpacing = lineSpacingIntegerPart + lineSpacingFractionalPart;
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.lineSpacingChange(m_lineSpacing);
    }
}

internal class WP6ParagraphGroup_JustificationModeSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal byte m_justification;
    internal WP6ParagraphGroup_JustificationModeSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_justification = 0;
        m_justification = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.justificationChange(m_justification);
    }
}

internal class WP6ParagraphGroup_SpacingAfterParagraphSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal double m_spacingAfterParagraphAbsolute;
    internal double m_spacingAfterParagraphRelative;
    internal ushort m_sizeNonDeletable;
    internal WP6ParagraphGroup_SpacingAfterParagraphSubGroup(IRvngInputStream input, WpdEncryption encryption, ushort sizeNonDeletable)
    {
        m_spacingAfterParagraphAbsolute = 0.0;
        m_spacingAfterParagraphRelative = 1.0;
        m_sizeNonDeletable = sizeNonDeletable;
        uint spacingAfterRelative = Wpx.U32(input, encryption);
        var spacingAfterIntegerPart = (short)((spacingAfterRelative & 0xFFFF0000) >> 16);
        double spacingAfterFractionalPart = (double)(spacingAfterRelative & 0xFFFF)/(double)0xFFFF;

        m_spacingAfterParagraphRelative = spacingAfterIntegerPart + spacingAfterFractionalPart;
        if (m_sizeNonDeletable == (ushort)0x06)
        {
            ushort spacingAfterAbsolute = Wpx.U16(input, encryption);
            m_spacingAfterParagraphAbsolute = (double)(spacingAfterAbsolute) / WPX_NUM_WPUS_PER_INCH;

        }
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.spacingAfterParagraphChange(m_spacingAfterParagraphRelative, m_spacingAfterParagraphAbsolute);
    }
}

internal class WP6ParagraphGroup_TabSetSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal bool m_isRelative;
    internal double m_tabAdjustValue;
    internal List<bool> m_usePreWP9LeaderMethods = new();
    internal List<WpxTabStop> m_tabStops = new();
    internal WP6ParagraphGroup_TabSetSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_isRelative = false;
        m_tabAdjustValue = 0.0;
        byte definition = Wpx.U8(input, encryption);
        ushort tabAdjustValue = Wpx.U16(input, encryption);
        if (definition == 0)
        {
            m_isRelative = false;
            m_tabAdjustValue = 0.0;
        }
        else
        {
            m_isRelative = true;
            m_tabAdjustValue = (double)(tabAdjustValue)/WPX_NUM_WPUS_PER_INCH;
        }
        byte repetitionCount = 0;
        WpxTabStop tabStop = new();
        byte numTabStops = Wpx.U8(input, encryption);
        bool usePreWP9LeaderMethod = false;
        byte tabType = 0;

        for (int i = 0; i < numTabStops; i++)
        {
            tabType = Wpx.U8(input, encryption);
            if ((tabType & 0x80) != 0)
            {
                repetitionCount = ((byte)(tabType & 0x7F));
            }
            else
            {
                switch (tabType & 0x0F)
                {
                case 0x00:
                    tabStop.m_alignment = WpxTabAlignment.Left;
                    break;
                case 0x01:
                    tabStop.m_alignment = WpxTabAlignment.Center;
                    break;
                case 0x02:
                    tabStop.m_alignment = WpxTabAlignment.Right;
                    break;
                case 0x03:
                    tabStop.m_alignment = WpxTabAlignment.Decimal;
                    break;
                case 0x04:
                    tabStop.m_alignment = WpxTabAlignment.Bar;
                    break;
                default:
                    tabStop.m_alignment = WpxTabAlignment.Left;
                    break;
                }
                tabStop.m_leaderNumSpaces = 0;
                if ((tabType & 0x10) == 0)
                {
                    tabStop.m_leaderCharacter = '\0';
                    usePreWP9LeaderMethod = false;
                }
                else
                {
                    switch ((tabType & 0x60) >> 5)
                    {
                    case 0:
                        tabStop.m_leaderCharacter = '.';
                        tabStop.m_leaderNumSpaces = 0;
                        usePreWP9LeaderMethod = true;
                        break;
                    case 1:
                        tabStop.m_leaderCharacter = '.';
                        tabStop.m_leaderNumSpaces = 0;
                        usePreWP9LeaderMethod = false;
                        break;
                    case 2:
                        tabStop.m_leaderCharacter = '-';
                        tabStop.m_leaderNumSpaces = 0;
                        usePreWP9LeaderMethod = false;
                        break;
                    case 3:
                        tabStop.m_leaderCharacter = '_';
                        tabStop.m_leaderNumSpaces = 0;
                        usePreWP9LeaderMethod = false;
                        break;
                    default:
                        break;
                    }
                }
            }
            ushort tabPosition = Wpx.U16(input, encryption);
            if (repetitionCount == 0)
            {
                if (tabPosition != 0xFFFF)
                {
                    tabStop.m_position = (double)(tabPosition)/WPX_NUM_WPUS_PER_INCH - m_tabAdjustValue;
                    m_tabStops.Add(tabStop);
                    m_usePreWP9LeaderMethods.Add(usePreWP9LeaderMethod);
                }
            }
            else
            {
                for (int k=0; k<repetitionCount; k++)
                {
                    tabStop.m_position += (double)(tabPosition)/WPX_NUM_WPUS_PER_INCH;
                    m_tabStops.Add(tabStop);
                    m_usePreWP9LeaderMethods.Add(usePreWP9LeaderMethod);
                }
                repetitionCount = 0;
            }
        }
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {

        listener.defineTabStops(m_isRelative, m_tabStops, m_usePreWP9LeaderMethods);
    }
}

internal class WP6ParagraphGroup_IndentFirstLineSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal short m_firstLineOffset;
    internal WP6ParagraphGroup_IndentFirstLineSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_firstLineOffset = 0;
        m_firstLineOffset = (short)Wpx.U16(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.indentFirstLineChange(m_firstLineOffset);
    }
}

internal class WP6ParagraphGroup_LeftMarginAdjustmentSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal short m_leftMargin;
    internal WP6ParagraphGroup_LeftMarginAdjustmentSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_leftMargin = 0;
        m_leftMargin = (short)Wpx.U16(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.paragraphMarginChange(WPX_LEFT, m_leftMargin);
    }
}

internal class WP6ParagraphGroup_RightMarginAdjustmentSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal short m_rightMargin;
    internal WP6ParagraphGroup_RightMarginAdjustmentSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_rightMargin = 0;
        m_rightMargin = (short)Wpx.U16(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.paragraphMarginChange(WPX_RIGHT, m_rightMargin);
    }
}

internal class WP6ParagraphGroup_OutlineDefineSubGroup : WP6VariableLengthGroup_SubGroup
{
    internal ushort m_outlineHash;
    internal byte[] m_numberingMethods = new byte[WP6_NUM_LIST_LEVELS];
    internal byte m_tabBehaviourFlag;
    internal WP6ParagraphGroup_OutlineDefineSubGroup(IRvngInputStream input, WpdEncryption encryption)
    {
        m_outlineHash = 0;
        m_tabBehaviourFlag = 0;
        m_outlineHash = Wpx.U16(input, encryption);
        for (var numberingMethodIndex = 0; numberingMethodIndex < m_numberingMethods.Length; numberingMethodIndex++)
            m_numberingMethods[numberingMethodIndex] = Wpx.U8(input, encryption);
        m_tabBehaviourFlag = Wpx.U8(input, encryption);
    }
    internal override void parse(WP6Listener listener, byte _unnamed1, ushort[] _unnamed2)
    {
        listener.updateOutlineDefinition(m_outlineHash, m_numberingMethods, m_tabBehaviourFlag);
    }
}

internal class WP6ParagraphGroup : WP6VariableLengthGroup
{
    internal WP6VariableLengthGroup_SubGroup m_subGroupData;
    internal WP6ParagraphGroup(IRvngInputStream input, WpdEncryption encryption) : base()
    {
        _read(input, encryption);
    }
    internal override void _readContents(IRvngInputStream input, WpdEncryption encryption)
    {
        switch (getSubGroup())
        {
        case WP6_PARAGRAPH_GROUP_LINE_SPACING:
            m_subGroupData = new WP6ParagraphGroup_LineSpacingSubGroup(input, encryption);
            break;
        case WP6_PARAGRAPH_GROUP_TAB_SET:
            m_subGroupData = new WP6ParagraphGroup_TabSetSubGroup(input, encryption);
            break;
        case WP6_PARAGRAPH_GROUP_JUSTIFICATION:
            m_subGroupData = new WP6ParagraphGroup_JustificationModeSubGroup(input, encryption);
            break;
        case WP6_PARAGRAPH_GROUP_SPACING_AFTER_PARAGRAPH:
            m_subGroupData = new WP6ParagraphGroup_SpacingAfterParagraphSubGroup(input, encryption, getSizeNonDeletable());
            break;
        case WP6_PARAGRAPH_GROUP_INDENT_FIRST_LINE_OF_PARAGRAPH:
            m_subGroupData = new WP6ParagraphGroup_IndentFirstLineSubGroup(input, encryption);
            break;
        case WP6_PARAGRAPH_GROUP_LEFT_MARGIN_ADJUSTMENT:
            m_subGroupData = new WP6ParagraphGroup_LeftMarginAdjustmentSubGroup(input, encryption);
            break;
        case WP6_PARAGRAPH_GROUP_RIGHT_MARGIN_ADJUSTMENT:
            m_subGroupData = new WP6ParagraphGroup_RightMarginAdjustmentSubGroup(input, encryption);
            break;
        case WP6_PARAGRAPH_GROUP_OUTLINE_DEFINE:
            m_subGroupData = new WP6ParagraphGroup_OutlineDefineSubGroup(input, encryption);
            break;
        default:
            break;
        }
    }
    internal override void parse(WP6Listener listener)
    {
        if (m_subGroupData != null)
            m_subGroupData.parse(listener, getNumPrefixIDs(), getPrefixIDs());
    }
}

