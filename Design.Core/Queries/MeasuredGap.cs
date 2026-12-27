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

    // ADR-0869 (row B8.4): the numbers of a part that two slopes hold down, or null for faces that are not mirrored slopes.
    public Slopes? Slopes { get; init; }
}

// The gap of a part between its floor and two mirrored slopes. Direction of the gap is the way up of the part. Ahead is the height that the part goes up
// until the slopes stop it in the middle, and Floor is its height over the floor now. Across is the change of the height for a change of 1 mm of a half
// width. The two heights go from the floor to the highest point of the slopes, on the part and on the slot.
internal sealed record Slopes(double Ahead, double Floor, double Across, double PartHeight, double SlotHeight)
{
    // The height for a normal gap of 1 mm on one side.
    public double Along => Math.Sqrt(1 + (Across * Across));
}
