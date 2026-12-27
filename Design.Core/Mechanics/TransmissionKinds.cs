using System.Globalization;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Mechanics.Motors;

namespace Design.Core.Mechanics;

// Row S3.7 (TASK-1682; pieces-reliees.md 3.9, screens.md 2.2): the five kinds of « Transmission », from the two sizes that a person reads on the parts to the
// numbers of the record. All five give the one formula: value of the joint = ratio x turn of the motor + a start. The sheet of the transmission has the kind.
//
// The sizes: screw, the lead in mm. Rack, the diameter of the pinion in mm. Worm, the threads, then the teeth of the wheel. Gear, the teeth of the motor, then
// those of the driven wheel. Belt, the diameter of the pulley of the motor, then the driven one, in mm. A screw and a rack have one size.
public static class TransmissionKinds
{
    public const string Screw = "screw", Rack = "rack", Worm = "worm", Gear = "gear", Belt = "belt";

    // The numbers of the record, as decimal texts: a top and a bottom for a pivot, and a lead for a slider.
    public sealed record Numbers(string? Top, string? Bottom, string? Lead);

    // The kinds for a joint: a slider needs a kind that pushes, and a pivot one that turns.
    public static IReadOnlyList<string> For(string joint) => JointKinds.Of<IReadOnlyList<string>>(joint, @fixed: [], pivot: [Gear, Worm, Belt], slider: [Screw, Rack], planar: []);

    private static bool HasTwoSizes(string kind) => kind is Worm or Gear or Belt;

    // Null for a size that no part has. Opposite turns the sense over, for a rack or a wheel on the other side.
    public static Numbers? Of(string kind, double first, double second, bool opposite)
    {
        if (!(first > 0 && double.IsFinite(first)) || (HasTwoSizes(kind) && !(second > 0 && double.IsFinite(second))) || (kind is Worm or Gear && !(IsCount(first) && IsCount(second))))
            return null;
        // A screw, a worm and a gear turn the sense over, as Transmission says.
        var sign = opposite == (Make(kind, first, second).Ratio < 0) ? 1 : -1;
        var numbers = HasTwoSizes(kind) ? new Numbers(Text(sign * first), Text(second), null) : new Numbers(null, null, Text(sign * (kind == Rack ? Math.PI * first : first)));
        return (numbers.Top ?? numbers.Lead) is "0" or "-0" || numbers.Bottom == "0" ? null : numbers;
    }

    // The sizes back from the record, and true for the opposite sense. Null for a record of another client that has no such sizes, as a gear with no whole teeth.
    public static (double First, double Second, bool Opposite)? Sizes(string kind, TransmissionRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if ((record.Lead is null) != HasTwoSizes(kind) || (!HasTwoSizes(kind) && kind is not (Screw or Rack)))
            return null;
        var number = Read(record.RatioTop ?? record.Lead!);
        var first = Math.Abs(number);
        if (kind == Rack)
            first = Math.Round(first / Math.PI, 6, MidpointRounding.AwayFromZero);
        var second = record.RatioBottom is { } bottom ? Read(bottom) : 0;
        return kind is Worm or Gear && !(IsCount(first) && IsCount(second)) ? null : (first, second, (number < 0) != (Make(kind, 1, 1).Ratio < 0));
    }

    // What one turn of the motor gives at the joint: mm for a slider, and degrees for a pivot.
    public static double PerTurn(string kind, double first, double second, bool opposite)
        => Make(kind, first, second).Ratio * (opposite ? -1 : 1) * (HasTwoSizes(kind) ? 360 : 2 * Math.PI * 1000);

    private static Transmission Make(string kind, double first, double second) => kind switch
    {
        Screw => Transmission.Screw(first / 1000, 1, 1),
        Rack => Transmission.Rack(first / 1000),
        Worm => Transmission.Worm((int)first, (int)second, 1, 1),
        Gear => Transmission.Gear((int)first, (int)second),
        Belt => Transmission.Belt(first, second),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static bool IsCount(double number) => number is >= 1 and <= 100_000 && number == Math.Floor(number);

    private static string Text(double number) => number.ToString("0.#########", CultureInfo.InvariantCulture);

    private static double Read(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
