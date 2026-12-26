using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

internal sealed class ExtrudeStep(ExtrudeCommand extrude) : FirstStep(extrude)
{
    // ADR-0051 item 1: the names of the faces.
    private static readonly IReadOnlyList<string> Faces = ["start", "end", "side"];

    // ADR-0052 item 1: the names of the edges and the vertices of an extrude. Each one takes an itemId:
    // a line for startEdge and endEdge, and a point for the others.
    private static readonly IReadOnlyList<string> Edges = ["startEdge", "endEdge", "sideEdge"];

    private static readonly IReadOnlyList<string> Vertices = ["startVertex", "endVertex"];

    // The smallest positive normal double, 2^-1022. A smaller positive value is subnormal and has fewer bits (E130).
    private const double SmallestNormal = 2.2250738585072014E-308;

    public override ExtrudeCommand? Profile => extrude;

    // The distance of an extrude is a value of its sketch for a client (GetExtrudes), not a size here.
    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => null;

    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var input = run.Input(extrude);
        if (input.Sketch is null)
            return (handle, false, $"the sketch '{extrude.SketchId}' of the extrude '{handle}' is not live");
        var (parameters, reason) = run.Parameters(input);
        if (parameters is not { } next)
            return (handle, false, $"the extrude '{handle}': {reason}");
        if (run.Backend.TryGet<IExtrudeOps>() is not { } ops)
            return (handle, false, "the active backend does not implement IExtrudeOps");
        return Regeneration.Solids.Call(handle, key, () => ops.Extrude(new BodyHandle(key), next));
    }

    // ADR-0058 item 2: the profile of the sketch in the state, with the item of each side, on the frame of its datum, by the
    // distance in the state. The distance keeps its sign, so the start face is on the plane of the sketch, as ADR-0051
    // item 1 says.
    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var state = walk.State(extrude);
        if (state.Sketch is not { } sketch)
            return (null, $"The sketch '{extrude.SketchId}' of the Extrude '{extrude.CommandId}' is not in the Document.");
        if (!SketchSolver.Status(sketch).Solved)
            return (null, $"The sketch '{sketch.Id}' is not solved.");
        var (loop, reason) = SketchProfile.FindWithItems(sketch);
        if (loop is null)
            return (null, reason);
        if (KernelProjection.ExactFrame(walk, sketch.DatumId) is not { } frame)
            return (null, $"The datum '{sketch.DatumId}' of the sketch '{sketch.Id}' is not in the Document.");
        var distance = state.Distance;
        if (distance == 0 || !double.IsFinite(distance))
            return (null, $"The Extrude '{extrude.CommandId}' has the distance {distance}.");

        var profile = loop.Select(vertex => new ProfileVertex(Rational.FromDouble(vertex.X), Rational.FromDouble(vertex.Y), vertex.Item)).ToList();
        return (KernelSolid.Extrude(
            extrude.CommandId,
            profile,
            frame.Origin,
            frame.U,
            frame.V,
            frame.Normal,
            Rational.FromDouble(distance)), null);
    }

    // ADR-0143 item 1: each circle and each arc of the sketch of an extrude is a cylinder: its centre on the exact frame of
    // the datum, the axis along the normal by the distance in effect, and the radius of the circle, or of the arc from its
    // centre to its start.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
    {
        var state = walk.State(extrude);
        if (state.Sketch is not { } sketch || KernelProjection.ExactFrame(walk, sketch.DatumId) is not var (origin, u, v, n)
            || state.Distance == 0 || !double.IsFinite(state.Distance))
            return [];
        var axis = n * Rational.FromDouble(state.Distance);
        var points = sketch.Points.ToDictionary(point => point.Id);
        Vector3R At(SketchPoint p) => origin + (u * Rational.FromDouble(p.X)) + (v * Rational.FromDouble(p.Y));
        var curves = new Dictionary<FaceTag, SideCurve>();
        foreach (var circle in sketch.Circles)
        {
            if (points.TryGetValue(circle.Center, out var c))
                curves[new FaceTag(extrude.CommandId, "side", circle.Id)] = new(SideCurveKind.Cylinder, At(c), axis, Rational.FromDouble(circle.Radius));
        }

        foreach (var arc in sketch.Arcs)
        {
            if (points.TryGetValue(arc.Center, out var c) && points.TryGetValue(arc.Start, out var s))
            {
                var (dx, dy) = (s.X - c.X, s.Y - c.Y);
                curves[new FaceTag(extrude.CommandId, "side", arc.Id)] = new(SideCurveKind.Cylinder, At(c), axis, Rational.FromDouble(Math.Sqrt((dx * dx) + (dy * dy))), IsArc: true);
            }
        }

        return curves;
    }

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => KernelProjection.Placement.At(extrude);

    public override string? FaceForm(DatumReference reference)
        => !Faces.Contains(reference.Element)
            ? $"The element '{reference.Element}' is not a face of an extrude; the faces are {string.Join(", ", Faces)}. An edge or a vertex is a reference of a sketch (AddSketchReference, ADR-0052)."
            : reference.Element == "side" && reference.ItemId is null ? "The element 'side' needs the itemId of a line of the sketch of the extrude."
            : reference.Element != "side" && reference.ItemId is not null ? $"The element '{reference.Element}' takes no itemId."
            : null;

    // ADR-0051 item 3: the faces of an extrude of a sketch on the frame (O, U, V, N) by the distance d.
    public override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> stateOf, Func<Guid, DatumFrame?> frameOf)
    {
        var state = stateOf(extrude);
        if (state.Sketch is not { } sketch)
            return (null, $"The sketch '{extrude.SketchId}' of the extrude '{extrude.CommandId}' is not live.");
        if (frameOf(sketch.DatumId) is not { } frame)
            return (null, $"The datum '{sketch.DatumId}' of the sketch '{sketch.Id}' does not exist.");
        var (parameters, reason) = ExtrudeProfile.Parameters(sketch, state.Distance, frame);
        if (parameters is not { } profile)
            return (null, $"The profile of the extrude '{extrude.CommandId}' does not resolve: {reason}");

        var (o, u, v, n, d) = (frame.Origin, frame.U, frame.V, frame.Normal, state.Distance);
        switch (reference.Element)
        {
            case "start":
                return (d > 0 ? new DatumFrame(o, u, DatumResolver.Negative(v), DatumResolver.Negative(n)) : frame, null);
            case "end":
            {
                var top = new DatumPoint(o.X + (d * n.X), o.Y + (d * n.Y), o.Z + (d * n.Z));
                return (d > 0 ? new DatumFrame(top, u, v, n) : new DatumFrame(top, u, DatumResolver.Negative(v), DatumResolver.Negative(n)), null);
            }
        }

        var (ends, sideReason) = DatumResolver.SideEnds(extrude, sketch, reference, profile);
        if (ends is not var (p, q))
            return (null, sideReason);

        var (tx, ty) = (q.X - p.X, q.Y - p.Y);
        var length = Math.Sqrt((tx * tx) + (ty * ty));

        // Finding E125: the square of a very short or very long side underflows to 0 or overflows. Then the root
        // takes tx and ty over the larger of their magnitudes, as a calibration does (E123). Finding E130 of the second
        // codebase review of 2026-11-03 (TASK-0177): a sum of the squares that is subnormal but not 0 loses bits, and a
        // side of 3e-162 gave axes of the length 0.954; such a side scales too. Each side whose sum is a normal double
        // keeps the bits of v0.167.
        var along = new DatumAxis(((tx * u.X) + (ty * v.X)) / length, ((tx * u.Y) + (ty * v.Y)) / length, ((tx * u.Z) + (ty * v.Z)) / length);
        if (((tx * tx) + (ty * ty) < SmallestNormal || double.IsPositiveInfinity(length)) && double.IsFinite(tx) && double.IsFinite(ty) && (tx != 0 || ty != 0))
        {
            // Finding E131 of the codebase review of 2026-11-05 (TASK-0182): the scaled length is subnormal when both
            // components are, and tx and ty over it kept their error, so a diagonal side of 5e-324 gave an axis of the
            // length 1.414. The axis comes from the scaled components and their own root, which are normal.
            var larger = Math.Max(Math.Abs(tx), Math.Abs(ty));
            var (sx, sy) = (tx / larger, ty / larger);
            var root = Math.Sqrt((sx * sx) + (sy * sy));
            along = new DatumAxis(((sx * u.X) + (sy * v.X)) / root, ((sx * u.Y) + (sy * v.Y)) / root, ((sx * u.Z) + (sy * v.Z)) / root);
        }
        var origin = new DatumPoint(o.X + (p.X * u.X) + (p.Y * v.X), o.Y + (p.X * u.Y) + (p.Y * v.Y), o.Z + (p.X * u.Z) + (p.Y * v.Z));
        return (new DatumFrame(origin, along, n, DatumResolver.Cross(along, n)), null);
    }

    // Finding E200 of the codebase review of 2026-11-10 (TASK-0338): the start, the end or a side of an extrude, from the exact frame of its
    // sketch, as Face gives it in doubles. The axis along a side is the exact direction of the side over its length in doubles, so it lies in
    // the exact plane of the side and has the length 1 within the rounding; a sketch on that side keeps its sizes.
    public override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face)
    {
        var state = walk.State(extrude);
        if (state.Sketch is not { } sketch || KernelProjection.ExactFrame(walk, sketch.DatumId) is not var (o, u, v, n)
            || walk.FrameOf(sketch.DatumId) is not { } stored || ExtrudeProfile.Parameters(sketch, state.Distance, stored).Parameters is not { } profile)
            return null;
        var d = Rational.FromDouble(state.Distance);
        var forward = state.Distance > 0;
        switch (reference.Element)
        {
            case "start":
                return forward ? (o, u, -v, -n) : (o, u, v, n);
            case "end":
                var top = o + (n * d);
                return forward ? (top, u, v, n) : (top, u, -v, -n);
        }

        if (DatumResolver.SideEnds(extrude, sketch, reference, profile).Ends is not var (from, to))
            return null;
        var (px, py, qx, qy) = (Rational.FromDouble(from.X), Rational.FromDouble(from.Y), Rational.FromDouble(to.X), Rational.FromDouble(to.Y));
        var (tx, ty) = (to.X - from.X, to.Y - from.Y);
        var length = Math.Sqrt((tx * tx) + (ty * ty));
        if (!(length > 0) || !double.IsFinite(length))
            return null;
        var along = ((u * (qx - px)) + (v * (qy - py))) * Rational.FromDouble(1 / length);
        return (o + (u * px) + (v * py), along, n, along.Cross(n));
    }

    public override string? PointForm(DatumReference reference)
        => !Edges.Contains(reference.Element) && !Vertices.Contains(reference.Element)
            ? $"The element '{reference.Element}' is not an edge or a vertex of an extrude; they are {string.Join(", ", Edges.Concat(Vertices))}. A face is a datum (CreateDatum, ADR-0051)."
            : reference.ItemId is null
                ? $"The element '{reference.Element}' needs the itemId of {(reference.Element is "startEdge" or "endEdge" ? "a line" : "a point")} of the profile of the extrude."
                : null;

    // ADR-0052 item 1: the points of an edge or a vertex of an extrude, in the space of the Document,
    // before the moves of its chain. A line of a reference is not a line of the profile (item 6).
    public override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> stateOf, Func<Guid, DatumFrame?> frameOf)
    {
        var state = stateOf(extrude);
        if (state.Sketch is not { } sketch)
            return (null, $"The sketch '{extrude.SketchId}' of the extrude '{extrude.CommandId}' is not live.");
        if (frameOf(sketch.DatumId) is not { } frame)
            return (null, $"The datum '{sketch.DatumId}' of the sketch '{sketch.Id}' does not exist.");
        var (parameters, reason) = ExtrudeProfile.Parameters(sketch, state.Distance, frame);
        if (parameters is null)
            return (null, $"The profile of the extrude '{extrude.CommandId}' does not resolve: {reason}");

        var (o, u, v, n, d) = (frame.Origin, frame.U, frame.V, frame.Normal, state.Distance);
        DatumPoint World(SketchPoint p, double h)
            => new(o.X + (p.X * u.X) + (p.Y * v.X) + (h * n.X), o.Y + (p.X * u.Y) + (p.Y * v.Y) + (h * n.Y), o.Z + (p.X * u.Z) + (p.Y * v.Z) + (h * n.Z));
        var construction = sketch.References.Select(item => item.Line).OfType<Guid>().ToHashSet();
        var item = reference.ItemId;

        if (reference.Element is "startEdge" or "endEdge")
        {
            if (sketch.Arcs.Any(arc => arc.Id == item))
                return (null, $"The arc '{item}' is a curved edge, which waits for K5.");
            if (sketch.Lines.FirstOrDefault(line => line.Id == item && !construction.Contains(line.Id)) is not { } line)
                return (null, $"The item '{item}' is not a line of the profile of the extrude '{extrude.CommandId}'.");
            var h = reference.Element == "endEdge" ? d : 0;
            return ([World(SketchModel.Point(sketch, line.Start), h), World(SketchModel.Point(sketch, line.End), h)], null);
        }

        // A vertex of the profile is an end of a line of the profile or of an arc.
        var vertex = sketch.Lines.Where(line => !construction.Contains(line.Id)).Any(line => line.Start == item || line.End == item)
            || sketch.Arcs.Any(arc => arc.Start == item || arc.End == item);
        if (!vertex)
            return (null, $"The item '{item}' is not a vertex of the profile of the extrude '{extrude.CommandId}'.");
        var point = SketchModel.Point(sketch, item!.Value);
        return reference.Element switch
        {
            "sideEdge" => ([World(point, 0), World(point, d)], null),
            "endVertex" => ([World(point, d)], null),
            _ => ([World(point, 0)], null),
        };
    }

    // ADR-0180 item 10: the area of the profile times the height of the extrude along its normal, and the centre of the profile at
    // half the height. The height is the exact product (u × v) · n d of the frame of the kernel, so a frame whose vectors are
    // not exactly of length 1 gives the volume of the solid that the kernel builds on it. A sketch of lines only gives null:
    // its exact solid has no curve.
    public override (double Volume, Vector3R Centre)? Mass(Document document)
    {
        if (KernelProjection.ExtrudeDesign(document, extrude) is not var (sketch, origin, u, v, n, distance)
            || (sketch.Arcs.Count == 0 && sketch.Circles.Count == 0) || MeasureCurve.Profile(sketch) is not var (area, cx, cy))
            return null;
        var height = u.Cross(v).Dot(n) * distance;
        var centre = origin + (u * Rational.FromDouble(cx)) + (v * Rational.FromDouble(cy)) + (n * (distance / 2));
        return (area * Math.Abs(height.ToDouble()), centre);
    }

    // ADR-0180 item 17: the side of a circle is a whole turn, and the side of an arc is a part of a turn.
    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed)
    {
        if (SketchModel.Find(document, extrude.SketchId)?.Circles.Any(circle => circle.Id == tag.Item) == true)
            return (null, null);
        return arcs && ArcOf(document, tag.Item, placed) is { } arc ? (arc, null) : (null, "it is the side of an arc, a part of a turn");
    }

    // Item 17: the sector of the arc of the sketch of an extrude, on the exact frame of the kernel, moved and turned with
    // the body. The arc of a sketch turns counter-clockwise in the frame (u, v), so its normal is u × v.
    private MeasureCurve.Sector? ArcOf(Document document, Guid? item, KernelProjection.Placement placed)
    {
        if (KernelProjection.ExtrudeDesign(document, extrude) is not var (sketch, _, u, v, _, _)
            || sketch.Arcs.FirstOrDefault(arc => arc.Id == item) is not { } arc)
            return null;
        var position = sketch.Points.ToDictionary(point => point.Id);
        if (!position.TryGetValue(arc.Center, out var c) || !position.TryGetValue(arc.Start, out var s) || !position.TryGetValue(arc.End, out var e))
            return null;
        Vector3R Direction(SketchPoint p)
            => placed.Direction((u * (Rational.FromDouble(p.X) - Rational.FromDouble(c.X))) + (v * (Rational.FromDouble(p.Y) - Rational.FromDouble(c.Y))));
        return new MeasureCurve.Sector(Direction(s), Direction(e), placed.Direction(u).Cross(placed.Direction(v)));
    }

    // ADR-0180 item 14: an extrude of one circle is a cylinder.
    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve)
        => KernelProjection.ExtrudeDesign(document, extrude) is var (sketch, _, _, _, _, _)
            && sketch.Circles.Count == 1 && sketch.Arcs.Count == 0 && sketch.Lines.Count == 0 && curve is not null
            ? new CutMass.Tool(curve.Base, curve.Axis, curve.Radius, CutMass.Kind.Cylinder, extrude.CommandId, tag!)
            : null;
}
