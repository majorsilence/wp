// Ported from librevenge (src/lib/RVNGBinaryData.cpp, RVNGPropertyList.cpp (string guessing)), https://sourceforge.net/p/libwpd/librevenge
// Original licence: MPL 2.0 / LGPLv2.1+. This port is used under the LGPL 2.1 or later option; see NOTICE.
// Copyright (C) 2004 William Lachance, 2005 Net Integration Technologies, and other librevenge contributors.

using System.Globalization;

namespace Majorsilence.Wpd.Revenge;

/// <summary>
/// The string-to-value guessing <c>RVNGPropertyList::insert(name, RVNGString)</c> does with boost::spirit. Hand-written
/// here; it accepts what the grammar accepts: surrounding whitespace, an optional sign, and the units
/// <c>pt in * % cm mm</c>, with the whole string consumed.
/// </summary>
internal static class RvngTextParse
{
    public static bool TryInt(string s, out int value)
    {
        value = 0;
        var t = s.Trim(' ', '\t', '\r', '\n', '\f', '\v');
        if (t.Length == 0) return false;
        var i = 0;
        if (t[0] is '+' or '-') i = 1;
        if (i >= t.Length) return false;
        for (var j = i; j < t.Length; j++)
            if (t[j] is < '0' or > '9') return false;
        return int.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryBool(string s, out bool value)
    {
        value = false;
        var t = s.Trim(' ', '\t', '\r', '\n', '\f', '\v');
        if (t.Equals("true", StringComparison.OrdinalIgnoreCase)) { value = true; return true; }
        return t.Equals("false", StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryDouble(string s, out double value, out RvngUnit unit)
    {
        value = 0;
        unit = RvngUnit.Generic;
        if (s.Length == 0) return false;

        // Upstream refuses numbers whose digits plus exponent pass 308: they are text.
        var digits = 0;
        var exponent = 0;
        for (var c = 0; c < s.Length; c++)
        {
            var ch = s[c];
            if (ch is >= '0' and <= '9') digits++;
            else if (ch is 'e' or 'E')
            {
                var e = c + 1;
                if (e < s.Length && s[e] is '+' or '-') e++;
                for (; e < s.Length && s[e] is >= '0' and <= '9'; e++)
                {
                    exponent = exponent * 10 + (s[e] - '0');
                    if (exponent > 309) return false;
                }

                break;
            }

            if (digits > 309) return false;
        }

        if (digits + exponent > 308) return false;

        var pos = 0;
        while (pos < s.Length && IsSpace(s[pos])) pos++;
        var start = pos;
        if (pos < s.Length && s[pos] is '+' or '-') pos++;
        var intDigits = 0;
        while (pos < s.Length && s[pos] is >= '0' and <= '9') { pos++; intDigits++; }
        var fracDigits = 0;
        if (pos < s.Length && s[pos] == '.')
        {
            pos++;
            while (pos < s.Length && s[pos] is >= '0' and <= '9') { pos++; fracDigits++; }
        }

        if (intDigits + fracDigits == 0) return false;
        if (pos < s.Length && s[pos] is 'e' or 'E')
        {
            var e = pos + 1;
            if (e < s.Length && s[e] is '+' or '-') e++;
            var expDigits = 0;
            while (e < s.Length && s[e] is >= '0' and <= '9') { e++; expDigits++; }
            if (expDigits > 0) pos = e;
        }

        if (!double.TryParse(s.AsSpan(start, pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            return false;

        while (pos < s.Length && IsSpace(s[pos])) pos++;
        var rest = s.AsSpan(pos).TrimEnd(" \t\r\n\f\v");
        double ratio = 1;
        if (rest.Length == 0) unit = RvngUnit.Generic;
        else if (rest.SequenceEqual("pt")) unit = RvngUnit.Point;
        else if (rest.SequenceEqual("in")) unit = RvngUnit.Inch;
        else if (rest.SequenceEqual("*")) unit = RvngUnit.Twip;
        else if (rest.SequenceEqual("%")) { unit = RvngUnit.Percent; ratio = 100.0; }
        else if (rest.SequenceEqual("cm")) { unit = RvngUnit.Inch; ratio = 2.54; }
        else if (rest.SequenceEqual("mm")) { unit = RvngUnit.Inch; ratio = 25.4; }
        else return false;

        value = number / ratio;
        return true;
    }

    private static bool IsSpace(char c) => c is ' ' or '\t' or '\r' or '\n' or '\f' or '\v';
}
