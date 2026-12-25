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
// is a box, so each number is exact. Placed is the map from the frame of the box to the frame of the body.
internal sealed record LidShape(KernelSolid Block, KernelSolid Room, KernelSolid Groove, KernelSolid Opening, KernelSolid Lid, KernelProjection.Placement Placed, Func<FaceTag, FaceTag> Names)
{
    private static readonly Guid BlockKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c801");
    private static readonly Guid RoomKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c802");
    private static readonly Guid GrooveKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c803");
    private static readonly Guid OpeningKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c804");
    private static readonly Guid RoomGrooveKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c805");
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
            return Invalid($"The kind '{cut.Kind}' of a lid is not made; the kind is '{CutForLidCommand.Slide}'.");
        if (hollow.OpenFaces.Trim() != cut.OpenFace)
            return Invalid($"The lid closes the one open face of the body, and '{cut.OpenFace}' is not that face: the open faces are '{hollow.OpenFaces}'.");
        if (cut.GapFunction is not (FitRecord.SlideFine or FitRecord.SlideWide))
            return Invalid($"The function '{cut.GapFunction}' is not the gap of a lid that slides; the functions are '{FitRecord.SlideFine}' and '{FitRecord.SlideWide}'.");
        foreach (var (name, value) in new[] { ("wallSide", cut.WallSide), ("grooveDepth", cut.GrooveDepth), ("grooveHeight", cut.GrooveHeight), ("lidThickness", cut.LidThickness), ("lipThickness", cut.LipThickness) })
        {
            if (!(double.IsFinite(value) && value > 0))
                return Invalid($"The value {name} must be a finite number of millimetres greater than zero.");
        }

        if (!double.IsFinite(cut.LidLengthExtra ?? 0) || !double.IsFinite(cut.LidWidthExtra ?? 0))
            return Invalid("The differences lidLengthExtra and lidWidthExtra must be finite numbers of millimetres.");
        var open = Axis(cut.OpenFace);
        if (Way(cut, placed, open.Index) is not { } way)
            return Invalid($"The direction of the lid must be along one of the four sides of the open face '{cut.OpenFace}', in the frame of the body.");

