using Design.Contracts;
using Design.Contracts.Making;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Queries;

// The sizes of the cut that the check reads. Wide is the two legs of the arm together, and Bar is the bar below its window.
internal sealed record ClipSizes(double Plate, double Thick, double High, double Wide, double Bar, double Window, double Bump);

// ADR-0864 (row B5.10): the drawn sizes of the two equal clips of a lid that is put on, in mm, from the step that made them. Up is the way out of the lid
// and Side is the direction in which no arm bends, both in the frame of the project. Fault is a word of CatchWords, and then the sizes give no answer.
internal sealed record LidClipReading(ClipSizes Sizes, double Gap, double OpeningLength, BodyDirection Up, BodyDirection Side, string? Fault)
{
    // How far, in mm, the lid can be from its closed place because of the rounding of the numbers.
    private const double Rounding = 1e-6;

    // Null for a lid that has no clip. A lid that a clip step made never goes to the check of the side arms, also when a later step changed it.
    public static LidClipReading? Of(Document document, BodyRecord lid, BodyRecord box)
    {
        var graph = FeatureGraph.Of(document);
        if (ClipOf(graph, lid.Handle.Id) is not { } cut || LidPair.Of(cut, graph).Pair is not RimShape { Clip: { } clip } shape)
            return null;
        var (plate, body) = (Follow(graph, lid.Handle.Id), Follow(graph, box.Handle.Id));
        var place = KernelProjection.Compose(plate?.Placed ?? shape.Placed, Placements.Of(lid))!;
        BodyDirection Turned(Vector3R direction)
        {
            var (x, y, z) = place.Direction(direction).ToDoubles();
            return new(x, y, z);
        }

        // Another step after the cut can take a part of an arm away, so the sizes of the cut prove nothing.
        var fault = plate is not { IsLid: true } || body is not { IsLid: false } || plate.Cut != body.Cut ? CatchWords.ArmShape
            : IsSame(place, KernelProjection.Compose(body.Placed, Placements.Of(box))!) ? null : CatchWords.NotInPlace;
        ClipSizes sizes = new(cut.LidThickness!.Value, cut.RimThickness!.Value, cut.ArmLength!.Value, cut.ArmWidth!.Value, cut.HookLength!.Value, cut.NotchLength!.Value, cut.BumpHeight!.Value);
        return new(sizes, clip.Gap.ToDouble(), clip.OpeningLength, Turned(clip.Up), Turned(clip.Up.Cross(clip.Way(1))), fault);
    }

    // Where a body comes from, through moves and through steps that keep its shape.
    private sealed record Origin(Guid Cut, bool IsLid, KernelProjection.Placement Placed);

    private static Origin? Follow(FeatureGraph graph, Guid handle) => DeepWalk.Step((graph, handle), static at => Back(at.graph, at.handle));

    private static Origin? Back(FeatureGraph graph, Guid handle)
    {
        if (graph.Step(handle) is not { } step)
            return null;
        if (step.Skips is { } same)
            return Follow(graph, same);
        if ((step.CutOfLid is { } closed ? graph.Step(closed) : step)?.LidCut is { } cut)
            return LidPair.Of(cut, graph).Pair is RimShape { Clip: not null } shape ? new(cut.CommandId, step.CutOfLid is not null, shape.Placed) : null;
        return step.Move is not null && Follow(graph, step.Operands[0]) is { } before && step.Moved(graph, before.Placed) is { } after ? before with { Placed = after } : null;
    }

    // The clip cut in the history of a body, through each kind of step.
    private static CutForLidCommand? ClipOf(FeatureGraph graph, Guid body)
    {
        var (seen, next) = (new HashSet<Guid>(), new Stack<Guid>([body]));
        while (next.TryPop(out var handle))
        {
            if (!seen.Add(handle) || graph.Step(handle) is not { } step)
                continue;
            if (step.LidCut is { Kind: CutForLidCommand.Clip } cut)
                return cut;
            foreach (var before in (Guid?[])[step.Skips, step.CutOfLid, .. step.Operands])
            {
                if (before is { } one)
                    next.Push(one);
            }
        }

        return null;
    }

    private static bool IsSame(KernelProjection.Placement a, KernelProjection.Placement b)
        => ((Vector3R, Vector3R)[])[(a.X, b.X), (a.Y, b.Y), (a.Z, b.Z), (a.Offset, b.Offset)] is var pairs && pairs.All(pair =>
        {
            var (x, y, z) = (pair.Item1 - pair.Item2).ToDoubles();
            return (x * x) + (y * y) + (z * z) <= Rounding * Rounding;
        });
}
