using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.ShapeSteps;

namespace Design.Core.Sketch;

// ADR-0051 items 1 to 3, 6 and 8: the frame of the face that a reference names. A reference
// resolves on the steps in effect at the place of the command that holds it: the feature gives
// its carrier from its current inputs, and each Translate before that place on the chain of the
// body of the feature moves it. The code uses + - * / sqrt and comparisons only (item 10), and it
// takes the datums in the order of the log, never in the order of a set. ADR-0052: the points of an
// edge or a vertex for a reference of a sketch, their projection onto the plane of the sketch, and
// the check of a cycle.
public static class DatumResolver
{
    // The identifiers of the two ends of the edge of a reference (ADR-0052 item 2).
    public static readonly Guid FirstEnd = new("00000000-0000-0000-0000-000000000001");

    public static readonly Guid SecondEnd = new("00000000-0000-0000-0000-000000000002");

    // The sketch and the distance of an extrude in one state of the Document: now, or after an edit.
    public readonly record struct ExtrudeState(SketchRecord? Sketch, double Distance);

    // The frame of an origin plane of ADR-0033 item 1, or null.
    public static DatumFrame? OriginPlane(Guid id)
        => Datums.Find(id) is { } datum ? new DatumFrame(new DatumPoint(0, 0, 0), datum.U, datum.V, datum.Normal) : null;

    // The frame of a datum in the Document now: an origin plane, or a datum of Document.Datums with
    // its last frame. Null when no datum has the identifier.
    public static DatumFrame? Frame(Document document, Guid id)
        => OriginPlane(id) ?? document.Datums.FirstOrDefault(datum => datum.Id == id)?.Frame;

    // ADR-0051 item 7: the reason that a reference has the wrong form for its feature, or null. A
    // form that is right can still fail to resolve; Resolve gives that reason.
    public static string? Form(DatumReference reference, Command? feature)
        => ShapeStepList.Of(feature) is { } step ? step.FaceForm(reference) : NoFeature(reference);

    // The reason for a feature that has no face, no edge and no vertex of its own.
    internal static string NoFeature(DatumReference reference)
        => $"No CreateBox, CreateCylinder, CreateCone, CreateSphere, CreateTorus or Extrude in effect has the id '{reference.FeatureId}'.";

    // ADR-0051 item 2: the frame of the reference, or the reason that it does not resolve. Place is
    // the order of the command that holds the reference among the steps in effect, or
    // int.MaxValue for a command that is not in the log yet. State gives the sketch and the
    // distance of an extrude, and frameOf the frame of the datum of a sketch, in one state.
    public static (DatumFrame? Frame, string? Reason) Resolve(
        DatumReference reference, FeatureGraph graph, int place, Func<ExtrudeCommand, ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var (frame, feature, reason) = Carrier(reference, graph, place, state, frameOf);
        if (frame is not { } carrier || feature is null)
            return (null, reason);

        // Finding E125 of the codebase review of 2026-11-03 (TASK-0169): a sum of the origin can overflow, and a frame
        // with a value that is not finite or an axis of the length zero is not a plane.
        // ADR-0112 item 7 (TASK-0335): a Rotate on the chain also turns the axes.
        var resolved = Moved(carrier, graph, feature.CommandId, place);

        // ADR-0059 item 4 (phase K4c, TASK-0185): a face of a subtrahend is a wall of the result, with its normal into the
        // hole. Each Subtract before the place that takes the body as its subtrahend turns the frame, so that n stays out
        // of the solid: (u, v, n) becomes (u, -v, -n), which is right-handed again.
        if (Turned(graph, feature.CommandId, place))
            resolved = resolved with { V = Negative(resolved.V), Normal = Negative(resolved.Normal) };
        return Finite(resolved)
            ? (resolved, null)
            : (null, $"The element '{reference.Element}' of '{reference.FeatureId}' gives a frame with a value that is not finite or an axis of the length zero.");
    }

