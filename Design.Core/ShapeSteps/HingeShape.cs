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

// ADR-0620 items 3 to 7 (row B5.8, TASK-1645): the box with its knuckles and the lid that turns on a bought pin, in the frame of the box before its
// moves. The first solid of each list is there, and each later one is added or taken away. Along goes to the side of the hinge, up goes out of the
// open face, and the pin is on the third axis. Placed is the map from the frame of the box to the frame of the body.
internal sealed class HingeShape : ILidPair
{
    // Item 4: the free distance between a knuckle and the side of the other part.
    internal const double Free = 0.5;

    private static readonly Guid BlockKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2ca01");
    private static readonly Guid RoomKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2ca02");
    private static readonly Guid HingeKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2ca03");

    // Many readers want only the curves or the refusal, so the solids are made at the first use.
    private readonly Lazy<List<(KernelSolid Solid, bool Adds)>> _box;
    private readonly Lazy<List<(KernelSolid Solid, bool Adds)>> _lid;
    private readonly KernelProjection.Placement _placed;
    private readonly Func<FaceTag, FaceTag> _names;
    private readonly (SideCurve Round, SideCurve Hole) _boxCurves;
    private readonly (SideCurve Round, SideCurve Hole) _lidCurves;

    private HingeShape(
        Func<List<(KernelSolid Solid, bool Adds)>> box, Func<List<(KernelSolid Solid, bool Adds)>> lid, KernelProjection.Placement placed, Func<FaceTag, FaceTag> names,
        (SideCurve Round, SideCurve Hole) boxCurves, (SideCurve Round, SideCurve Hole) lidCurves)
        => (_box, _lid, _placed, _names, _boxCurves, _lidCurves) = (new(box), new(lid), placed, names, boxCurves, lidCurves);

    public static (HingeShape? Shape, string? Code, string? Message) Of(CutForLidCommand cut, FeatureGraph graph)
    {
        ArgumentNullException.ThrowIfNull(cut);
        ArgumentNullException.ThrowIfNull(graph);
        (HingeShape?, string?, string?) Invalid(string reason) => (null, DiagnosticCodes.LidInvalid, reason);
        (HingeShape?, string?, string?) NoRoom(string reason) => (null, DiagnosticCodes.LidNoRoom, reason);
        var hollow = LidShape.Hollow(graph, cut.BodyId);
        if ((hollow?.Placed ?? HollowShape.WholeBox(graph, cut.BodyId)) is not { Creator: CreateBoxCommand box } placed)
            return Invalid($"Only a box, or a box that HollowBody made hollow, can take a lid with a hinge, with moves and with no other step. The body '{cut.BodyId}' is not one. Make the lid first, then the rounds and the holes.");
        if (hollow is { } open ? open.Hollow.OpenFaces.Trim() != cut.OpenFace : cut.OpenFace is not ("+x" or "-x" or "+y" or "-y" or "+z" or "-z"))
            return Invalid($"The lid closes the open face of the body, and '{cut.OpenFace}' is not that face.");
        if (cut.GapFunction is not (FitRecord.TurnFine or FitRecord.TurnWide))
            return Invalid($"The function '{cut.GapFunction}' is not the gap of a lid that turns; the functions are '{FitRecord.TurnFine}' and '{FitRecord.TurnWide}'.");
        if ((cut.Catch ?? CutForLidCommand.NoCatch) != CutForLidCommand.NoCatch)
            return Invalid($"The catch '{cut.Catch}' is not made for a lid of the kind '{cut.Kind}'.");
        if (LidPair.SizeFault(cut, LidPair.HingeSizes(cut), LidPair.SlideSizes(cut).Concat(LidPair.CatchSizes(cut))) is { } fault)
            return Invalid(fault);
        if (cut.KnuckleCount is < 3 or > 99 || cut.KnuckleCount % 2 == 0)
            return Invalid($"A hinge has 3 knuckles or more, and the box has one more than the lid. {cut.KnuckleCount} is not an odd number from 3 to 99.");
        var up = LidShape.Axis(cut.OpenFace);
        if (LidShape.Way(cut, placed, up.Index) is not { } way)
            return Invalid($"The direction gives the side of the hinge. It must be along one of the four sides of the open face '{cut.OpenFace}', in the frame of the body.");

        // Item 3: the outside of the box. Rim is the height of the open face, and side is the outer face that has the knuckles.
        Rational[] size = [Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)];
        var inside = hollow?.Hollow.Keep == HollowBodyCommand.Inside;
        var thickness = Rational.FromDouble(hollow?.Hollow.Thickness ?? 0);
        var least = HollowShape.Least(size, placed);
        bool Small(Rational length) => length.ToDouble() < least;
        var half = size.Select(length => (length / 2) + (inside ? thickness : Rational.Zero)).ToArray();
        var frame = new LidFrame(way, up);
        var rim = size[up.Index] / 2;
        var low = -half[up.Index];
        var (side, end) = (half[way.Index], half[frame.Side]);

