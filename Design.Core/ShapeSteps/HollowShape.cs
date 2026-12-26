using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Geometry;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;
using static System.FormattableString;

namespace Design.Core.ShapeSteps;

// ADR-0607 (row B4.1, TASK-1210) and ADR-0608 (row B4.2, TASK-1211): the two solids of a hollow, in the frame of the body. The result is Outer less
// Cutter for each value of keep. The cutter goes past each open face by the thickness, so no face of the two solids is on the plane of an opening.
// Space is the cutter on its real length, for the true curves and the true volume. Bar holds the two circles of a cylinder. Sharp has the radius of
// each round and of each arc that is a sharp corner on the other side of the wall.
internal sealed record HollowShape(HollowPart Outer, HollowPart Cutter, HollowPart Space, HollowShape.Circles? Bar, IReadOnlyList<double> Sharp)
{
    // The two sides of a hollow cylinder.
    internal sealed record Circles(FaceTag OuterTag, SideCurve Outer, FaceTag InnerTag, SideCurve Inner);

    // ADR-0607 item 5: a wall and a space under this length, in millimetres, are not made. A length under one part of 1e9 of the body, or of its
    // distance from the origin, is not made either: the numbers of the mesh cannot hold it.
    private const double Smallest = 0.001;
    private const double SmallestPart = 1e-9;

    private static readonly Guid OuterKey = new("6f0f5d0a-8f5b-4d0e-9a53-0c6b1f7e2b41");
    private static readonly Guid CutterKey = new("b2c9e7d4-3a61-4f27-8e15-7d40a9c35f82");

    // The body before the hollow: its sizes, its curve, its placement, and the round steps on its edges.
    private sealed record Body(KernelProjection.Placement Placed, Rational[] Sizes, double? Radius, Profile? Contour, IReadOnlyList<RoundEdgesCommand> Rounds)
    {
        public bool EndsOnly => Radius is not null || Contour is not null;

        // The element that the name of a face has on the solid.
        public string Element(string face) => Contour is null ? face : (face == "+z") == (Contour.Distance.Sign > 0) ? "end" : "start";
    }

    // ADR-0314 item 4: the elements of the open faces as the solid names them: the ends of a contour are "start" and "end".
    public static IEnumerable<string> Opened(HollowBodyCommand hollow, KernelWalk walk)
        => Read(walk, hollow.BodyId).Body is { } body ? hollow.OpenFaces.Split('|', StringSplitOptions.TrimEntries).Select(body.Element) : [];

    // The contour of an extrude on the exact frame of its datum.
    private sealed record Profile(HollowContour Contour, Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal, Rational Distance);

    // The shape, or the code and the reason of a refusal, from the steps of the body with their sizes in effect.
    public static (HollowShape? Shape, string? Code, string? Message) Of(HollowBodyCommand hollow, KernelWalk walk)
    {
        ArgumentNullException.ThrowIfNull(hollow);
        ArgumentNullException.ThrowIfNull(walk);
        // ADR-0607 item 4: the form comes before the values.
        (HollowShape?, string?, string?) Form(string reason) => (null, DiagnosticCodes.HollowForm, reason);
        (HollowShape?, string?, string?) Invalid(string reason) => (null, DiagnosticCodes.HollowInvalid, reason);
        var (body, form) = Read(walk, hollow.BodyId);
        if (body is null)
            return Form(form!);
        var names = hollow.OpenFaces.Split('|', StringSplitOptions.TrimEntries);
        if (body.EndsOnly && names.Contains("side"))
            return Form($"The side of {(body.Radius is null ? "a contour" : "a cylinder")} cannot be open: only its ends '+z' and '-z' can.");
        var least = Least(body);
        var inside = hollow.Keep == HollowBodyCommand.Inside;
        if (body.Rounds.Any(round => Rim(round, body, names) && (inside || !(hollow.Thickness - round.Radius >= least))))
            return Form("A round is on an edge of an open face, and the rim of the wall has no place for it. Undo the round, and take the edges of the open side out of the round before the hollow.");
        if (ValueFault(hollow, names, body, least) is { } wrong)
            return Invalid(wrong);

        var (none, wall) = (Rational.Zero, Rational.FromDouble(hollow.Thickness));
        var own = hollow.CommandId;
        var sharp = new List<double>();
        (HollowPart? Part, string? Fault) Side(Rational closed, Rational open, bool made)
        {
            var (part, fault, lost) = Made(body, names, closed, open, made ? own : null, least);
            sharp.AddRange(lost);
            return (part, fault);
        }

        var (outer, outerFault) = inside ? Side(wall, none, true) : Side(none, none, false);
        var (space, spaceFault) = inside ? Side(none, none, false) : Side(-wall, none, true);
        if (outer is null || space is null)
            return Invalid((outerFault ?? spaceFault)!);
        var (cutter, cutterFault, _) = inside ? Made(body, names, none, wall, null, least) : Made(body, names, -wall, wall, own, least);
        if (cutter is null)
            return Invalid(cutterFault!);
        if (!inside)
            outer = outer.OfBody(() => KernelProjection.Solid(walk, hollow.BodyId).Solid);
        var bar = body.Radius is null ? null : outer.Curves().Single() is var o && space.Curves().Single() is var i ? new Circles(o.Tag, o.Curve, i.Tag, i.Curve) : null;
        return (new HollowShape(outer, cutter, space, bar, [.. sharp.Distinct().Order()]), null, null);
    }