    // Finding E200 of the codebase review of 2026-11-10 (phase P0.140, TASK-0338): the frame of the face before the steps of
    // its chain, the command that creates the feature, the Translate and Rotate steps in effect before the place, and true
    // when the face is a wall of a hole, so the owned kernel builds the frame exactly, as it builds the solid. Null when the
    // reference does not resolve. Until TASK-0338 the kernel read the frame that Resolve builds in doubles, one unit in the
    // last place away from the exact face, and a pocket from that frame left the face whole and a closed cavity under it.
    public static (DatumFrame Carrier, Command Feature, IReadOnlyList<Command> Steps, bool Turned)? Placement(
        DatumReference reference, FeatureGraph graph, int place, Func<ExtrudeCommand, ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(graph);
        var (frame, feature, _) = Carrier(reference, graph, place, state, frameOf);
        if (frame is not { } carrier || feature is null)
            return null;
        return (carrier, feature, [.. Chain(graph, feature.CommandId, place)], Turned(graph, feature.CommandId, place));
    }

    // ADR-0051 item 2: the frame of the face in the place of the command that creates the feature, and that command.
    private static (DatumFrame? Frame, Command? Feature, string? Reason) Carrier(
        DatumReference reference, FeatureGraph graph, int place, Func<ExtrudeCommand, ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var feature = graph.Creator(reference.FeatureId);
        if (feature is null || graph.Order(feature.CommandId) >= place)
            return (null, null, $"No CreateBox, CreateCylinder, CreateCone, CreateSphere, CreateTorus or Extrude in effect before the datum has the id '{reference.FeatureId}'.");
        // ADR-0246 item 4 (phase P25, TASK-0559): a face of a body that a RemoveBody in effect removed does not resolve, at any place.
        if (Features.Dependants.Removed(graph.Consumer, reference.FeatureId) is { } removed)
            return (null, null, Features.Dependants.RemovedReason(removed, reference.FeatureId));
        if (Form(reference, feature) is { } wrong)
            return (null, null, wrong);

        var (frame, reason) = ShapeStepList.Of(feature)!.Face(reference, state, frameOf);
        return (frame, feature, reason);
    }

    // The side of a line: its two ends in the order of the counter-clockwise loop. Each line of a profile is one edge of
    // the loop, and no two vertices of the loop share a position. Finding E200 (TASK-0338): the owned kernel reads the same
    // two ends for its exact frame of a side.
    public static (((double X, double Y) From, (double X, double Y) To)? Ends, string? Reason) SideEnds(
        ExtrudeCommand extrude, SketchRecord sketch, DatumReference reference, ExtrudeParameters profile)
    {
        ArgumentNullException.ThrowIfNull(extrude);
        ArgumentNullException.ThrowIfNull(sketch);
        ArgumentNullException.ThrowIfNull(reference);
        if (sketch.Lines.FirstOrDefault(line => line.Id == reference.ItemId) is not { } side)
            return (null, $"The item '{reference.ItemId}' is not a line of the sketch '{sketch.Id}'.");
        var (a, b) = (sketch.Points.First(point => point.Id == side.Start), sketch.Points.First(point => point.Id == side.End));
        var loop = profile.Loop;
        (double X, double Y)? from = null, to = null;
        for (var i = 0; i < loop.Count; i++)
        {
            var (here, next) = (loop[i], loop[(i + 1) % loop.Count]);
            if (here == (a.X, a.Y) && next == (b.X, b.Y))
                (from, to) = (here, next);
            else if (here == (b.X, b.Y) && next == (a.X, a.Y))
                (from, to) = (here, next);
        }

        return from is { } p && to is { } q
            ? ((p, q), null)
            : (null, $"The line '{side.Id}' is not an edge of the profile of the extrude '{extrude.CommandId}'.");
    }

