using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;
using Design.Values;
using static System.FormattableString;

namespace Design.Core.ShapeSteps;

// ADR-0318 (row B5.13, TASK-0696): the box with higher walls and the lid that is put on, a plate with a rim below it, in the frame of the box before
// its moves. Up goes out of the open face. Placed is the map from the frame of the box to the frame of the body.
internal sealed class RimShape : ILidPair
{
    private static readonly Guid BlockKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2ca11");
    private static readonly Guid RoomKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2ca12");
    private static readonly Guid RimKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2ca13");

    // Many readers want only the refusal, so the solids are made at the first use.
    private readonly Lazy<List<(KernelSolid Solid, bool Adds)>> _box;
    private readonly Lazy<List<(KernelSolid Solid, bool Adds)>> _lid;
    private readonly KernelProjection.Placement _placed;
    private readonly (Guid Block, Guid Room) _owners;

    // Row B5.10: the two clips of the kind "clip", or null.
    public LidClip? Clip { get; private init; }

    // From the frame of the box before its moves to the frame of the body.
    public KernelProjection.Placement Placed => _placed;

    private RimShape(
        Func<List<(KernelSolid Solid, bool Adds)>> box, Func<List<(KernelSolid Solid, bool Adds)>> lid, KernelProjection.Placement placed, (Guid Block, Guid Room) owners)
        => (_box, _lid, _placed, _owners) = (new(box), new(lid), placed, owners);

    public IEnumerable<(string Element, SideCurve Curve)> BoxCurves => [];

    public IEnumerable<(string Element, SideCurve Curve)> LidCurves => Clip?.Rounds() ?? [];

    public static (RimShape? Shape, string? Code, string? Message) Of(CutForLidCommand cut, FeatureGraph graph)
    {
        ArgumentNullException.ThrowIfNull(cut);
        ArgumentNullException.ThrowIfNull(graph);
        (RimShape?, string?, string?) Invalid(string reason) => (null, DiagnosticCodes.LidInvalid, reason);
        (RimShape?, string?, string?) NoRoom(string reason) => (null, DiagnosticCodes.LidNoRoom, reason);
        if (LidShape.Hollow(graph, cut.BodyId) is not { Placed: { Creator: CreateBoxCommand box } placed } hollow)
            return Invalid($"Only a box that HollowBody made hollow can take a lid with a rim, with moves and with no other step. The body '{cut.BodyId}' is not one. Make the lid first, then the rounded edges and the holes.");
        if (hollow.Hollow.OpenFaces.Trim() != cut.OpenFace)
            return Invalid($"The lid closes the one open face of the body, and '{cut.OpenFace}' is not that face: the open faces are '{hollow.Hollow.OpenFaces}'.");
        if (cut.GapFunction != FitRecord.DropIn)
            return Invalid($"The function '{cut.GapFunction}' is not the gap of a lid that is put on; the function is '{FitRecord.DropIn}'.");
        // The catch of a rim is only a word of the cut, with no size (ADR-0318, item 5). The clips are a kind of their own (ADR-0864).
        var clips = cut.Kind == CutForLidCommand.Clip;
        if (cut.Catch is not (null or CutForLidCommand.NoCatch) && (clips || cut.Catch != CutForLidCommand.Arms))
            return Invalid($"The catch '{cut.Catch}' is not made for a lid of the kind '{cut.Kind}'.");
        (string Name, double? Value)[] own = [("lidThickness", cut.LidThickness), ("rimDepth", cut.RimDepth), ("rimThickness", cut.RimThickness), .. LidPair.CatchSizes(cut).Where(size => clips && size.Name != "notchDepth")];
        if (LidPair.SizeFault(cut, own, LidPair.SlideSizes(cut).Where(size => size.Name != "lidThickness").Concat(LidPair.HingeSizes(cut)).Concat(LidPair.CatchSizes(cut).Where(size => !clips || size.Name == "notchDepth"))) is { } fault)
            return Invalid(fault);
        if (cut.Gap is { } typed && !(double.IsFinite(typed) && typed >= 0))
            return Invalid($"The value gap must be a finite number of zero or more for a lid of the kind '{cut.Kind}'.");
        var up = LidShape.Axis(cut.OpenFace);
        if (LidShape.Way(cut, placed, up.Index) is not { } way)
            return Invalid($"The direction gives the length of the lid. It must be along one of the four sides of the open face '{cut.OpenFace}', in the frame of the body.");

        // Item 2: the walls become higher by the depth of the rim, so the space under the rim is the space of the box before.
        Rational[] size = [Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)];
        var inside = hollow.Hollow.Keep == HollowBodyCommand.Inside;
        var wall = Rational.FromDouble(hollow.Hollow.Thickness);
        var least = HollowShape.Least(size, placed);
        bool Small(Rational length) => length.ToDouble() < least;
        var frame = new LidFrame(way, up);
        var half = size.Select(length => (length / 2) + (inside ? wall : Rational.Zero)).ToArray();
        var (side, end, low) = (half[way.Index], half[frame.Side], -half[up.Index]);
        var (roomSide, roomEnd) = (side - wall, end - wall);
        var rim = size[up.Index] / 2;
        var top = rim + Rational.FromDouble(cut.RimDepth!.Value);