        // Item 4: the axis, on the height of the rim. Item 5: the two holes, from the pin of the class h8.
        var (pin, length, count) = (cut.PinDiameter!.Value, Rational.FromDouble(cut.PinLength!.Value), cut.KnuckleCount!.Value);
        var radius = cut.KnuckleDiameter!.Value / 2;
        var axis = side + Rational.FromDouble(radius + Free);
        var (boxHole, lidHole) = (Hole(pin, FitRecord.Press), Hole(pin, cut.GapFunction));
        if (boxHole is not { } tight || lidHole is not { } loose)
            return NoRoom(Invariant($"The tables of the gaps give no hole for a bought pin of {pin} mm that stays in its two functions, '{FitRecord.Press}' and '{cut.GapFunction}'."));
        var ring = radius - (Math.Max(tight, loose) / 2);
        if (ring < LidArms.LeastWall)
            return NoRoom(Invariant($"The wall around the hole of a knuckle of {cut.KnuckleDiameter} mm is {ring:0.######} mm, and the smallest wall is {LidArms.LeastWall} mm."));

        // Item 6: the knuckles of the box have the typed width, the lid has the same slots between them, and the gap of the function is in each slot.
        var own = Rational.FromDouble(cut.KnuckleWidth!.Value);
        var (boxes, lids) = ((count + 1) / 2, (count - 1) / 2);
        var slot = (length - (own * Rational.FromDouble(boxes))) / Rational.FromDouble(lids);
        if (Small(slot) || FitTable.Range(FitResults.ClassOf(cut.GapFunction)!, slot.ToDouble()) is not { } range || Middle(range) is var gap && Small(slot - gap))
            return NoRoom(Invariant($"The {boxes} knuckles of {cut.KnuckleWidth} mm leave no place for the {lids} of the lid on a pin of {cut.PinLength} mm."));
        var lidEnd = end + (Rational.FromDouble(cut.LidWidthExtra ?? 0) / 2);
        if (length / 2 > end || length / 2 > lidEnd)
            return NoRoom(Invariant($"The pin of {cut.PinLength} mm is longer than the side that has the hinge."));

        // The lid is as large as the box. The difference of its length goes to the side with no hinge.
        var (wall, height) = (Rational.FromDouble(cut.Wall!.Value), Rational.FromDouble(cut.LidHeight!.Value));
        var front = -side - Rational.FromDouble(cut.LidLengthExtra ?? 0);
        if (Small(wall) || Small(height - wall) || Small(side - front - (wall * 2)) || Small((lidEnd - wall) * 2))
            return NoRoom(Invariant($"A lid of {(side - front).ToDouble():0.######} mm by {(lidEnd * 2).ToDouble():0.######} mm by {cut.LidHeight} mm has no space in its walls of {cut.Wall} mm."));