    // What a rebuild of the datums and the references gives: the new record of each datum and each
    // sketch that changes, in the order of the log, the frame of each datum and the record of each
    // sketch after the edit, and a warning for each one that does not resolve.
    public sealed record Outcome(
        IReadOnlyList<DatumRecord> Datums,
        IReadOnlyList<SketchRecord> Sketches,
        Func<Guid, DatumFrame?> FrameOf,
        Func<Guid, SketchRecord?> SketchOf,
        IReadOnlyList<Diagnostic> Diagnostics);

    // ADR-0051 item 6 and ADR-0052 item 8: each CreateDatum and each AddSketchReference in effect,
    // resolved again in the order of the log, from the state after an edit. SketchOf gives the record
    // of a sketch after the edit, and distanceOf the distance of an extrude after it. A reference
    // whose points move changes its sketch, and the solver solves it again, so a later reference or
    // datum sees the new record. A datum or a reference that does not resolve keeps its last frame or
    // its last points and gets a fault. ADR-0055 item 1: this is the first walk of the regeneration
    // (Features/Regeneration.cs).
    //
    // Finding E128 of the second codebase review of 2026-11-03 (TASK-0176): a reference later in the
    // log can change a sketch that an earlier datum or reference read, so the walk repeats while a
    // reference solves a sketch again. Each walk reads the frames and the sketches of the walk before
    // it, and the datums and the warnings come from the last walk. A datum reads only steps before it
    // in the log, except through a sketch, and the cycle check of ADR-0052 item 7 keeps the graph of
    // the references acyclic, so a walk that changes no sketch ends the loop; the count of the
    // references bounds it.
    public static Outcome Rebuild(
        Document document, FeatureGraph graph, Func<Guid, SketchRecord?> sketchOf, Func<ExtrudeCommand, double> distanceOf)
    {
        var frames = new Dictionary<Guid, DatumFrame>();
        var sketches = new Dictionary<Guid, SketchRecord>();
        var changedDatums = new List<DatumRecord>();
        var changedSketches = new List<Guid>();
        var diagnostics = new List<Diagnostic>();
        DatumFrame? FrameOf(Guid id) => OriginPlane(id) ?? (frames.TryGetValue(id, out var frame) ? frame : Frame(document, id));
        SketchRecord? SketchOf(Guid id) => sketches.TryGetValue(id, out var sketch) ? sketch : sketchOf(id);
        ExtrudeState State(ExtrudeCommand extrude) => new(SketchOf(extrude.SketchId), distanceOf(extrude));

        // ADR-0054 item 4: the steps in effect, in the order of the log. A datum or a reference of a step that is not in
        // effect has no record, so the walk of the whole log gave the same result.
        var steps = Features.FeatureList.Of(document).Steps;
        var limit = steps.OfType<AddSketchReferenceCommand>().Count() + 1;
        for (var walk = 1; Walk(); walk++)
        {
            if (walk > limit)
                throw new InvalidOperationException("The walk of the planes does not end, so the references of the sketches have a cycle.");
        }

        // Finding E133 of the codebase review of 2026-11-05 (TASK-0182): the sketches came in the order of their first solve
        // over all walks. They come in the log order of the command that creates each one, as the Outcome says.
        return new Outcome(changedDatums, [.. changedSketches.OrderBy(id => graph.Order(id)).Select(id => sketches[id])], FrameOf, SketchOf, diagnostics);

        // One walk of the steps in effect. True when a reference solved a sketch again.
        bool Walk()
        {
            var solved = false;
            changedDatums.Clear();
            diagnostics.Clear();
            foreach (var command in steps)
            {
                switch (command)
                {
                    case CreateDatumCommand create when document.Datums.FirstOrDefault(datum => datum.Id == create.CommandId) is { } datum:
                    {
                        var (frame, reason) = Resolve(datum.Reference, graph, graph.Order(create.CommandId), State, FrameOf);
                        DatumRecord next;
                        if (frame is { } resolved)
                            next = datum with { Frame = resolved, Fault = null };
                        else
                        {
                            // Finding E127 (Q2 A of the review of 2026-11-03): a fault that stays gives no new warning.
                            var fault = new DatumFault(DiagnosticCodes.DatumReferenceFailed, $"The datum '{datum.Id}' keeps its last plane: {reason}");
                            next = datum with { Fault = fault };
                            if (datum.Fault != fault)
                                diagnostics.Add(new Diagnostic(
                                    Severity.Warning, fault.Code, fault.Message,
                                    Data: new Dictionary<string, object?> { ["datumId"] = datum.Id }));
                        }

                        frames[datum.Id] = next.Frame;
                        if (next != datum)
                            changedDatums.Add(next);
                        break;
                    }

                    case AddSketchReferenceCommand add
                        when SketchOf(add.SketchId) is { } record && record.References.FirstOrDefault(reference => reference.Id == add.CommandId) is { } entry:
                    {
                        var (positions, reason) = Positions(entry.Target, graph, graph.Order(add.CommandId), State, FrameOf, record);
                        DatumFault? fault = null;
                        if (positions is null)
                        {
                            fault = new DatumFault(DiagnosticCodes.SketchReferenceFailed, $"The reference '{entry.Id}' of the sketch '{record.Id}' keeps its last points: {reason}");
                            // A fault that stays gives no new warning. The fault before the edit decides, so a later walk
                            // gives the warning of the first one.
                            var before = sketchOf(record.Id)?.References.FirstOrDefault(reference => reference.Id == entry.Id)?.Fault;
                            if (before != fault)
                                diagnostics.Add(new Diagnostic(
                                    Severity.Warning, fault.Code, fault.Message,
                                    Data: new Dictionary<string, object?> { ["sketchId"] = record.Id, ["referenceId"] = entry.Id }));
                        }

                        if (SketchModel.Placed(record, entry, positions, fault) is not { } placed)
                            break;
                        sketches[record.Id] = SketchSolver.Solve(placed);
                        solved = true;
                        if (!changedSketches.Contains(record.Id))
                            changedSketches.Add(record.Id);
                        break;
                    }
                }
            }

            return solved;
        }
    }