        // Item 3: one gap on the four sides. With no typed gap, it is the middle of the part that the two directions have in common.
        if (Gap(cut, roomSide * 2, roomEnd * 2) is not { } gap)
            return NoRoom(Invariant($"The table of the gaps has no gap of the function '{cut.GapFunction}' for the two sides of an opening of {(roomSide * 2).ToDouble():0.######} mm by {(roomEnd * 2).ToDouble():0.######} mm."));
        var thick = Rational.FromDouble(cut.RimThickness!.Value);
        var (rimSide, rimEnd) = (roomSide - (gap / 2), roomEnd - (gap / 2));
        if (Small((rimSide - thick) * 2) || Small((rimEnd - thick) * 2))
            return NoRoom(Invariant($"A rim of {cut.RimThickness} mm has no space in it: the opening is {(roomSide * 2).ToDouble():0.######} mm by {(roomEnd * 2).ToDouble():0.######} mm."));

        // Item 4: the plate is as large as the box, with the differences of the person in its middle. It must rest on the walls.
        var (lidSide, lidEnd) = (side + (Rational.FromDouble(cut.LidLengthExtra ?? 0) / 2), end + (Rational.FromDouble(cut.LidWidthExtra ?? 0) / 2));
        if (Small(lidSide - (gap / 2) - roomSide) || Small(lidEnd - (gap / 2) - roomEnd))
            return NoRoom(Invariant($"A plate of {(lidSide * 2).ToDouble():0.######} mm by {(lidEnd * 2).ToDouble():0.######} mm does not rest on the walls of the box."));
        var plate = Rational.FromDouble(cut.LidThickness!.Value);
        if (Small(top - rim) || Small(thick) || Small(plate))
            return NoRoom("The plate or the rim of the lid is too small beside the box.");

        var (clip, tight) = clips ? LidClip.Of(cut, frame, (roomSide, roomEnd), top, low + wall, gap) : (null, null);
        if (tight is not null)
            return NoRoom(tight);

        List<(KernelSolid, bool)> Body() =>
        [
            (frame.Box(BlockKey, (-side, side), (-end, end), (low, top)), true),
            (frame.Box(RoomKey, (-roomSide, roomSide), (-roomEnd, roomEnd), (low + wall, top + wall)), false),
            .. (clip?.Bumps(RoomKey) ?? []).Select(bump => (bump, true)),
        ];

        // The rim goes into the plate, so no two faces are on one plane before the plate takes it.
        List<(KernelSolid, bool)> Lid() =>
        [
            (frame.Box(RimKey, (-rimSide, rimSide), (-rimEnd, rimEnd), (rim, top + (plate / 2))), true),
            (frame.Box(RoomKey, (-rimSide + thick, rimSide - thick), (-rimEnd + thick, rimEnd - thick), (rim - plate, top)), false),
            .. (clip?.Slots(RoomKey) ?? []).Select(slot => (slot, false)),
            (frame.Box(BlockKey, (-lidSide, lidSide), (-lidEnd, lidEnd), (top, top + plate)), true),
            .. clip?.Arms(BlockKey) ?? [],
        ];
        return (new RimShape(Body, Lid, placed, inside ? (hollow.Hollow.CommandId, box.CommandId) : (box.CommandId, hollow.Hollow.CommandId)) { Clip = clip }, null, null);
    }

    // The step keeps the boolean of the room. The bumps of the clips come after it. The faces of the box keep their names.
    public KernelSolid? Box(Guid document, CutForLidCommand cut)
        => KernelProjection.Boolean(document, cut, _box.Value[0].Solid, _box.Value[1].Solid) is { } room && LidPair.Made([(room, true), .. _box.Value.Skip(2)]) is { } result
            ? HollowShape.Moved(result.Retagged(tag => new(tag.Feature == BlockKey ? _owners.Block : _owners.Room, tag.Element)), _placed)
            : null;

    public KernelSolid? Plate(Guid lid)
        => LidPair.Made(_lid.Value) is { } made
            ? HollowShape.Moved(made.Retagged(tag => new(lid, tag.Feature == RoomKey ? "room" + tag.Element : tag.Feature == RimKey ? "rim" + tag.Element : tag.Element)), _placed)
            : null;

    public (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend) => LidPair.Calls(backend, _box.Value, _placed);

    public (Action<Guid>? Run, string? Missing) PlateCalls(IGeometryBackend backend) => LidPair.Calls(backend, _lid.Value, _placed);

    private static Rational? Gap(CutForLidCommand cut, Rational length, Rational width)
    {
        if (cut.Gap is { } typed)
            return Rational.FromDouble(typed);
        var fit = FitResults.ClassOf(cut.GapFunction)!;
        return FitTable.Range(fit, length.ToDouble()) is { } first && FitTable.Range(fit, width.ToDouble()) is { } second
            && new FitRange(Math.Max(first.Minimum, second.Minimum), Math.Min(first.Maximum, second.Maximum)) is var range && range.Minimum <= range.Maximum
                ? LidPair.Middle(range)
                : null;
    }
}
