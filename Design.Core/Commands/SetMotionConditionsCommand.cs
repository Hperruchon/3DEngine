using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>ADR-0854 item 1: this command gives the conditions of each motion of the project, or changes them.</summary>
public sealed record SetMotionConditionsCommand : Command
{
    public override string Name => "SetMotionConditions";
    public override int SchemaVersion => 1;
    public required double Gravity { get; init; }
    public required double FrictionLow { get; init; }
    public required double FrictionHigh { get; init; }
    public double? AcceptedDelay { get; init; }
}