    // ADR-0608 item 6: the names of the curved faces with their true curves.
    public Dictionary<FaceTag, SideCurve> Curves()
    {
        var curves = new Dictionary<FaceTag, SideCurve>();
        foreach (var (tag, curve) in Outer.Curves().Concat(Space.Curves()))
            curves.TryAdd(tag, curve);
        return curves;
    }

    // ADR-0608 item 6: the true volume and centre of a body with a round or an arc, in the frame of the body, or null for a cylinder and for flat faces
    // only: a cylinder keeps the groups of CutMass, and the solid of the kernel is exact for flat faces.
    public (double Volume, Vector3R Centre)? Whole()
    {
        if (Bar is not null || !Outer.Curves().Concat(Space.Curves()).Any())
            return null;
        var (outer, space) = (Outer.Mass(), Space.Mass());
        var volume = outer.Volume - space.Volume;
        return (volume, (outer.Moment - space.Moment) * (Rational.One / Rational.FromDouble(volume)));
    }

    // ADR-0608 item 5: the warning about a round that is a sharp corner on the other side of the wall, or null.
    public Diagnostic? SharpCorner(double thickness) => Sharp.Count == 0 ? null : new Diagnostic(
        Severity.Warning, DiagnosticCodes.HollowSharpCorner,
        Invariant($"The radius of {string.Join(" mm and of ", Sharp.Select(radius => radius.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture)))} mm is not larger than the wall of {thickness} mm, so the corner on the other side of the wall is sharp. For a round corner there, take a radius larger than the wall."),
        Data: new Dictionary<string, object?> { ["radii"] = Sharp.ToList(), ["thickness"] = thickness });

    // The solid of the hollow in the owned kernel. The step keeps it for the two solids.
    public KernelSolid? Solid(Guid document, HollowBodyCommand hollow)
        => Outer.Solid is { } outer && Cutter.Solid is { } cutter ? KernelProjection.Boolean(document, hollow, outer, cutter) : null;

    // ADR-0607 item 6: the same subtract in the backend. The keys of the two solids come from the key of the result.
    public (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        if (backend.TryGet<IBooleanOps>() is not { } boolean)
            return (null, "the active backend does not implement IBooleanOps");
        var (outer, lacks) = Outer.Calls(backend);
        var (cutter, misses) = Cutter.Calls(backend);
        if (outer is null || cutter is null)
            return (null, lacks ?? misses);
        return (result =>
        {
            var (first, second) = (GeometryKeys.Derive(result, OuterKey), GeometryKeys.Derive(result, CutterKey));
            outer(first);
            cutter(second);
            boolean.Subtract(new BodyHandle(result), new BodyHandle(first), new BodyHandle(second));
        }, null);
    }

