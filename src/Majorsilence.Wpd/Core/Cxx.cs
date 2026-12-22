// C library helpers the libwpd sources call by their C names, so the ported code reads like the original.

namespace Majorsilence.Wpd;

internal static class Cxx
{
    public static double fabs(double x) => Math.Abs(x);

    public static double floor(double x) => Math.Floor(x);

    public static double ceil(double x) => Math.Ceiling(x);

    public static double pow(double x, double y) => Math.Pow(x, y);

    public static double sqrt(double x) => Math.Sqrt(x);

    public static double rint(double x) => Math.Round(x, MidpointRounding.ToEven);

    public static double round(double x) => Math.Round(x, MidpointRounding.AwayFromZero);

    /// <summary>The subset of C's printf formatting that <c>RVNGString::sprintf</c> is used with in libwpd.</summary>
    public static string sprintf(string format, params object[] args)
    {
        var s = new System.Text.StringBuilder();
        var next = 0;
        for (var i = 0; i < format.Length; i++)
        {
            if (format[i] != '%') { s.Append(format[i]); continue; }
            if (++i >= format.Length) break;
            if (format[i] == '%') { s.Append('%'); continue; }
            var zero = false;
            var width = 0;
            var precision = -1;
            while (i < format.Length && format[i] is >= '0' and <= '9')
            {
                if (width == 0 && format[i] == '0') zero = true;
                width = width * 10 + (format[i++] - '0');
            }

            if (i < format.Length && format[i] == '.')
            {
                precision = 0;
                for (i++; i < format.Length && format[i] is >= '0' and <= '9'; i++) precision = precision * 10 + (format[i] - '0');
            }

            while (i < format.Length && format[i] is 'l' or 'h' or 'z') i++;
            var arg = args[next++];
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            var text = format[i] switch
            {
                'd' or 'i' or 'u' => Convert.ToInt64(arg, culture).ToString("D" + Math.Max(precision, 1), culture),
                'x' => Convert.ToInt64(arg, culture).ToString("x" + Math.Max(precision, 1), culture),
                'X' => Convert.ToInt64(arg, culture).ToString("X" + Math.Max(precision, 1), culture),
                'f' => Convert.ToDouble(arg, culture).ToString("F" + (precision < 0 ? 6 : precision), culture),
                'c' => ((char)(Convert.ToInt64(arg, culture) & 0xFF)).ToString(),
                's' => Convert.ToString(arg, culture) ?? "",
                _ => throw new FormatException("unsupported printf conversion in " + format),
            };
            s.Append(width > text.Length ? text.PadLeft(width, zero ? '0' : ' ') : text);
        }

        return s.ToString();
    }
}
