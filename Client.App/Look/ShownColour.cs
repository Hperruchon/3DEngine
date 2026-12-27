using System.Globalization;
using System.Numerics;

namespace Client.App.Look;

// Row B18.2, case COL-6: the picture keeps the colours of its signs. A part whose colour is near a sign draws darker; the
// project keeps the chosen colour. Only the picture reads this result, so the cube roots of OKLab are permitted.
internal static class ShownColour
{
    internal const double Smallest = 0.10;
    private const double Step = 0.01;
    private const int MostSteps = 100;

    // The selection, a proposal, good and refused.
    private static readonly (double L, double A, double B)[] Signs = [.. new[] { 0x30eaff, 0xffa040, 0x7fe3a1, 0xff8d84 }.Select(Lab)];

    // The four numbers of a fill, of a colour #rrggbb.
    public static Vector4 Fill(string colour)
    {
        var (shown, _) = Of(int.Parse(colour.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        return new Vector4(shown >> 16, (shown >> 8) & 0xFF, shown & 0xFF, 255) / 255f;
    }

    // The first colour, from the chosen one to a darker one, that is not near a sign. The distance is of the rounded colour.
    public static (int Colour, int Steps) Of(int chosen)
    {
        var (l, a, b) = Lab(chosen);
        var (shown, steps) = (chosen, 0);
        while (Distance(shown) < Smallest && steps < MostSteps)
            shown = Rgb(l - ++steps * Step, a, b);
        return (shown, steps);
    }

    internal static double Distance(int colour)
    {
        var (l, a, b) = Lab(colour);
        return Signs.Min(sign => Math.Sqrt((l - sign.L) * (l - sign.L) + (a - sign.A) * (a - sign.A) + (b - sign.B) * (b - sign.B)));
    }

    internal static (double L, double A, double B) Lab(int colour)
    {
        static double Linear(int channel) => channel / 255.0 is var c && c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return Lab(Linear(colour >> 16), Linear((colour >> 8) & 0xFF), Linear(colour & 0xFF));
    }

    internal static (double L, double A, double B) Lab(double r, double g, double b)
    {
        var l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        var m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        var s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private static int Rgb(double lightness, double a, double b)
    {
        static double Cube(double x) => x * x * x;
        static int Channel(double linear)
        {
            var c = Math.Clamp(linear, 0, 1);
            return (int)Math.Round(255 * (c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055));
        }

        var l = Cube(lightness + 0.3963377774 * a + 0.2158037573 * b);
        var m = Cube(lightness - 0.1055613458 * a - 0.0638541728 * b);
        var s = Cube(lightness - 0.0894841775 * a - 1.2914855480 * b);
        return Channel(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s) << 16
            | Channel(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s) << 8
            | Channel(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s);
    }
}