    // ADR-0608 item 1: the body of the handle: a box, a cylinder or an extrude, with moves, and with rounds on a box or an extrude. Else the reason.
    private static (Body? Body, string? Reason) Read(KernelWalk walk, Guid handle)
    {
        var rounds = new List<RoundEdgesCommand>();
        var placed = Placed(walk.Graph, handle, rounds);
        var other = $"Only a whole box, a whole cylinder or a whole extrude can become hollow, with moves and with rounds after it and no other step. The body '{handle}' is not one.";
        switch (placed?.Creator)
        {
            case CreateBoxCommand box:
                return (new Body(placed, [Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)], null, null, rounds), null);
            case CreateCylinderCommand cylinder when rounds.Count == 0:
                return (new Body(placed, [Rational.FromDouble(2 * cylinder.Radius), Rational.FromDouble(2 * cylinder.Radius), Rational.FromDouble(cylinder.Height)], cylinder.Radius, null, rounds), null);
            case ExtrudeCommand extrude:
                var state = walk.State(extrude);
                if (state.Sketch is not { } sketch || state.Distance == 0 || !double.IsFinite(state.Distance) || KernelProjection.ExactFrame(walk, sketch.DatumId) is not var (origin, u, v, n))
                    return (null, other);
                if (!SketchSolver.Status(sketch).Solved)
                    return (null, $"The sketch '{sketch.Id}' of the extrude '{extrude.CommandId}' is not solved.");
                var (contour, reason) = HollowContour.Read(sketch);
                if (contour is null)
                    return (null, reason);
                var distance = Rational.FromDouble(state.Distance);
                return (new Body(placed, [Rational.Zero, Rational.Zero, distance.Sign > 0 ? distance : -distance], null, new Profile(contour, origin, u, v, n, distance), rounds), null);
            default:
                return (null, other);
        }
    }

    // The first command of the body with its moves, as KernelProjection.PlacedOf gives it, past the round steps, which it collects. An extrude must be the
    // first step itself: a copy of a contour is not read.
    private static KernelProjection.Placement? Placed(FeatureGraph graph, Guid handle, List<RoundEdgesCommand> rounds)
        => DeepWalk.Step((graph, handle, rounds), static at => First(at.graph, at.handle, at.rounds));

    private static KernelProjection.Placement? First(FeatureGraph graph, Guid handle, List<RoundEdgesCommand> rounds)
    {
        if (graph.Step(handle) is not { } step)
            return null;
        // ADR-0609 item 3: a removed step leaves the body as it was.
        if (step.Skips is { } same)
            return Placed(graph, same, rounds);
        if (step.Command is RoundEdgesCommand round)
        {
            var before = Placed(graph, round.BodyId, rounds);
            rounds.Add(round);
            return before;
        }

        if (step is MoveStep move)
            return move.After(graph, Placed(graph, step.Operands[0], rounds));
        return step.Placed(graph, handle) is { } placed && (placed.Creator is not ExtrudeCommand || step is ExtrudeStep) ? placed : null;
    }

    // True when the step rounds an edge of an open face.
    private static bool Rim(RoundEdgesCommand round, Body body, string[] open)
        => EdgeName.Read(round.Edges).Edges.Any(edge => Opens(edge, body, open));

    // An edge of an open face has no corner on the other side of the wall.
    private static bool Opens(EdgeName edge, Body body, string[] open)
        => new[] { edge.First, edge.Second }.Any(face => face.Feature == body.Placed.Creator.CommandId && open.Any(name => body.Element(name) == face.Element));

    // One solid: each closed face at a distance outside the face of the body, and each open face at another one. Each radius of the body is larger by the
    // distance of the closed faces. Lost has the radius of the body for each round and each arc that is gone.
    private static (HollowPart? Part, string? Fault, IReadOnlyList<double> Lost) Made(Body body, string[] names, Rational closed, Rational open, Guid? own, double least)
    {
        Rational Past(string face) => names.Contains(face) ? open : closed;
        var (creator, none) = (body.Placed.Creator.CommandId, Rational.Zero);
        var more = closed.ToDouble();
        var (top, bottom) = (Past("+z"), Past("-z"));
        var lost = new List<double>();
        KernelSolid sharp;
        double volume;
        Vector3R centre;
        var curves = new Dictionary<FaceTag, SideCurve>();
        Func<IGeometryBackend, (Action<BodyHandle>?, string?)> make;
        if (body.Contour is { } profile)
        {
            var sketch = profile.Contour.Sketch;
            if (more != 0)
            {
                var (moved, gone, fault) = profile.Contour.Offset(more, least);
                if (moved is null)
                    return (null, fault, []);
                (sketch, lost) = (moved, [.. gone]);
            }

            if (SketchProfile.FindWithItems(sketch).Loop is not { } loop || MeasureCurve.Profile(sketch) is not var (area, cx, cy))
                return (null, "The contour has no area.", []);
            var forward = profile.Distance.Sign > 0;
            var (u, v, n) = (body.Placed.Direction(profile.U), body.Placed.Direction(profile.V), body.Placed.Direction(profile.Normal));
            var from = forward ? -bottom : top;
            var origin = body.Placed.Point(profile.Origin) + (n * from);
            var distance = profile.Distance + (forward ? top + bottom : -(top + bottom));
            sharp = KernelSolid.Extrude(creator, [.. loop.Select(vertex => new ProfileVertex(Rational.FromDouble(vertex.X), Rational.FromDouble(vertex.Y), vertex.Item))], origin, u, v, n, distance);
            Vector3R At(double x, double y) => origin + (u * Rational.FromDouble(x)) + (v * Rational.FromDouble(y));
            volume = area * Math.Abs((u.Cross(v).Dot(n) * distance).ToDouble());
            centre = At(cx, cy) + (n * (distance / 2));
            var points = sketch.Points.ToDictionary(point => point.Id);
            foreach (var circle in sketch.Circles)
                curves[new FaceTag(creator, "side", circle.Id)] = new(SideCurveKind.Cylinder, At(points[circle.Center].X, points[circle.Center].Y), n * distance, Rational.FromDouble(circle.Radius));
            foreach (var arc in sketch.Arcs)
            {
                var (c, s) = (points[arc.Center], points[arc.Start]);
                var (dx, dy) = (s.X - c.X, s.Y - c.Y);
                curves[new FaceTag(creator, "side", arc.Id)] = new(SideCurveKind.Cylinder, At(c.X, c.Y), n * distance, Rational.FromDouble(Math.Sqrt((dx * dx) + (dy * dy))), IsArc: true);
            }

            var low = forward ? origin : origin + (n * distance);
            var parameters = new ExtrudeParameters([.. loop.Select(vertex => (vertex.X, vertex.Y))], (forward ? distance : -distance).ToDouble(), low.ToDoubles(), u.ToDoubles(), v.ToDoubles(), n.ToDoubles());
            make = backend => backend.TryGet<IExtrudeOps>() is { } ops ? (handle => ops.Extrude(handle, parameters), null) : (null, "the active backend does not implement IExtrudeOps");
        }
        else
        {
            var half = body.Sizes[2] / 2;
            Vector3R middle;
            if (body.Radius is { } radius)
            {
                var (size, height) = (radius + more, body.Sizes[2] + top + bottom);
                middle = new Vector3R(none, none, (top - bottom) / 2);
                sharp = KernelSolid.Cylinder(creator, CylinderStep.Circle(size), height);
                volume = Math.PI * size * size * height.ToDouble();
                curves[new FaceTag(creator, "side")] = new(SideCurveKind.Cylinder, body.Placed.Point(new(none, none, -half - bottom)), body.Placed.Direction(new(none, none, height)), Rational.FromDouble(size));
            }
            else
            {
                Rational[] high = [Past("+x"), Past("+y"), top], low = [Past("-x"), Past("-y"), bottom];
                Rational Size(int axis) => body.Sizes[axis] + low[axis] + high[axis];
                middle = new Vector3R((high[0] - low[0]) / 2, (high[1] - low[1]) / 2, (high[2] - low[2]) / 2);
                sharp = KernelSolid.Box(creator, Size(0), Size(1), Size(2));
                volume = (Size(0) * Size(1) * Size(2)).ToDouble();
            }

            centre = body.Placed.Point(middle);
            var solid = sharp = Moved(sharp.Translate(middle), body.Placed);
            make = backend => backend.TryGet<ISolidMeshOps>() is not { } ops ? (null, "the active backend does not implement ISolidMeshOps") : (handle =>
            {
                var (positions, triangles) = Mesh(solid);
                ops.CreateSolid(handle, positions, triangles);
            }, null);
        }

        // ADR-0608 item 4: the edges have their names on the body with sharp edges, and each solid has its own.
        var rounds = new List<HollowPart.Round>();
        foreach (var round in body.Rounds)
        {
            var size = more == 0 ? round.Radius : round.Radius + more;
            if (size <= least * 1e-6)
            {
                if (EdgeName.Read(round.Edges).Edges.Any(edge => !Opens(edge, body, names)))
                    lost.Add(round.Radius);
                continue;
            }

            if (size < least)
                return (null, Invariant($"The round of {round.Radius} mm leaves a radius under {least} mm on the other side of the wall."), []);
            var section = new RoundSection(size);
            // An extrude can have a side that becomes shorter on the other side of the wall, so the law of a round is read again there.
            Func<FaceTag, Rational?>? law = body.Contour is null || more == 0 ? null : tag => curves.TryGetValue(tag, out var curve) ? curve.Radius * EdgeCut.Bulge : null;
            var (edges, _, message) = EdgeCut.Edges(round.Edges, section, sharp, law);
            if (edges is null)
                return (null, $"The round of the step '{round.CommandId}' has no place on the other side of the wall. {message}", []);
            rounds.Add(new HollowPart.Round(round.CommandId, edges, size));
        }

        return (new HollowPart(sharp, rounds, own, volume, centre, curves, make), null, lost);
    }

    // ADR-0616 item 2: the box of the handle with its map, or null for a body that is not a whole box or that has a round.
    internal static KernelProjection.Placement? WholeBox(FeatureGraph graph, Guid handle)
    {
        var rounds = new List<RoundEdgesCommand>();
        return Placed(graph, handle, rounds) is { Creator: CreateBoxCommand } placed && rounds.Count == 0 ? placed : null;
    }

    // Each face of a box and of a cylinder is convex, and two faces share whole edges, so a fan of each face gives a closed mesh.
    internal static (double[] Positions, int[] Triangles) Mesh(KernelSolid solid)
    {
        var numbers = new Dictionary<Vector3R, int>();
        int Number(Vector3R corner) => numbers.TryGetValue(corner, out var known) ? known : numbers[corner] = numbers.Count;
        List<int> triangles = [];
        foreach (var polygon in solid.Polygons)
        {
            var corners = polygon.Vertices.Select(Number).ToList();
            for (var i = 1; i + 1 < corners.Count; i++)
                triangles.AddRange([corners[0], corners[i], corners[i + 1]]);
        }

        return ([.. numbers.OrderBy(pair => pair.Value).Select(pair => pair.Key.ToDoubles()).SelectMany(point => new[] { point.X, point.Y, point.Z })], [.. triangles]);
    }

    private static double Least(Body body)
    {
        var at = (body.Contour is { } contour ? body.Placed.Point(contour.Origin) : body.Placed.Offset).ToDoubles();
        var largest = new[] { body.Sizes.Max(size => size.ToDouble()), body.Contour?.Contour.Largest ?? 0, Math.Abs(at.X), Math.Abs(at.Y), Math.Abs(at.Z) }.Max();
        return Math.Max(Smallest, SmallestPart * largest);
    }

    // The same law for a box with its map.
    internal static double Least(Rational[] sizes, KernelProjection.Placement placed) => Least(new Body(placed, sizes, null, null, []));

    // ADR-0607 item 5: the reason that the values give no hollow body, or null.
    private static string? ValueFault(HollowBodyCommand hollow, string[] names, Body body, double least)
    {
        if (!(double.IsFinite(hollow.Thickness) && hollow.Thickness > 0))
            return "The thickness must be a finite number of millimetres greater than zero.";
        if (hollow.Keep is not (HollowBodyCommand.Inside or HollowBodyCommand.Outside))
            return $"The value '{hollow.Keep}' of keep is not known; the values are 'inside' and 'outside'.";
        string[] faces = body.EndsOnly ? ["+z", "-z"] : ["+x", "-x", "+y", "-y", "+z", "-z"];
        if (names is [""])
            return "One face at least must be open: a closed space is not made.";
        if (names.FirstOrDefault(name => !faces.Contains(name)) is { } unknown)
            return $"The body has no face '{unknown}' that can be open; the names are {string.Join(", ", faces)}, with '|' between two names.";
        if (names.Distinct().Count() != names.Length)
            return "The list of the open faces names one face two times.";
        var closed = faces.Except(names).ToList();
        if (closed.Count == 0 && !body.EndsOnly)
            return "Each face is open, so no wall stays.";
        if (!body.EndsOnly && closed.Count == 2 && closed[0][1] == closed[1][1])
            return $"Only the faces {closed[0]} and {closed[1]} are closed, so two walls stay with nothing between them: this is two parts and not one body.";

        if (hollow.Thickness < least)
            return Invariant($"The thickness {hollow.Thickness} mm is under the smallest wall of {least} mm.");
        if (hollow.Keep == HollowBodyCommand.Inside)
            return null;
        var wall = Rational.FromDouble(hollow.Thickness);
        // The walls of a contour have their own check (HollowContour.Offset).
        for (var axis = body.Contour is null ? 0 : 2; axis < 3; axis++)
        {
            var name = "xyz"[axis];
            var walls = body.EndsOnly && axis < 2 ? 2 : closed.Count(face => face[1] == name);
            var space = (body.Sizes[axis] - (wall * Rational.FromDouble(walls))).ToDouble();
            if (space < least)
                return Invariant($"The walls of {hollow.Thickness} mm leave no space along {name}: {space:0.######} mm, and the smallest space is {least} mm.");
        }

        return null;
    }

    internal static KernelSolid Moved(KernelSolid solid, KernelProjection.Placement placed)
    {
        var still = KernelProjection.Placement.At(placed.Creator);
        return (placed with { Offset = still.Offset } == still ? solid : solid.Rotate(placed.X, placed.Y, placed.Z)).Translate(placed.Offset);
    }
}