        // Item 4: the arm of a knuckle goes down at 45 degrees, so it prints with no support. It ends on the side of its part.
        var circle = CylinderStep.Circle(radius);
        var touch = circle[^(circle.Count / 8)];
        var drop = touch.X + axis - side - touch.Y;
        if (Small(rim - low - drop) || Small(height - drop))
            return NoRoom(Invariant($"The arm of a knuckle of {cut.KnuckleDiameter} mm goes {drop.ToDouble():0.######} mm from the rim along the side, and the box or the lid is not so high."));

        var (upper, lower) = (rim + height, rim - drop);
        var into = (hollow is not null && thickness < wall ? thickness : wall) / 2;
        var edges = new List<(Rational Along, Rational Up)> { (side - into, (rim + lower) / 2), (side, lower) };
        edges.AddRange(circle[^(circle.Count / 8)..].Concat(circle[..((circle.Count / 2) + 1)]).Select(corner => (corner.X + axis, corner.Y + rim)));
        edges.Add((side, rim));
        var turned = edges.Select(corner => (corner.Along, Up: (rim * 2) - corner.Up)).Reverse().ToList();
        string Name(int i) => i == 1 ? "slope" : i <= 1 || i >= edges.Count - 1 ? "inner" : i == edges.Count - 2 ? "flat" : "round";

        List<(KernelSolid, bool)> Body()
        {
            List<(KernelSolid, bool)> body = [(frame.Box(BlockKey, (-side, side), (-end, end), (low, rim)), true)];
            if (hollow is not null)
            {
                var (roomSide, roomEnd) = (side - thickness, end - thickness);
                body.Add((frame.Box(RoomKey, (-roomSide, roomSide), (-roomEnd, roomEnd), (low + thickness, rim + thickness)), false));
            }

            return [.. body, .. Knuckles(1), (Bore(tight), false)];
        }

        List<(KernelSolid, bool)> Lid() =>
        [
            (frame.Box(BlockKey, (front, side), (-lidEnd, lidEnd), (rim, upper)), true),
            (frame.Box(RoomKey, (front + wall, side - wall), (-lidEnd + wall, lidEnd - wall), (rim - wall, upper - wall)), false),
            .. Knuckles(2),
            (Bore(loose), false),
        ];

        // The odd knuckles are those of the box, and the even ones those of the lid.
        IEnumerable<(KernelSolid, bool)> Knuckles(int first)
        {
            var (edge, wide, less) = first == 1 ? (-length / 2, own, Rational.Zero) : ((-length / 2) + own, slot, gap / 2);
            for (var knuckle = first; knuckle <= count; knuckle += 2, edge += own + slot)
                yield return (Across(first == 1 ? edges : turned, (edge + less, edge + wide - less), i => Name(first == 1 ? i : edges.Count - 2 - i), $"knuckle{knuckle}"), true);
        }

        KernelSolid Across(IReadOnlyList<(Rational Along, Rational Up)> contour, (Rational From, Rational To) across, Func<int, string> name, string ends)
            => frame.Bar(HingeKey, contour, across, i => name((i + contour.Count) % contour.Count), ends);
        KernelSolid Bore(double hole)
            => Across([.. CylinderStep.Circle(hole / 2).Select(corner => (corner.X + axis, corner.Y + rim))], ((-length / 2) - Rational.One, (length / 2) + Rational.One), _ => "hole", "bore");

