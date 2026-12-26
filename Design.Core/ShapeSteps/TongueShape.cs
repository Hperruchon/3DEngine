using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0315 items 2 to 4 (row B5.12, TASK-0693): the blocks of a tongue on the rim of a body, in the frame of the body. The rim is the one plane that
// the edges share, and Up is the direction out of it. Each value comes from + - * / on exact numbers.
internal sealed record TongueShape(IReadOnlyList<TongueBlock> Blocks, (int Axis, int Sign) Up, Rational Rim)
{
    // The least wall that a printer makes well: two lines of a nozzle of 0.4 mm.
    public const double LeastWall = 0.8;

    private static readonly Rational Foot = Rational.FromDouble(LeastWall);

    private sealed record Line(SquareEdge Edge, (int Axis, int Sign) Along, (int Axis, int Sign) Inward, (int Axis, int Sign) Up);

    // With atEnd, the foot is also judged on the body after its later cuts.
    public static (TongueShape? Shape, string? Code, string? Message) Of(KernelWalk walk, AddTongueCommand tongue, bool atEnd = false)
    {
        static (TongueShape?, string?, string?) Invalid(string message) => (null, DiagnosticCodes.TongueInvalid, message);
        if (!(double.IsFinite(tongue.Thickness) && tongue.Thickness >= LeastWall))
            return Invalid($"The thickness of a tongue is a finite number of at least {LeastWall} mm.");
        if (!(double.IsFinite(tongue.Height) && tongue.Height >= CutSection.LeastSize))
            return Invalid("The height of a tongue is a finite number of at least 0.001 mm.");
        var (names, fault) = EdgeName.Read(tongue.Edges);
        if (fault is not null)
            return Invalid(fault);
        var (solid, reason) = KernelProjection.Solid(walk, tongue.BodyId);
        if (solid is null)
            return (null, DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body '{tongue.BodyId}': {reason}");

        List<(Line First, Line Second)> pairs = [];
        foreach (var name in names)
        {
            var (edge, missing) = SquareEdge.Find(solid, name);
            if (edge is null)
                return Invalid(missing!);
            if (Axis(edge.Along) is not { } along || Axis(edge.In1) is not { } in1 || Axis(edge.In2) is not { } in2 || edge.In2.Dot(edge.First.Normal).Sign >= 0)
                return Invalid($"The edge '{name}' takes no tongue: it must be an outer square edge along an axis of the body.");
            pairs.Add((new(edge, along, in1, (in2.Axis, -in2.Sign)), new(edge, along, in2, (in1.Axis, -in1.Sign))));
        }

        if (RimOf(solid, pairs) is not { } lines)
            return Invalid(pairs.Count == 1
                ? "The two faces of the edge have the same width, so the edge does not say which one takes the tongue. Name a second edge of that face."
                : "The edges are not all on one flat face, so they have no common rim.");

        var grid = new TongueBlock.Grid(solid);
        var up = lines[0].Up;
        var rim = TongueBlock.On(lines[0].Edge.Start, up.Axis);
        var (thickness, height) = (Rational.FromDouble(tongue.Thickness), Rational.FromDouble(tongue.Height));
        List<TongueBlock> blocks = [.. lines.Select(line => Block(line, lines, thickness, height).Snapped(grid))];

        // Item 4: the whole foot of the tongue stands on material, and the place above it is free.
        var frame = walk.Graph.Placement(tongue.BodyId, walk.Graph.Order(tongue.CommandId));
        var part = atEnd ? PartEnd.Of(walk.Graph, tongue) : null;
        var (end, why) = part?.Solid(walk) ?? (solid, null);
        if (end is null)
            return (null, DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body of the tongue '{tongue.CommandId}': {why}");
        foreach (var block in blocks)
        {
            var foot = block.Beside(up.Axis, -up.Sign, Foot, grid).Solid(Guid.Empty);
            var first = PlanarBoolean.Subtract(foot, solid);
            if ((first ?? PlanarBoolean.Subtract(foot, end)) is { } open)
            {
                var centre = TongueBlock.Centre(open.Polygons.SelectMany(face => face.Vertices));
                centre += TongueBlock.Unit(up.Axis) * (rim - TongueBlock.On(centre, up.Axis));
                return (null, DiagnosticCodes.TongueNoRoom, $"The wall is too thin for a tongue of {TonguePlace.Number(tongue.Thickness)} mm: it has no material under it {(first is null && part is not null ? part.Place(walk.Graph, centre) : TonguePlace.Text(frame, centre))}.");
            }

            if (PlanarBoolean.Intersect(block.Solid(Guid.Empty), solid) is { } full)
                return (null, DiagnosticCodes.TongueNoRoom, $"The body has material where the tongue goes, {TonguePlace.Text(frame, TongueBlock.Centre(full.Polygons.SelectMany(face => face.Vertices)))}.");
        }

        return (new(blocks, up, rim), null, null);
    }

    // The reason why a new size of the tongue is refused, in the part of the tongue or in the part of a groove, or no code. Unjudged holds the later steps
    // that the check cannot follow. A stored command opens without the judgement of the later steps, as it did before finding E308.
    public static (string? Code, string? Message, IReadOnlyList<Command> Unjudged) Resized(Document document, SetTongueCommand set)
    {
        var list = FeatureList.Of(document);
        if (list.Step(set.TongueId)?.Edited(set) is not AddTongueCommand edited)
            return (null, null, []);
        var (walk, live) = (KernelWalk.Of(document), !SketchResults.ApplyingEntry.Value);
        walk = walk with { Graph = walk.Graph.With(edited) };
        var (_, code, message) = Of(walk, edited, live);
        List<CutTongueGrooveCommand> grooves = [.. list.Steps.OfType<CutTongueGrooveCommand>().Where(groove => groove.TongueId == set.TongueId)];
        foreach (var groove in grooves.TakeWhile(_ => code is null))
            (_, code, message) = GrooveShape.Of(walk, groove, live);
        return (code, message, live ? [.. grooves.Prepend<Command>(edited).Select(step => PartEnd.Of(walk.Graph, step).Stop).OfType<Command>()] : []);
    }

    // The solid of the tongue, with the identifier of its step.
    public IReadOnlyList<KernelSolid> Solids(Guid tongue) => [.. Blocks.Select(block => block.Solid(tongue))];

    // Item 2: the lines on the rim. One edge has two faces, and its rim is the narrower one: the top of a wall and not its side.
    private static List<Line>? RimOf(KernelSolid solid, List<(Line First, Line Second)> pairs)
    {
        if (pairs.Count == 1)
        {
            var (first, second) = pairs[0];
            var (a, b) = (Width(solid, first, first.Edge.Name.First), Width(solid, second, second.Edge.Name.Second));
            return a == b ? null : [a < b ? first : second];
        }

        List<List<Line>> rims = [];
        foreach (var rim in new[] { pairs[0].First, pairs[0].Second })
        {
            bool On(Line line) => line.Up == rim.Up && TongueBlock.On(line.Edge.Start, rim.Up.Axis) == TongueBlock.On(rim.Edge.Start, rim.Up.Axis);
            if (pairs.TrueForAll(pair => On(pair.First) || On(pair.Second)))
                rims.Add([.. pairs.Select(pair => On(pair.First) ? pair.First : pair.Second)]);
        }

        return rims.Count == 1 ? rims[0] : null;
    }

    // The width of a face at the middle of its edge: the parts of the face there that touch each other, from the edge.
    private static Rational Width(KernelSolid solid, Line line, FaceTag face)
    {
        var middle = TongueBlock.On(line.Edge.Start + line.Edge.End, line.Along.Axis) / 2;
        var from = TongueBlock.On(line.Edge.Start, line.Inward.Axis);
        List<(Rational Low, Rational High)> parts = [];
        foreach (var polygon in solid.Polygons.Where(polygon => polygon.Tag == face))
        {
            List<Rational> cuts = [];
            for (var i = 0; i < polygon.Vertices.Count; i++)
            {
                var (a, b) = (polygon.Vertices[i], polygon.Vertices[(i + 1) % polygon.Vertices.Count]);
                var (x, y) = (TongueBlock.On(a, line.Along.Axis) - middle, TongueBlock.On(b, line.Along.Axis) - middle);
                if (x.Sign * y.Sign < 0 || (x.IsZero && !y.IsZero))
                    cuts.Add((TongueBlock.On(a + ((b - a) * (x / (x - y))), line.Inward.Axis) - from) * line.Inward.Sign);
                else if (y.IsZero && !x.IsZero)
                    cuts.Add((TongueBlock.On(b, line.Inward.Axis) - from) * line.Inward.Sign);
            }

            if (cuts.Count > 0)
                parts.Add((cuts.Min(), cuts.Max()));
        }

        var width = Rational.Zero;
        foreach (var (low, high) in parts.OrderBy(part => part.Low))
        {
            if (low > width)
                break;
            width = high > width ? high : width;
        }

        return width;
    }

    // At a corner of an opening the wall turns away from the edge, so the block goes on through the corner. At an outer corner the wall is in the block.
    private static TongueBlock Block(Line line, List<Line> all, Rational thickness, Rational height)
    {
        var (start, end) = (line.Edge.Start, line.Edge.End);
        foreach (var other in all.Where(other => other != line))
        {
            var across = TongueBlock.Unit(other.Inward.Axis, other.Inward.Sign);
            if (other.Inward.Axis != line.Along.Axis)
                continue;
            if ((other.Edge.Start == line.Edge.End || other.Edge.End == line.Edge.End) && other.Inward.Sign == line.Along.Sign)
                end += across * thickness;
            if ((other.Edge.Start == line.Edge.Start || other.Edge.End == line.Edge.Start) && other.Inward.Sign == -line.Along.Sign)
                start += across * thickness;
        }

        end += (TongueBlock.Unit(line.Inward.Axis, line.Inward.Sign) * thickness) + (TongueBlock.Unit(line.Up.Axis, line.Up.Sign) * height);
        return TongueBlock.Of(start, end, line.Edge.Name.Item);
    }

    // The axis that the direction follows exactly, or null.
    private static (int Axis, int Sign)? Axis(Vector3R way)
    {
        var found = Enumerable.Range(0, 3).Where(axis => !TongueBlock.On(way, axis).IsZero).ToList();
        return found.Count == 1 ? (found[0], TongueBlock.On(way, found[0]).Sign) : null;
    }
}
