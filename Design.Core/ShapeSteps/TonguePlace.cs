using System.Globalization;
using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0315 item 7 (row B5.12, TASK-0693): the place of a refusal, in the frame of the Document. A message of E-TONGUE-NO-ROOM holds it, and a window reads
// it back to show it.
public static partial class TonguePlace
{
    internal static string Number(double value) => (Math.Round(value, 3) + 0.0).ToString("0.###", CultureInfo.InvariantCulture);

    internal static string Text(BodyPlacement frame, Vector3R point)
    {
        var (x, y, z) = Placements.Point(frame, point).ToDoubles();
        return $"at ({Number(x)}, {Number(y)}, {Number(z)})";
    }

    public static (double X, double Y, double Z)? Of(string message)
    {
        var match = Form().Match(message);
        double At(int group) => double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
        return match.Success ? (At(1), At(2), At(3)) : null;
    }

    [GeneratedRegex(@"at \((-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