    // ADR-0052 item 7: the reason that a reference of a sketch has the wrong form for its feature, or null.
    public static string? PointForm(DatumReference reference, Command? feature)
        => ShapeStepList.Of(feature) is { } step ? step.PointForm(reference) : NoFeature(reference);

    // ADR-0052 items 1 and 3: the positions in the plane of the sketch of the point of a vertex, or of
    // the two ends of an edge, or the reason that the reference does not resolve.
    public static (IReadOnlyList<(double X, double Y)>? Positions, string? Reason) Positions(
        DatumReference reference, FeatureGraph graph, int place, Func<ExtrudeCommand, ExtrudeState> state,
        Func<Guid, DatumFrame?> frameOf, SketchRecord sketch)
    {
        var feature = graph.Creator(reference.FeatureId);
        if (feature is null || graph.Order(feature.CommandId) >= place)
            return (null, $"No CreateBox, CreateCylinder, CreateCone, CreateSphere, CreateTorus or Extrude in effect before the reference has the id '{reference.FeatureId}'.");
        // ADR-0246 item 4: an edge or a vertex of a body that a RemoveBody in effect removed does not resolve.
        if (Features.Dependants.Removed(graph.Consumer, reference.FeatureId) is { } removed)
            return (null, Features.Dependants.RemovedReason(removed, reference.FeatureId));
        if (PointForm(reference, feature) is { } wrong)
            return (null, wrong);
        if (frameOf(sketch.DatumId) is not { } plane)
            return (null, $"The datum '{sketch.DatumId}' of the sketch '{sketch.Id}' does not exist.");

        var (points, reason) = ShapeStepList.Of(feature)!.Points(reference, state, frameOf);
        if (points is null)
            return (null, reason);

        // Item 3: the orthogonal projection onto the plane of the sketch, with + - * only.
        var positions = points
            .Select(point => Moved(point, graph, feature.CommandId, place))
            .Select(point =>
            {
                var (x, y, z) = (point.X - plane.Origin.X, point.Y - plane.Origin.Y, point.Z - plane.Origin.Z);
                return ((x * plane.U.X) + (y * plane.U.Y) + (z * plane.U.Z), (x * plane.V.X) + (y * plane.V.Y) + (z * plane.V.Z));
            })
            .ToList();
        // Finding E125: a sum can overflow, and an infinity times 0 gives NaN.
        if (positions.Any(at => !double.IsFinite(at.Item1) || !double.IsFinite(at.Item2)))
            return (null, $"The element '{reference.Element}' of '{reference.FeatureId}' gives a point that is not finite in the plane of the sketch.");
        if (positions.Count == 2 && positions[0] == positions[1])
            return (null, $"The edge '{reference.Element}' of '{reference.FeatureId}' projects to one point of the plane of the sketch; use its vertex.");
        return (positions, null);
    }

