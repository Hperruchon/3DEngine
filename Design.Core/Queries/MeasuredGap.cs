using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0613 item 5 (row B7.2, TASK-1221): where a gap of CheckFits is. Direction goes across the two faces, or along the axis of a hole. SlotIsA is true
// when the body A has the slot or the hole, and null for two faces only. The faces are those of the function, and a round gap has none here.
internal sealed record MeasuredGap(FlatGap.Point Direction, bool? SlotIsA)
{
    public bool Round { get; init; }
    public IReadOnlyList<FlatGap.Face> A { get; init; } = [];
    public IReadOnlyList<FlatGap.Face> B { get; init; } = [];
    public KernelSolid? SolidA { get; init; }
    public KernelSolid? SolidB { get; init; }
}