        // Item 7: the faces of the box keep their names, and each face of the hinge has the identifier of the cut.
        var (blockOwner, roomOwner) = hollow is { } made ? inside ? (made.Hollow.CommandId, box.CommandId) : (box.CommandId, made.Hollow.CommandId) : (box.CommandId, box.CommandId);
        FaceTag Named(FaceTag tag) => new(tag.Feature == BlockKey ? blockOwner : tag.Feature == RoomKey ? roomOwner : cut.CommandId, tag.Element);
        SideCurve Curve(double of) => new(SideCurveKind.Cylinder, placed.Point(frame.Point(axis, -length / 2, rim)), placed.Direction(frame.Point(0, length, 0)), Rational.FromDouble(of));
        return (new HingeShape(Body, Lid, placed, Named, (Curve(radius), Curve(tight / 2)), (Curve(radius), Curve(loose / 2))), null, null);
    }

    public IEnumerable<(string Element, SideCurve Curve)> BoxCurves => [("round", _boxCurves.Round), ("hole", _boxCurves.Hole)];

    public IEnumerable<(string Element, SideCurve Curve)> LidCurves => [("round", _lidCurves.Round), ("hole", _lidCurves.Hole)];

    // The last solid is the hole, and the step keeps that boolean.
    public KernelSolid? Box(Guid document, CutForLidCommand cut)
        => Made(_box.Value.SkipLast(1)) is { } knuckles && KernelProjection.Boolean(document, cut, knuckles, _box.Value[^1].Solid) is { } result
            ? HollowShape.Moved(result.Retagged(_names), _placed)
            : null;

    public KernelSolid? Plate(Guid lid)
        => Made(_lid.Value) is { } made ? HollowShape.Moved(made.Retagged(tag => new(lid, tag.Feature == RoomKey ? "room" + tag.Element : tag.Element)), _placed) : null;

    public (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend) => Calls(backend, _box.Value);

    public (Action<Guid>? Run, string? Missing) PlateCalls(IGeometryBackend backend) => Calls(backend, _lid.Value);

    private static KernelSolid? Made(IEnumerable<(KernelSolid Solid, bool Adds)> steps)
        => steps.Skip(1).Aggregate((KernelSolid?)steps.First().Solid, (left, step) => left is null ? null
            : (step.Adds ? PlanarBoolean.Union(left, step.Solid) : PlanarBoolean.Subtract(left, step.Solid))?.JoinedTiles(CancellationToken.None));

    // The same steps in the backend. The solid before the step i and the solid of the step have their own keys, from the key of the result.
    private (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend, List<(KernelSolid Solid, bool Adds)> steps)
    {
        ArgumentNullException.ThrowIfNull(backend);
        if (backend.TryGet<IBooleanOps>() is not { } boolean || backend.TryGet<ISolidMeshOps>() is not { } mesh)
            return (null, "the active backend does not implement ISolidMeshOps and IBooleanOps");
        return (result =>
        {
            BodyHandle Key(string part, int index) => new(GeometryKeys.Derive(result, new Guid($"a4c61c0e-5a0b-4a52-9d0e-51f7a3d2{part}{index:d3}")));
            void Create(BodyHandle handle, KernelSolid solid)
            {
                var (positions, triangles) = HollowShape.Mesh(HollowShape.Moved(solid, _placed));
                mesh.CreateSolid(handle, positions, triangles);
            }

            Create(Key("d", 0), steps[0].Solid);
            for (var i = 1; i < steps.Count; i++)
            {
                var (before, tool, after) = (Key("d", i - 1), Key("e", i), i + 1 == steps.Count ? new BodyHandle(result) : Key("d", i));
                Create(tool, steps[i].Solid);
                if (steps[i].Adds)
                    boolean.Union(after, before, tool);
                else
                    boolean.Subtract(after, before, tool);
            }
        }, null);
    }

    private static Rational Middle(FitRange range) => (Rational.FromDouble(range.Minimum) + Rational.FromDouble(range.Maximum)) / 2;

    // Item 5: the hole in the middle of the range of the function for the middle of a pin of the class h8. The two limits of the pin must also be
    // in the range for the size of the hole, because the check of the functions reads the table there. Null when one of them is not.
    internal static double? Hole(double pin, string function)
    {
        var fit = FitResults.ClassOf(function)!;
        if (FitTable.Width(8, pin) is not { } width || FitTable.Range(fit, pin) is not { } range)
            return null;
        var hole = Math.Round(pin - (width / 2) + ((range.Minimum + range.Maximum) / 2), 9);
        const double onLimit = 1e-9;
        return hole > 0 && FitTable.Range(fit, hole) is { } read && hole - pin >= read.Minimum - onLimit && hole - pin + width <= read.Maximum + onLimit ? hole : null;
    }
}