    // ADR-0052 item 7: true when the feature depends on the sketch: it is an extrude of the sketch, or
    // an extrude whose sketch lies on a datum or holds a reference whose feature depends on the sketch.
    public static bool DependsOn(Document document, FeatureGraph graph, Guid feature, Guid sketch)
    {
        var seen = new HashSet<Guid>();
        return Feature(feature);

        bool Feature(Guid id) => ShapeStepList.Of(graph.Creator(id))?.Profile is { } extrude && Sketch(extrude.SketchId);

        bool Sketch(Guid id)
        {
            if (id == sketch)
                return true;
            if (!seen.Add(id) || SketchModel.Find(document, id) is not { } record)
                return false;
            if (document.Datums.FirstOrDefault(datum => datum.Id == record.DatumId) is { } datum && Feature(datum.Reference.FeatureId))
                return true;
            return record.References.Any(reference => Feature(reference.Target.FeatureId));
        }
    }

    // ADR-0051 item 2: each Translate in effect before the place, on the chain of consumers of the
    // body of the feature, moves the origin, in the order of the chain, as the backend moves the
    // body. A Subtract passes it with no change (item 8). ADR-0112 item 7 (TASK-0335): each Rotate
    // turns the origin about the origin of the Document, with the nine numbers that the backend takes.
    private static DatumPoint Moved(DatumPoint origin, FeatureGraph graph, Guid handle, int place)
    {
        var (x, y, z) = (origin.X, origin.Y, origin.Z);
        foreach (var step in Chain(graph, handle, place))
        {
            if (step is PlaceBodyCommand body)
                (x, y, z) = Placements.Apply(body.Placement, x, y, z);
            else if (ShapeStepList.Of(step)?.Move is { } move)
                (x, y, z) = move.Point(x, y, z);
        }

        return new DatumPoint(x, y, z);
    }

    // ADR-0112 item 7: the frame moved as its origin, and each Rotate on the chain also turns its three axes.
    private static DatumFrame Moved(DatumFrame frame, FeatureGraph graph, Guid handle, int place)
    {
        var (u, v, n) = (frame.U, frame.V, frame.Normal);
        foreach (var step in Chain(graph, handle, place))
        {
            if (step is PlaceBodyCommand body)
                (u, v, n) = (Directed(body.Placement, u), Directed(body.Placement, v), Directed(body.Placement, n));
            else if (ShapeStepList.Of(step)?.Move is { } move)
                (u, v, n) = (Turned(move, u), Turned(move, v), Turned(move, n));
        }

        return new DatumFrame(Moved(frame.Origin, graph, handle, place), u, v, n);
    }

    private static DatumAxis Directed(BodyPlacement placement, DatumAxis a)
    {
        var (x, y, z) = Placements.Direction(placement, a.X, a.Y, a.Z);
        return new DatumAxis(x, y, z);
    }

