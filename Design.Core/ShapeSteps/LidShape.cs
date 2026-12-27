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

// ADR-0616 (row B5.2, TASK-1225): the box with its groove and the lid that slides in it, in the frame of the box before its moves. Block is the box
// with its new walls. Room, Groove and Opening are the three boxes that the cut takes away, and Lid is the plate in its closed place. Each solid
// is a box, so each number is exact. Under a sloped lip (ADR-0869) Groove has two slopes and Ribs are the two ribs on the lid that rub on them. Arms is the catch, or null (ADR-0618): it gives bumps to the groove and slits to the plate. Placed is the map from the frame of the box to the frame of the body.
internal sealed record LidShape(KernelSolid Block, KernelSolid Room, KernelSolid Groove, KernelSolid Opening, KernelSolid Lid, IReadOnlyList<KernelSolid> Ribs, LidArms? Arms, KernelProjection.Placement Placed, Func<FaceTag, FaceTag> Names)
    : ILidPair
{
    private static readonly Guid BlockKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c801");
    private static readonly Guid RoomKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c802");
    private static readonly Guid GrooveKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c803");
    private static readonly Guid OpeningKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c804");
    private static readonly Guid RoomGrooveKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c805");
    private static readonly Guid RibKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c808");

    // Sheet 7.5 of B8.4: the height of a rib of the lid and the width of its flat top, which prints on the plate with the slope in the air.
    private static readonly Rational RibHeight = Rational.FromDouble(1.2);
    private static readonly Rational RibLand = Rational.FromDouble(1.25);

    private static readonly Guid AllKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c806");

    // The shape, or the code and the reason of a refusal, from the steps of the body with their sizes in effect.
    public static (LidShape? Shape, string? Code, string? Message) Of(CutForLidCommand cut, FeatureGraph graph)
    {
        ArgumentNullException.ThrowIfNull(cut);
        ArgumentNullException.ThrowIfNull(graph);
        (LidShape?, string?, string?) Invalid(string reason) => (null, DiagnosticCodes.LidInvalid, reason);
        (LidShape?, string?, string?) NoRoom(string reason) => (null, DiagnosticCodes.LidNoRoom, reason);
        if (Hollow(graph, cut.BodyId) is not var (hollow, placed) || placed.Creator is not CreateBoxCommand box)
            return Invalid($"Only a box that HollowBody made hollow can take a lid, with moves and with no other step. The body '{cut.BodyId}' is not one. Make the lid first, then the rounds and the holes.");
        if (cut.Kind != CutForLidCommand.Slide)
            return Invalid($"The kind '{cut.Kind}' of a lid is not made; the kinds are '{CutForLidCommand.Slide}', '{CutForLidCommand.Hinge}', '{CutForLidCommand.Rim}' and '{CutForLidCommand.Clip}'.");
        if (hollow.OpenFaces.Trim() != cut.OpenFace)
            return Invalid($"The lid closes the one open face of the body, and '{cut.OpenFace}' is not that face: the open faces are '{hollow.OpenFaces}'.");
        if (cut.GapFunction is not (FitRecord.SlideFine or FitRecord.SlideWide))
            return Invalid($"The function '{cut.GapFunction}' is not the gap of a lid that slides; the functions are '{FitRecord.SlideFine}' and '{FitRecord.SlideWide}'.");
        if (LidPair.SizeFault(cut, LidPair.SlideSizes(cut), [.. LidPair.HingeSizes(cut), .. LidPair.RimSizes(cut)]) is { } fault)
            return Invalid(fault);
        var open = Axis(cut.OpenFace);
        if (Way(cut, placed, open.Index) is not { } way)
            return Invalid($"The direction of the lid must be along one of the four sides of the open face '{cut.OpenFace}', in the frame of the body.");

        // The space on its real length: the box itself, or the box less its walls and its floor. Its low is not the opposite of its rim in the second one.
        Rational[] size = [Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)];
        var inside = hollow.Keep == HollowBodyCommand.Inside;
        var thickness = Rational.FromDouble(hollow.Thickness);
        var half = size.Select((length, axis) => (length / 2) - (inside || axis == open.Index ? Rational.Zero : thickness)).ToArray();
        var (wall, depth, height) = (Rational.FromDouble(cut.WallSide!.Value), Rational.FromDouble(cut.GrooveDepth!.Value), Rational.FromDouble(cut.GrooveHeight!.Value));
        var (plate, lip) = (Rational.FromDouble(cut.LidThickness!.Value), Rational.FromDouble(cut.LipThickness!.Value));
        var side = 3 - open.Index - way.Index;
        var (low, rim) = ((inside ? Rational.Zero : thickness) - half[open.Index], half[open.Index]);
        var least = HollowShape.Least(size, placed);
        bool Small(Rational length) => length.ToDouble() < least;
        if (Small(wall - depth))
            return NoRoom(Invariant($"The groove of {cut.GrooveDepth} mm goes through the side wall of {cut.WallSide} mm."));
        if (Small(height - plate))
            return NoRoom(Invariant($"The lid of {cut.LidThickness} mm has no gap in the groove of {cut.GrooveHeight} mm."));
        if (Small(depth) || Small(plate) || Small(lip) || Small(rim - low) || half.Any(length => Small(length * 2)))
            return NoRoom(Invariant($"A groove, a lid, a lip or a space under {least} mm is not made."));

        var slot = (half[side] + depth) * 2;
        if (FitTable.Range(FitResults.ClassOf(cut.GapFunction)!, slot.ToDouble()) is not { } range)
            return NoRoom(Invariant($"The table of the gaps has no range for the function '{cut.GapFunction}' and a groove of {slot.ToDouble()} mm."));
        var gap = (Rational.FromDouble(range.Minimum) + Rational.FromDouble(range.Maximum)) / 2;
        var width = slot - gap + Rational.FromDouble(cut.LidWidthExtra ?? 0);
        if (Small(slot - width))
            return NoRoom(Invariant($"The lid of {width.ToDouble():0.######} mm has no gap in the groove of {slot.ToDouble():0.######} mm."));
        if (Small(width - (half[side] * 2)))
            return NoRoom(Invariant($"The lid of {width.ToDouble():0.######} mm falls through the opening of {(half[side] * 2).ToDouble():0.######} mm: the groove of {cut.GrooveDepth} mm is not deep enough."));

        // The heights go along the way out of the open face, and the lengths along the way of the lid. The three boxes go past the faces that
        // they open, each by another length, so no face of them is on the plane of a face of the block.
        var (back, front) = (-half[way.Index], half[way.Index] + wall);
        var ledge = rim + height;
        var rise = Rational.FromDouble(cut.LipRise ?? 0);
        var sloped = cut.LipRise is not null;
        var top = ledge + rise + lip;
        var length = front + Rational.FromDouble(cut.LidLengthExtra ?? 0) - (back - depth);
        if (Small(length))
            return NoRoom("The difference lidLengthExtra leaves no length of the lid.");
        var frame = new LidFrame(way, open);
        KernelSolid Solid(Guid feature, (Rational From, Rational To) along, Rational across, (Rational From, Rational To) up) => frame.Box(feature, along, (-across, across), up);
        var (arms, code, message) = LidArms.Of(cut, frame, (back - depth, back - depth + length, width / 2), (rim, ledge), slot / 2, half[side], least);
        if (message is not null)
            return (null, code, message);

        List<KernelSolid> ribs = [];
        if (sloped)
        {
            // Rule 7.7: a slope of 45 degrees or less hangs.
            if (Small(rise - depth))
                return NoRoom(Invariant($"The slope of the lip goes up {cut.LipRise} mm for a groove of {cut.GrooveDepth} mm: it must go up more than the depth of the groove, or it hangs."));
            var (from, to, flat) = (arms?.RibsFrom ?? (back - depth), back - depth + length, rim + plate);
            var (foot, over) = (ledge + (rise / depth * ((slot - width) / 2)) - gap, flat + RibHeight);
            var outer = (width / 2) - ((over - foot) * depth / rise);
            var inner = outer - RibLand;
            if (Small(foot - flat))
                return NoRoom(Invariant($"The groove of {cut.GrooveHeight} mm is too low for the ribs of the lid under the sloped lip: it must be more than {(plate + ledge - foot).ToDouble():0.###} mm."));
            if (Small(over - foot - (RibHeight / 2)))
                return NoRoom(Invariant($"The groove of {cut.GrooveHeight} mm is too high for the ribs of the lid: they do not reach under the slope of the lip."));
            if (Small(inner - (arms is null ? RibLand : LidArms.RibsPast)) || Small(to - from - RibHeight))
                return NoRoom(Invariant($"The lid of {length.ToDouble():0.######} mm by {width.ToDouble():0.######} mm has no room for its two ribs under the sloped lip."));

            // The foot of each rib goes into the lid, so the two solids have a volume in common.
            foreach (var sign in (int[])[1, -1])
            {
                var name = (sign > 0 ? "+" : "-") + "xyz"[side];
                (Rational Across, Rational Up)[] contour = [(width / 2, flat - (plate / 2)), (width / 2, foot), (outer, over), (inner, over), (inner, flat - (plate / 2))];
                string[] names = ["outside", "slope", "top", "inside", "foot"];
                ribs.Add(frame.Rail(RibKey, [.. contour.Select(corner => (corner.Across * sign, corner.Up))], (from, to), edge => $"rib{name}/{names[edge]}", $"rib{name}/"));
            }
        }

        var bottom = (open.Sign > 0 ? "-" : "+") + "xyz"[open.Index];
        var block = Solid(BlockKey, (back - wall, front), half[side] + wall, (low - thickness, top));
        var room = Solid(RoomKey, (back, half[way.Index]), half[side], (low, rim + (height / 2)));
        var groove = sloped ? Sloped() : Solid(GrooveKey, (back - depth, front + wall), half[side] + depth, (rim, ledge));

        // A slope at the back would push the lid out, so a sloped lip has none there.
        var opening = Solid(OpeningKey, (sloped ? back - depth : back, front + (wall * 2)), half[side], (rim + (height / 2), top + wall));
        var lid = Solid(Guid.Empty, (back - depth, back - depth + length), width / 2, (rim, rim + plate));

        // Item 3: a face that stays on its plane keeps its name, and each other face gets the identifier of the cut.
        var (floorOwner, roomOwner) = inside ? (hollow.CommandId, box.CommandId) : (box.CommandId, hollow.CommandId);
        FaceTag Named(FaceTag tag)
            => tag.Feature == RoomKey ? new(roomOwner, tag.Element)
                : tag.Feature == GrooveKey ? new(cut.CommandId, "groove" + tag.Element)
                : tag.Feature == OpeningKey ? new(cut.CommandId, "opening" + tag.Element)
                : new(tag.Element == bottom ? floorOwner : cut.CommandId, tag.Element);
        return (new LidShape(block, room, groove, opening, lid, ribs, arms, placed, Named), null, null);

        // The groove with its two slopes. Each slope goes on past the free edge of its lip, so no edge of it is on a face of the opening.
        KernelSolid Sloped()
        {
            var past = depth / 4 < half[side] / 2 ? depth / 4 : half[side] / 2;
            var (edge, wide, high) = (half[side] - past, half[side] + depth, ledge + rise + (rise * past / depth));
            var axis = "xyz"[side];
            string[] names = [bottom, "+" + axis, "slope+" + axis, "top", "slope-" + axis, "-" + axis];
            return frame.Rail(GrooveKey, [(-wide, rim), (wide, rim), (wide, ledge), (edge, high), (-edge, high), (-wide, ledge)], (back - depth, front + wall), index => names[index], "");
        }
    }

    // Each face of the box, of the groove and of the bumps is flat. ADR-0618 item 2: the lid has the round end of each slit.
    public IEnumerable<(string Element, SideCurve Curve)> BoxCurves => [];

    public IEnumerable<(string Element, SideCurve Curve)> LidCurves
        => Arms?.Rounds().Select(round => (round.Element, round.Curve with { Base = Placed.Point(round.Curve.Base), Axis = Placed.Direction(round.Curve.Axis) })) ?? [];

    // The box with its groove in the owned kernel, in the frame of the body. The step keeps the boolean.
    public KernelSolid? Box(Guid document, CutForLidCommand cut)
        => Less(Groove, Arms?.BumpTools(cut.CommandId)) is { } groove && PlanarBoolean.Union(Room, groove) is { } both && PlanarBoolean.Union(both, Opening) is { } all && KernelProjection.Boolean(document, cut, Block, all) is { } result
            ? HollowShape.Moved(result.Retagged(Names), Placed)
            : null;

    // The lid in the owned kernel, in the frame of the body. Its faces have the identifier of the lid.
    public KernelSolid? Plate(Guid lid)
        => Drawn(lid) is { } plate ? HollowShape.Moved(plate, Placed) : null;

    // The same lid in the frame of the box before its moves.
    public KernelSolid? Drawn(Guid lid)
        => Less(Ribs.Aggregate((KernelSolid?)Lid, (left, rib) => left is null ? null : PlanarBoolean.Union(left, rib)?.JoinedTiles(CancellationToken.None))?.Retagged(tag => new(lid, tag.Element)), Arms?.LidTools(lid));

    // Each cut splits the faces, so the pieces of a flat face become one again after each cut: the next cut and each check then have less work.
    private static KernelSolid? Less(KernelSolid? solid, IEnumerable<KernelSolid>? tools)
        => (tools ?? []).Aggregate(solid, (left, tool) => left is null ? null : PlanarBoolean.Subtract(left, tool)?.JoinedTiles(CancellationToken.None));

    // The same steps in the backend. The keys of the solids come from the key of the result.
    public (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        if (backend.TryGet<IBooleanOps>() is not { } boolean || backend.TryGet<ISolidMeshOps>() is not { } mesh)
            return (null, "the active backend does not implement ISolidMeshOps and IBooleanOps");
        return (result =>
        {
            BodyHandle Key(Guid part) => new(GeometryKeys.Derive(result, part));
            foreach (var (part, solid) in new[] { (BlockKey, Block), (RoomKey, Room), (OpeningKey, Opening) })
                Create(mesh, Key(part), solid);
            Cut(boolean, mesh, Key(GrooveKey), Groove, Arms?.BumpTools(Guid.Empty));
            boolean.Union(Key(RoomGrooveKey), Key(RoomKey), Key(GrooveKey));
            boolean.Union(Key(AllKey), Key(RoomGrooveKey), Key(OpeningKey));
            boolean.Subtract(new BodyHandle(result), Key(BlockKey), Key(AllKey));
        }, null);
    }

    public (Action<Guid>? Run, string? Missing) PlateCalls(IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        if (backend.TryGet<ISolidMeshOps>() is not { } mesh)
            return (null, "the active backend does not implement ISolidMeshOps");
        var boolean = backend.TryGet<IBooleanOps>();
        return (Arms is not null || Ribs.Count > 0) && boolean is null
            ? (null, "the active backend does not implement IBooleanOps")
            : (result => Cut(boolean, mesh, new BodyHandle(result), Lid, Arms?.LidTools(Guid.Empty), Ribs), null);
    }

    // The solid with each added solid and less each tool. The solid before the tool i and the tool have their own keys, from the key of the result.
    private void Cut(IBooleanOps? boolean, ISolidMeshOps mesh, BodyHandle result, KernelSolid solid, IEnumerable<KernelSolid>? tools, IReadOnlyList<KernelSolid>? adds = null)
    {
        BodyHandle Key(string part, int index) => new(GeometryKeys.Derive(result.Id, new Guid($"a4c61c0e-5a0b-4a52-9d0e-51f7a3d2{part}{index:d3}")));
        List<KernelSolid> cuts = [.. adds ?? [], .. tools ?? []];
        Create(mesh, cuts.Count == 0 ? result : Key("d", 0), solid);
        for (var i = 0; i < cuts.Count; i++)
        {
            Create(mesh, Key("e", i), cuts[i]);
            var next = i + 1 == cuts.Count ? result : Key("d", i + 1);
            if (i < (adds?.Count ?? 0))
                boolean!.Union(next, Key("d", i), Key("e", i));
            else
                boolean!.Subtract(next, Key("d", i), Key("e", i));
        }
    }

    private void Create(ISolidMeshOps mesh, BodyHandle handle, KernelSolid solid)
    {
        var (positions, triangles) = HollowShape.Mesh(HollowShape.Moved(solid, Placed));
        mesh.CreateSolid(handle, positions, triangles);
    }

    // The body at the end of the steps after the cut that keep its frame, before the place, or null after a move, a removal or another step.
    public static Guid? BoxOf(FeatureList list, Guid cut, int place) => BoxOf(handle => list.ConsumerBefore(handle, place), cut);

    public static Guid? BoxOf(Func<Guid, Command?> consumerOf, Guid cut)
    {
        var body = cut;
        while (consumerOf(body) is { } consumer)
        {
            if (ShapeStepList.Of(consumer) is not { Chain: ChainPart.Cuts } step || step.Operands[0] != body)
                return null;
            body = consumer.CommandId;
        }

        return body;
    }

    // Item 2: the hollow of the body and the map of its box, past the moves after the hollow, or null for another body.
    internal static (HollowBodyCommand Hollow, KernelProjection.Placement Placed)? Hollow(FeatureGraph graph, Guid handle)
        => DeepWalk.Step((graph, handle), static at => Of(at.graph, at.handle));

    private static (HollowBodyCommand Hollow, KernelProjection.Placement Placed)? Of(FeatureGraph graph, Guid handle)
    {
        if (graph.Step(handle) is not { } step)
            return null;
        if (step.Skips is { } same)
            return Hollow(graph, same);
        if (step.Command is HollowBodyCommand hollow)
            return HollowShape.WholeBox(graph, hollow.BodyId) is { } placed ? (hollow, placed) : null;
        return step is MoveStep move && Hollow(graph, step.Operands[0]) is var (before, map) && move.After(graph, map) is { } moved ? (before, moved) : null;
    }

    // "+x" gives (0, 1). The hollow holds the name, so it has this form.
    internal static (int Index, int Sign) Axis(string face) => ("xyz".IndexOf(face[1]), face[0] == '+' ? 1 : -1);

    // The side of the box along the direction, or null. The rule of a direct angle of 1e-9 covers the rounding of a turn.
    internal static (int Index, int Sign)? Way(CutForLidCommand cut, KernelProjection.Placement placed, int open)
    {
        var length = Math.Sqrt((cut.DirectionX * cut.DirectionX) + (cut.DirectionY * cut.DirectionY) + (cut.DirectionZ * cut.DirectionZ));
        if (!(double.IsFinite(length) && length > 0))
            return null;
        for (var axis = 0; axis < 3; axis++)
        {
            if (axis == open)
                continue;
            var unit = new Rational[] { Rational.Zero, Rational.Zero, Rational.Zero };
            unit[axis] = Rational.One;
            var (x, y, z) = placed.Direction(new Vector3R(unit[0], unit[1], unit[2])).ToDoubles();
            var along = ((x * cut.DirectionX) + (y * cut.DirectionY) + (z * cut.DirectionZ)) / (length * Math.Sqrt((x * x) + (y * y) + (z * z)));
            if (Math.Abs(along) > 1 - 1e-9)
                return (axis, Math.Sign(along));
        }

        return null;
    }
}
