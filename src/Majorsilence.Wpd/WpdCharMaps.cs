// Ported from libwpd (src/lib/libwpd_internal.cpp), https://sourceforge.net/p/libwpd/code
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2002-2006 William Lachance, Marc Maurer, Fridrich Strba and other libwpd contributors.

namespace Majorsilence.Wpd;

internal static partial class WpdCharMaps
{
    private static readonly uint[] Space = [32];

    private static int FindSimple(int character, out uint[] chars, uint[] map)
    {
        if (character >= 0 && character < map.Length && map[character] != 0)
        {
            chars = [map[character]];
            return 1;
        }

        chars = Space;
        return 0;
    }

    private static int FindComplex(int character, out uint[] chars, Dictionary<int, uint[]> map)
    {
        if (map.TryGetValue(character, out var found) && found.Length > 0 && found[0] != 0)
        {
            chars = found;
            return found.Length;
        }

        chars = Space;
        return 0;
    }

    private static int Ascii(byte character, out uint[] chars)
    {
        chars = character is >= 0x20 and < 0x7F ? [AsciiMap[character - 0x20]] : [AsciiMap[0]];
        return 1;
    }

    /// <summary>Maps a WP6 extended character (<c>extendedCharacterWP6ToUCS4</c>).</summary>
    public static int ExtendedCharacterWP6ToUCS4(byte character, byte characterSet, out uint[] chars)
    {
        int r;
        if (characterSet == 0) return Ascii(character, out chars);
        switch (characterSet)
        {
            case 1:
                if ((r = FindSimple(character, out chars, MultinationalWP6)) != 0) return r;
                if ((r = FindComplex(character, out chars, MultinationalWP6Complex)) != 0) return r;
                break;
            case 2: if ((r = FindSimple(character, out chars, PhoneticWP6)) != 0) return r; break;
            case 3: if ((r = FindSimple(character, out chars, BoxdrawingWP6)) != 0) return r; break;
            case 4: if ((r = FindSimple(character, out chars, TypographicWP6)) != 0) return r; break;
            case 5: if ((r = FindSimple(character, out chars, IconicWP6)) != 0) return r; break;
            case 6: if ((r = FindSimple(character, out chars, MathWP6)) != 0) return r; break;
            case 7: if ((r = FindSimple(character, out chars, MathextWP6)) != 0) return r; break;
            case 8: if ((r = FindSimple(character, out chars, GreekWP6)) != 0) return r; break;
            case 9: if ((r = FindSimple(character, out chars, HebrewWP6)) != 0) return r; break;
            case 10: if ((r = FindSimple(character, out chars, CyrillicWP6)) != 0) return r; break;
            case 11: if ((r = FindSimple(character, out chars, JapaneseWP6)) != 0) return r; break;
            case 13: if ((r = FindSimple(character, out chars, ArabicWP6)) != 0) return r; break;
            case 14: if ((r = FindSimple(character, out chars, ArabicScriptWP6)) != 0) return r; break;
            case 12:
                if (TibetanMap1[character] is { } tibetan)
                {
                    chars = tibetan;
                    return tibetan.Length;
                }

                break;
        }

        chars = Space;
        return 1;
    }

    /// <summary>Maps a WP5 extended character (<c>extendedCharacterWP5ToUCS4</c>).</summary>
    public static int ExtendedCharacterWP5ToUCS4(byte character, byte characterSet, out uint[] chars)
    {
        int r;
        if (characterSet == 0) return Ascii(character, out chars);
        switch (characterSet)
        {
            case 1:
                if ((r = FindSimple(character, out chars, MultinationalWP6)) != 0) return r;
                if ((r = FindComplex(character, out chars, MultinationalWP6Complex)) != 0) return r;
                break;
            case 2: if ((r = FindSimple(character, out chars, International2WP5)) != 0) return r; break;
            case 3: if ((r = FindSimple(character, out chars, BoxdrawingWP6)) != 0) return r; break;
            case 4: if ((r = FindSimple(character, out chars, TypographicWP6)) != 0) return r; break;
            case 5: if ((r = FindSimple(character, out chars, IconicWP5)) != 0) return r; break;
            case 6: if ((r = FindSimple(character, out chars, MathWP6)) != 0) return r; break;
            case 7: if ((r = FindSimple(character, out chars, MathextWP6)) != 0) return r; break;
            case 8: if ((r = FindSimple(character, out chars, GreekWP5)) != 0) return r; break;
            case 9: if ((r = FindSimple(character, out chars, HebrewWP5)) != 0) return r; break;
            case 10:
                if ((r = FindSimple(character, out chars, CyrillicWP5)) != 0) return r;
                if ((r = FindComplex(character, out chars, CyrillicWP5Complex)) != 0) return r;
                break;
            case 11: if ((r = FindSimple(character, out chars, JapaneseWP5)) != 0) return r; break;
            case 13:
                if ((r = FindSimple(character, out chars, ArabicWP5)) != 0) return r;
                if ((r = FindComplex(character, out chars, ArabicWP5Complex)) != 0) return r;
                break;
            case 14: if ((r = FindSimple(character, out chars, ArabicScriptWP5)) != 0) return r; break;
        }

        chars = Space;
        return 1;
    }

    /// <summary>Maps a WP4.2 extended character (<c>extendedCharacterWP42ToUCS4</c>).</summary>
    public static int ExtendedCharacterWP42ToUCS4(byte character, out uint[] chars)
    {
        var r = FindSimple(character, out chars, ExtendedCharactersWP42);
        if (r != 0) return r;
        chars = Space;
        return 1;
    }

    /// <summary>Maps a Macintosh WorldScript character (<c>appleWorldScriptToUCS4</c>).</summary>
    public static int AppleWorldScriptToUCS4(ushort character, out uint[] chars)
    {
        chars = Space;
        if (character < 0x8140 || character >= 0xFDFF) return 1;
        var r = FindSimple(character - 0x8140, out chars, WorldScriptSimple);
        if (r != 0) return r;
        r = FindComplex(character, out chars, WorldScriptComplex);
        if (r != 0) return r;
        chars = Space;
        return 1;
    }

    /// <summary>The Mac Roman map used by the Macintosh formats (<c>macRomanCharacterMap</c>).</summary>
    public static uint MacRoman(int index) => MacRomanCharacterMap[index];
}
