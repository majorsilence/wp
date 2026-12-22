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
}