        // The space on its real length: the box itself, or the box less its walls and its floor. Its low is not the opposite of its rim in the second one.
        Rational[] size = [Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)];
        var inside = hollow.Keep == HollowBodyCommand.Inside;
        var thickness = Rational.FromDouble(hollow.Thickness);
        var half = size.Select((length, axis) => (length / 2) - (inside || axis == open.Index ? Rational.Zero : thickness)).ToArray();
        var (wall, depth, height) = (Rational.FromDouble(cut.WallSide), Rational.FromDouble(cut.GrooveDepth), Rational.FromDouble(cut.GrooveHeight));
        var (plate, lip) = (Rational.FromDouble(cut.LidThickness), Rational.FromDouble(cut.LipThickness));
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
        var top = ledge + lip;
        var length = front + Rational.FromDouble(cut.LidLengthExtra ?? 0) - (back - depth);
        if (Small(length))
            return NoRoom("The difference lidLengthExtra leaves no length of the lid.");
        KernelSolid Solid(Guid feature, (Rational From, Rational To) along, Rational across, (Rational From, Rational To) up)
        {
            var (from, to) = (new Rational[3], new Rational[3]);
            void Set(int axis, int sign, (Rational From, Rational To) range) => (from[axis], to[axis]) = sign > 0 ? range : (-range.To, -range.From);
            Set(way.Index, way.Sign, along);
            Set(open.Index, open.Sign, up);
            (from[side], to[side]) = (-across, across);
            Rational Middle(int axis) => (from[axis] + to[axis]) / 2;
            return KernelSolid.Box(feature, to[0] - from[0], to[1] - from[1], to[2] - from[2]).Translate(new Vector3R(Middle(0), Middle(1), Middle(2)));
        }

        var block = Solid(BlockKey, (back - wall, front), half[side] + wall, (low - thickness, top));
        var room = Solid(RoomKey, (back, half[way.Index]), half[side], (low, rim + (height / 2)));
        var groove = Solid(GrooveKey, (back - depth, front + wall), half[side] + depth, (rim, ledge));
        var opening = Solid(OpeningKey, (back, front + (wall * 2)), half[side], (rim + (height / 2), top + wall));
        var lid = Solid(Guid.Empty, (back - depth, back - depth + length), width / 2, (rim, rim + plate));

        // Item 3: a face that stays on its plane keeps its name, and each other face gets the identifier of the cut.
        var (floorOwner, roomOwner) = inside ? (hollow.CommandId, box.CommandId) : (box.CommandId, hollow.CommandId);
        var bottom = (open.Sign > 0 ? "-" : "+") + "xyz"[open.Index];
        FaceTag Named(FaceTag tag)
            => tag.Feature == RoomKey ? new(roomOwner, tag.Element)
                : tag.Feature == GrooveKey ? new(cut.CommandId, "groove" + tag.Element)
                : tag.Feature == OpeningKey ? new(cut.CommandId, "opening" + tag.Element)
                : new(tag.Element == bottom ? floorOwner : cut.CommandId, tag.Element);
        return (new LidShape(block, room, groove, opening, lid, placed, Named), null, null);
    }

    // The box with its groove in the owned kernel, in the frame of the body. The step keeps the boolean.
    public KernelSolid? Box(Guid document, CutForLidCommand cut)
        => PlanarBoolean.Union(Room, Groove) is { } both && PlanarBoolean.Union(both, Opening) is { } all && KernelProjection.Boolean(document, cut, Block, all) is { } result
            ? HollowShape.Moved(result.Retagged(Names), Placed)
            : null;

    // The lid in the owned kernel, in the frame of the body. Its faces have the identifier of the lid.
    public KernelSolid Plate(Guid lid) => HollowShape.Moved(Lid.Retagged(tag => new(lid, tag.Element)), Placed);

    // The same steps in the backend. The keys of the solids come from the key of the result.
    public (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        if (backend.TryGet<IBooleanOps>() is not { } boolean || backend.TryGet<ISolidMeshOps>() is not { } mesh)
            return (null, "the active backend does not implement ISolidMeshOps and IBooleanOps");
        return (result =>
        {
            BodyHandle Key(Guid part) => new(GeometryKeys.Derive(result, part));
            foreach (var (part, solid) in new[] { (BlockKey, Block), (RoomKey, Room), (GrooveKey, Groove), (OpeningKey, Opening) })
                Create(mesh, Key(part), solid);
            boolean.Union(Key(RoomGrooveKey), Key(RoomKey), Key(GrooveKey));
            boolean.Union(Key(AllKey), Key(RoomGrooveKey), Key(OpeningKey));
            boolean.Subtract(new BodyHandle(result), Key(BlockKey), Key(AllKey));
        }, null);
    }

    public (Action<Guid>? Run, string? Missing) PlateCalls(IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        return backend.TryGet<ISolidMeshOps>() is { } mesh ? (result => Create(mesh, new BodyHandle(result), Lid), null) : (null, "the active backend does not implement ISolidMeshOps");
    }

    private void Create(ISolidMeshOps mesh, BodyHandle handle, KernelSolid solid)
    {
        var (positions, triangles) = HollowShape.Mesh(HollowShape.Moved(solid, Placed));
        mesh.CreateSolid(handle, positions, triangles);
    }

    // The body at the end of the steps after the cut that keep its frame, before the place, or null after a move, a removal or another step.
    public static Guid? BoxOf(FeatureList list, Guid cut, int place)
    {
        var body = cut;
        while (list.ConsumerBefore(body, place) is { } consumer)
        {
            if (ShapeStepList.Of(consumer) is not { Chain: ChainPart.Cuts } step || step.Operands[0] != body)
                return null;
            body = consumer.CommandId;
        }

        return body;
    }

    // Item 2: the hollow of the body and the map of its box, past the moves after the hollow, or null for another body.
    private static (HollowBodyCommand Hollow, KernelProjection.Placement Placed)? Hollow(FeatureGraph graph, Guid handle)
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
    private static (int Index, int Sign) Axis(string face) => ("xyz".IndexOf(face[1]), face[0] == '+' ? 1 : -1);

    // The side of the box along the direction, or null. The rule of a direct angle of 1e-9 covers the rounding of a turn.
    private static (int Index, int Sign)? Way(CutForLidCommand cut, KernelProjection.Placement placed, int open)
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
