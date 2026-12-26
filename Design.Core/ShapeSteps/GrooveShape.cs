using Design.Contracts;
using Design.Contracts.Fits;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Kernel;
using Design.Values;

namespace Design.Core.ShapeSteps;

// ADR-0315 items 5 to 7 (row B5.12, TASK-0693): the groove of a tongue in another body, in the frame of that body. Each block of the tongue is larger by
// half the gap of the function at each side.
internal sealed record GrooveShape(KernelSolid Body, IReadOnlyList<KernelSolid> Solids)
{
    private static readonly Rational Wall = Rational.FromDouble(TongueShape.LeastWall);

    // With atEnd, the walls are also judged on the body after its later cuts.
    public static (GrooveShape? Shape, string? Code, string? Message) Of(KernelWalk walk, CutTongueGrooveCommand groove, bool atEnd = false)
    {
        static (GrooveShape?, string?, string?) Invalid(string message) => (null, DiagnosticCodes.TongueInvalid, message);
        if (walk.Graph.Step(groove.TongueId)?.Tongue is not { } tongue)
            return (null, DiagnosticCodes.TongueNotFound, $"No AddTongue in effect has the id '{groove.TongueId}'.");
        if (groove.GapFunction is not (FitRecord.DropIn or FitRecord.SlideWide or FitRecord.SlideFine))
            return Invalid($"The function '{groove.GapFunction}' gives a tongue no gap. Permitted: {FitRecord.DropIn}, {FitRecord.SlideWide}, {FitRecord.SlideFine}.");
        var place = walk.Graph.Order(groove.CommandId);
        if (LidShape.BoxOf(handle => walk.Graph.Before(place).Consumer(handle), groove.TongueId) is not { } end)
            return (null, DiagnosticCodes.TongueNotFound, $"The body of the AddTongue '{groove.TongueId}' was moved, joined or removed after it, so the groove has no place. Make the groove before that step.");
        if (end == groove.BodyId)
            return Invalid("The groove goes in another body than its tongue.");
        var (shape, code, message) = TongueShape.Of(walk, tongue);
        if (shape is null)
            return (null, code, message);
        var (body, reason) = KernelProjection.Solid(walk, groove.BodyId);
        if (body is null)
            return (null, DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body '{groove.BodyId}': {reason}");

        // Item 6: the tongue in the frame of the other body. The axes of the two bodies must agree.
        var frame = walk.Graph.Placement(groove.BodyId, place);
        var relative = Placements.Relative(frame, walk.Graph.Placement(end, place));
        if (Ways(relative) is not { } ways)
            return Invalid("The two bodies are turned one against the other, so the groove would not follow the axes of its body.");
        var grid = new TongueBlock.Grid(body);
        TongueBlock Mapped(TongueBlock block) => TongueBlock.Of(Placements.Point(relative, block.Min), Placements.Point(relative, block.Max), block.Item).Snapped(grid);

        var whole = shape.Blocks.Aggregate((a, b) => a.Around(b));
        var gaps = new Rational[3];
        for (var axis = 0; axis < 3; axis++)
        {
            if (axis == shape.Up.Axis)
                continue;
            if (Gap(groove.GapFunction, Math.Round((TongueBlock.On(whole.Max, axis) - TongueBlock.On(whole.Min, axis)).ToDouble(), 6)) is not { } gap)
                return (null, DiagnosticCodes.TongueNoRoom, $"The table of the gaps has no range for a tongue of this length {TonguePlace.Text(frame, TongueBlock.Centre([Mapped(whole).Min, Mapped(whole).Max]))}.");
            gaps[axis] = gap;
        }

        var over = gaps.Max() / 2;
        TongueBlock Grown(TongueBlock block)
        {
            for (var axis = 0; axis < 3; axis++)
            {
                if (axis != shape.Up.Axis)
                    block = block.To(axis, 1, block.Side(axis, 1) + (gaps[axis] / 2)).To(axis, -1, block.Side(axis, -1) - (gaps[axis] / 2));
            }

            return block.To(shape.Up.Axis, shape.Up.Sign, block.Side(shape.Up.Axis, shape.Up.Sign) + (shape.Up.Sign * over));
        }

        var up = (ways[shape.Up.Axis].Axis, Sign: ways[shape.Up.Axis].Sign * shape.Up.Sign);
        List<TongueBlock> tongues = [.. shape.Blocks.Select(Mapped)], cuts = [.. shape.Blocks.Select(block => Mapped(Grown(block)))];
        if (tongues.TrueForAll(block => PlanarBoolean.Intersect(block.Solid(Guid.Empty), body) is null))
            return Invalid("The tongue does not go into the other body, so there is nothing to cut.");
        if (tongues.Exists(block => PlanarBoolean.Intersect(block.Beside(up.Axis, -up.Sign, Wall, grid).Solid(Guid.Empty), body) is not null))
            return Invalid("The other body goes into the wall that carries the tongue. Put it on the rim first.");

        // Each face of the groove has the name of the face of the tongue that it looks at.
        List<KernelSolid> solids = [.. cuts.Select(block => block.Solid(groove.CommandId, name => Back(ways, name)))];
        var after = body;
        foreach (var solid in solids)
        {
            if (PlanarBoolean.Subtract(after, solid) is not { } rest)
                return (null, DiagnosticCodes.TongueNoRoom, $"The groove takes the whole body {TonguePlace.Text(frame, TongueBlock.Centre(solid.Polygons.SelectMany(face => face.Vertices)))}.");
            after = rest;
        }

        var (thin, part) = (Walls(tongues, cuts, up, body, body, after), (PartEnd?)null);
        if (thin is null && atEnd)
        {
            part = PartEnd.Of(walk.Graph, groove);
            var (last, why) = part.Solid(walk);
            if (last is null)
                return (null, DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body of the groove '{groove.CommandId}': {why}");
            // A later union can put material into the groove. Then the tongue has no room, or less than its gap.
            if (solids.Select(solid => PlanarBoolean.Intersect(solid, last)).FirstOrDefault(common => common is not null) is { } filled)
                return (null, DiagnosticCodes.TongueNoRoom, $"Another part of the body goes into the groove {part.Place(walk.Graph, TongueBlock.Centre(filled.Polygons.SelectMany(face => face.Vertices)))}.");
            thin = Walls(tongues, cuts, up, body, last, last);
        }

        return thin is { } found
            ? (null, DiagnosticCodes.TongueNoRoom, $"The wall {found.Side} the groove is thinner than {TonguePlace.Number(TongueShape.LeastWall)} mm {part?.Place(walk.Graph, found.Place) ?? TonguePlace.Text(frame, found.Place)}.")
            : (new(body, solids), null, null);
    }

    // Item 7: the wall above the tongue is full, inside the box of the body and of what a later cut leaves of it, and no part above the groove is thin. The wall at each side has its thickness or is not there: that side is open.
    private static (string Side, Vector3R Place)? Walls(List<TongueBlock> tongues, List<TongueBlock> cuts, (int Axis, int Sign) up, KernelSolid whole, KernelSolid above, KernelSolid beside)
    {
        static TongueBlock Box(KernelSolid solid) => solid.Polygons.SelectMany(face => face.Vertices).Select(point => new TongueBlock(point, point, Guid.Empty)).Aggregate((a, b) => a.Around(b));
        var grid = new TongueBlock.Grid(beside);
        TongueBlock[] boxes = [Box(whole), Box(above)];
        foreach (var (tongue, cut) in tongues.Zip(cuts))
        {
            var roof = cut.Beside(up.Axis, up.Sign, Wall, grid);
            var slab = tongue.To(up.Axis, up.Sign, roof.Side(up.Axis, up.Sign)).To(up.Axis, -up.Sign, roof.Side(up.Axis, -up.Sign));
            for (var axis = 0; axis < 3; axis++)
            {
                foreach (var sign in (int[])[1, -1])
                {
                    foreach (var side in boxes.Select(box => box.Side(axis, sign)))
                    {
                        if (axis != up.Axis && (slab.Side(axis, sign) - side).Sign == sign)
                            slab = slab.To(axis, sign, side);
                    }
                }
            }

            if (Thin(roof, above, up.Axis, up.Sign) is { } top)
                return ("above", top);
            // A block of the tongue that is not under the body has a slab with no size, and no roof to judge.
            var under = Enumerable.Range(0, 3).All(axis => (slab.Side(axis, 1) - slab.Side(axis, -1)).Sign > 0);
            if (under && PlanarBoolean.Subtract(slab.Solid(Guid.Empty), above) is { } open)
                return ("above", Thin(roof.To(up.Axis, -up.Sign, cut.Side(up.Axis, -up.Sign)), above, up.Axis, up.Sign) ?? TongueBlock.Centre(open.Polygons.SelectMany(face => face.Vertices)));
            for (var axis = 0; axis < 3; axis++)
            {
                foreach (var sign in (int[])[1, -1])
                {
                    if (axis != up.Axis && Thin(cut.Beside(axis, sign, Wall, grid), beside, axis, sign) is { } side)
                        return ("beside", side);
                }
            }
        }

        return null;
    }

    // The middle of a face that ends the material before the far side of the slab, or null when the wall is thick enough.
    private static Vector3R? Thin(TongueBlock slab, KernelSolid solid, int axis, int sign)
        => PlanarBoolean.Intersect(slab.Solid(Guid.Empty), solid)?.Polygons.FirstOrDefault(face => TongueBlock.On(face.Plane.Normal, axis).Sign == sign
            && face.Vertices.Any(point => TongueBlock.On(point, axis) != slab.Side(axis, sign))) is { } thin ? TongueBlock.Centre(thin.Vertices) : null;

    // Item 5: the middle of the range of the table for the size of the slot, which is the size of the tongue and the gap.
    private static Rational? Gap(string function, double size)
    {
        double? Middle(double at) => FitTable.Range(FitResults.ClassOf(function)!, at) is { } range ? (range.Minimum + range.Maximum) / 2 : null;
        return Middle(size) is { } first && Middle(size + first) is { } gap ? Rational.FromDouble(gap) : null;
    }

    // For each axis of the tongue, the axis of the other body that it follows, or null for a turn that is not a whole number of quarters.
    private static (int Axis, int Sign)[]? Ways(BodyPlacement placement)
    {
        var ways = new (int Axis, int Sign)[3];
        for (var axis = 0; axis < 3; axis++)
        {
            var (x, y, z) = Placements.Direction(placement, TongueBlock.Unit(axis)).ToDoubles();
            double[] parts = [x, y, z];
            var main = Array.FindIndex(parts, part => Math.Abs(part) > 0.5);
            if (main < 0 || Math.Abs(Math.Abs(parts[main]) - 1) > 1e-9 || parts.Where((part, at) => at != main && Math.Abs(part) > 1e-9).Any())
                return null;
            ways[axis] = (main, Math.Sign(parts[main]));
        }

        return ways;
    }

    private static string Back((int Axis, int Sign)[] ways, string name)
    {
        var (axis, sign) = LidShape.Axis(name);
        var from = Array.FindIndex(ways, way => way.Axis == axis);
        return $"{(ways[from].Sign == sign ? '+' : '-')}{"xyz"[from]}";
    }
}
