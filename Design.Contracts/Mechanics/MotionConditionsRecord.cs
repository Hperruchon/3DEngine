// The conditions of each motion of the project: how strong the weight is, how far the friction can go from the sheets, and the
// delay that a motion accepts when it has none of its own (ADR-0854, S6.1, TASK-1700).

namespace Design.Contracts.Mechanics;

/// <summary>
/// The conditions of the motions. The project holds one of them or none. With none, a motion is calculated with 9.81 m/s2 and with
/// the friction of the sheets.
/// </summary>
/// <param name="Gravity">The acceleration of the weight, in metres per second squared. The motion holds its direction.</param>
/// <param name="FrictionLow">The factor on the lowest friction, above 0 and at most 1.</param>
/// <param name="FrictionHigh">The factor on the highest friction, 1 or more.</param>
/// <param name="AcceptedDelay">The delay in seconds that a motion with no delay of its own accepts, or null.</param>
public sealed record MotionConditionsRecord(double Gravity, double FrictionLow, double FrictionHigh, double? AcceptedDelay)
    : IDesignRecord
{
    /// <summary>The identifier of the only conditions.</summary>
    public static readonly Guid Only = new("0a9f7c52-6c0e-4d0b-9a53-6f1001700075");

    Guid IDesignRecord.Id => Only;
}
