// Ported from libwpd (src/lib/WP1Heuristics.h, WP1Heuristics.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2003 William Lachance (wrlach@gmail.com)
// Copyright (C) 2003 Marc Maurer (uwog@uwog.net)
// Copyright (C) 2006 Fridrich Strba (fridrich.strba@bluewin.ch)
// Rewritten by hand.
// "This product is not manufactured, approved, or supported by Corel Corporation or Corel Corporation Limited."

#nullable disable
#pragma warning disable
using System.Text;
using Majorsilence.Wpd.Revenge;
using Majorsilence.Wpd.Streams;
using static Majorsilence.Wpd.Defs;
using static Majorsilence.Wpd.Cxx;

namespace Majorsilence.Wpd;

internal static class WP1Heuristics
{
    private static bool ReadEncryptionMarker(IRvngInputStream input)
        => Wpx.U8(input, null) == 0xFE && Wpx.U8(input, null) == 0xFF && Wpx.U8(input, null) == 0x61 && Wpx.U8(input, null) == 0x61;

    internal static WpdPasswordMatch verifyPassword(IRvngInputStream input, string password)
    {
        try
        {
            input.Seek(0, RvngSeek.Set);
            if (!ReadEncryptionMarker(input))
                return WpdPasswordMatch.DontKnow;
            return Wpx.U16(input, null, true) == new WpdEncryption(password, 6).GetCheckSum() ? WpdPasswordMatch.Ok : WpdPasswordMatch.None;
        }
        catch (Exception)
        {
            return WpdPasswordMatch.DontKnow;
        }
    }

    internal static WpdConfidence isWP1FileFormat(IRvngInputStream input, string password)
    {
        try
        {
            input.Seek(0, RvngSeek.Set);
            WpdEncryption encryption = null;
            if (ReadEncryptionMarker(input))
            {
                if (password != null)
                {
                    encryption = new WpdEncryption(password, 6);
                    if (Wpx.U16(input, null, true) != encryption.GetCheckSum())
                        return WpdConfidence.SupportedEncryption;
                }
                else if (Wpx.U16(input, null) != 0x0000)
                    return WpdConfidence.SupportedEncryption;
            }

            input.Seek(0, RvngSeek.Set);
            if (password != null && encryption != null)
                input.Seek(6, RvngSeek.Set);

            var invalidUTF8 = false;
            while (!input.IsEnd)
            {
                byte readVal = Wpx.U8(input, encryption);
                if (readVal < 0xC0)
                    continue;   // line breaks, ASCII and single character function codes
                if (readVal == 0xFF)
                    return WpdConfidence.None;   // never found as a function of its own

                // multi character function group
                if (!invalidUTF8 && Wpx.IsValidUtf8(input, encryption))
                    continue;
                invalidUTF8 = true;

                // check that the sizes are valid and that every group is closed at the right place
                if (WP1FileStructure.WP1_FUNCTION_GROUP_SIZE[readVal - 0xC0] == -1)
                {
                    // variable length groups repeat their length before the closing code
                    var functionLength = Wpx.U32(input, encryption, true);
                    if (functionLength == 0 || functionLength > uint.MaxValue / 2)
                        return WpdConfidence.None;

                    input.Seek(functionLength, RvngSeek.Current);
                    if (functionLength != Wpx.U32(input, encryption, true))
                        return WpdConfidence.None;

                    byte closingGate = 0;
                    if (!input.IsEnd)
                    {
                        closingGate = Wpx.U8(input, encryption);
                        if (closingGate != readVal)
                            return WpdConfidence.None;
                    }

                    if (input.IsEnd && closingGate != readVal)
                        return WpdConfidence.None;
                }
                else
                {
                    if (input.Seek(WP1FileStructure.WP1_FUNCTION_GROUP_SIZE[readVal - 0xC0] - 2, RvngSeek.Current) != 0)
                        return WpdConfidence.None;
                    if (Wpx.U8(input, encryption) != readVal)
                        return WpdConfidence.None;
                }
            }

            // Without a single function group this may well be a plain text file, which is not handled.
            if (!invalidUTF8 && encryption == null)
                return WpdConfidence.None;

            return WpdConfidence.Excellent;
        }
        catch (Exception)
        {
            return WpdConfidence.None;
        }
    }
}
