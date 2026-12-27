using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0616 item 6 (row B5.2, TASK-1225): the new values of a CutForLid in effect. CutId is the identifier of the CutForLid, which is also the handle
// of its body. The other fields have the meaning of the fields of CutForLid, and they are the whole new cut: an absent field has its value of
// CutForLid, and not the value before the change. The box and each lid of the cut follow.
public sealed record SetLidCommand : Command
{
    public override string Name => "SetLid";
    public override int SchemaVersion => 1;

    public required Guid CutId { get; init; }
    public required string Kind { get; init; }
    public required string OpenFace { get; init; }
    public required double DirectionX { get; init; }
    public required double DirectionY { get; init; }
    public required double DirectionZ { get; init; }
    public double? WallSide { get; init; }
    public double? GrooveDepth { get; init; }
    public double? GrooveHeight { get; init; }
    public double? LidThickness { get; init; }
    public double? LipThickness { get; init; }
    public double? LipRise { get; init; }
    public required string GapFunction { get; init; }
    public double? LidLengthExtra { get; init; }
    public double? LidWidthExtra { get; init; }
    public string? Catch { get; init; }
    public double? ArmLength { get; init; }
    public double? ArmWidth { get; init; }
    public double? SlitWidth { get; init; }
    public double? HookLength { get; init; }
    public double? NotchLength { get; init; }
    public double? NotchDepth { get; init; }
    public double? BumpHeight { get; init; }
    public double? BumpCrest { get; init; }
    public double? PinDiameter { get; init; }
    public double? PinLength { get; init; }
    public double? KnuckleDiameter { get; init; }
    public double? KnuckleWidth { get; init; }
    public long? KnuckleCount { get; init; }
    public double? LidHeight { get; init; }
    public double? Wall { get; init; }
    public double? RimDepth { get; init; }
    public double? RimThickness { get; init; }
    public double? Gap { get; init; }
}