    private static DatumAxis Turned(StepMove move, DatumAxis a)
    {
        var (x, y, z) = move.Direction(a.X, a.Y, a.Z);
        return new DatumAxis(x, y, z);
    }

    // The Translate and Rotate steps in effect before the place, on the chain of consumers of the body of the feature,
    // in the order of the chain. A Subtract passes with no step; another consumer ends the chain. ADR-0181 item 6 (phase
    // K16, TASK-0433): a Union and an Intersect pass with no step too, as a Subtract does.
    // ADR-0191 items 5 and 6 (phase P11.0, TASK-0474): a placement is a step too, as a PlaceBody of the body with the seven
    // numbers: before a Translate or a Rotate the placement of its operand; at a boolean, for its second operand, the placement
    // in the frame of the first body, whose placement the result takes; and at the end, the placement of the last body before
    // the place. A placement that moves no point gives no step.
    private static IEnumerable<Command> Chain(FeatureGraph graph, Guid handle, int place)
    {
        while (true)
        {
            if (graph.Consumer(handle) is not { } consumer || graph.Order(consumer.CommandId) >= place)
            {
                if (Step(handle, graph.Placement(handle, place)) is { } end)
                    yield return end;
                yield break;
            }

            var at = graph.Order(consumer.CommandId);
            var step = ShapeStepList.Of(consumer);
            if (step?.Chain == ChainPart.Moves)
            {
                if (Step(handle, graph.Placement(handle, at)) is { } operand)
                    yield return operand;
                yield return consumer;
            }
            // ADR-0198 item 5 (phase K23, TASK-0496): a Hole cuts its body in the frame of the body, as the first body of a
            // boolean, so it gives no step of a placement.
            else if (step?.Chain == ChainPart.Cuts)
            {
                var first = step.Operands[0];
                if (handle != first && Step(handle, Placements.Relative(graph.Placement(first, at), graph.Placement(handle, at))) is { } relative)
                    yield return relative;
            }
            else
            {
                yield break;
            }

            handle = consumer.CommandId;
        }
    }

    // ADR-0191 item 5: a step of the chain that gives the placement to the body, or null when the placement moves no point.
    private static PlaceBodyCommand? Step(Guid body, BodyPlacement p)
        => Placements.Moves(p)
            ? new PlaceBodyCommand { CommandId = Guid.Empty, BodyId = body, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz }
            : null;

    // ADR-0059 item 4: true when an odd count of the Subtract steps in effect before the place, on the chain of consumers
    // of the body of the feature, takes the body of the chain as the subtrahend. ADR-0181 item 6: a Union and an Intersect
    // turn no face, so each passes.
    private static bool Turned(FeatureGraph graph, Guid handle, int place)
    {
        var turned = false;
        while (graph.Consumer(handle) is { } consumer && graph.Order(consumer.CommandId) < place)
        {
            if (ShapeStepList.Of(consumer) is not { } step || step.Chain == ChainPart.Ends)
                break;
            turned ^= step.Turns(handle);
            handle = consumer.CommandId;
        }

        return turned;
    }

    // Finding E125: each value of the frame is finite, and no axis has the length zero.
    private static bool Finite(DatumFrame frame)
        => Finite(frame.Origin.X, frame.Origin.Y, frame.Origin.Z) && Axis(frame.U) && Axis(frame.V) && Axis(frame.Normal);

    private static bool Axis(DatumAxis a) => Finite(a.X, a.Y, a.Z) && (a.X != 0 || a.Y != 0 || a.Z != 0);

    private static bool Finite(double x, double y, double z) => double.IsFinite(x) && double.IsFinite(y) && double.IsFinite(z);

    internal static DatumAxis Negative(DatumAxis a) => new(-a.X, -a.Y, -a.Z);

    internal static DatumAxis Cross(DatumAxis a, DatumAxis b)
        => new((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
}
