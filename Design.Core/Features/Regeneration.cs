using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;

namespace Design.Core.Features;

// ADR-0055 (phase P8d2, TASK-0174): the regeneration, the third of the three layers of P8d. After an edit, it evaluates
// the steps in effect of the ordered feature list (ADR-0054) again from the state after the edit, and each step whose
// inputs did not change keeps its solid. It runs inside the handler of the edit, before the commit, so a replay of the
// log gives the same records under the same keys (ADR-0037 item 4). It makes two walks of the steps in effect, in the
// order of the log:
//
// 1. The planes. Each datum and each reference of a sketch resolves again (DatumResolver.Rebuild, ADR-0051 item 6,
//    ADR-0052 item 8). They read the parameters of the features only, never a solid.
// 2. The solids. Each live body whose chain holds an extrude that the edit changes is evaluated again, and each step of
//    the chain whose inputs did not change keeps its solid (ADR-0037 item 5, ADR-0039).
//
// The planes come first because a reference later in the log can change a sketch that an earlier extrude reads. The
// records of the Document hold each result and each fault: they are a projection of the log, the cache of charter
// rule 4 (ADR-0055 item 3).
internal static class Regeneration
{
    // The sketch and the distance that give the parameters of an extrude. A null sketch is not live.
    public readonly record struct ExtrudeInput(Guid SketchId, SketchRecord? Sketch, double Distance);

    // What an edit changes: the extrudes that it targets, the input of each one before and after the edit, the input of
    // each other extrude, the record of each sketch after the edit, and the codes of its warnings. An edit of a sketch
    // targets each extrude of the sketch (ADR-0037 item 5), and an edit of a distance targets one extrude (ADR-0049
    // item 4).
    public sealed record Edit(
        Guid Id,
        Func<ExtrudeCommand, bool> Targets,
        Func<ExtrudeCommand, ExtrudeInput> Before,
        Func<ExtrudeCommand, ExtrudeInput> After,
        Func<ExtrudeCommand, ExtrudeInput> Other,
        Func<Guid, SketchRecord?> SketchAfter,
        string FailedCode,
        string ConsumedCode)
    {
        // Finding E126 (Q3 A of the codebase review of 2026-11-03): the datum whose frame moved, for an extrude that
        // the edit targets only because its sketch lies on that datum, or null.
        public Func<ExtrudeCommand, Guid?> Through { get; init; } = _ => null;

        // ADR-0245 item 3 (phase P12, TASK-0558): the CreateBox or the CreateCylinder with the size after an edit of its
        // size, or null. The edit then targets no extrude.
        public Command? Primitive { get; init; }
    }

    // The new record of each body, datum and sketch that the regeneration changes, and its warnings. Refusal is not null when the edit takes out a
    // face that a joint, a screw, a fit or a requirement names. The command that asks for the edit then gives it and changes nothing.
    public sealed record Outcome(
        IReadOnlyList<BodyRecord> Bodies, IReadOnlyList<DatumRecord> Datums, IReadOnlyList<SketchRecord> Sketches, IReadOnlyList<Diagnostic> Diagnostics,
        ErrorDetail? Refusal);

    // ADR-0055 item 1: the two walks after the edit.
    public static Outcome Run(Document document, IGeometryBackend backend, Edit first)
    {
        var list = FeatureList.Of(document);
        // ADR-0245 item 3: the planes and the names read the size after the edit.
        var graph = first.Primitive is { } sized ? FeatureGraph.Of(document).With(sized) : FeatureGraph.Of(document);

        // ADR-0051 item 6 and ADR-0052 item 8: the datums and the references after the edit. An extrude of a sketch on a
        // datum whose frame moves, or of a sketch whose reference moves, is a target of the edit, with the frame and the
        // record of each state.
        ExtrudeInput Next(ExtrudeCommand extrude) => first.Targets(extrude) ? first.After(extrude) : first.Other(extrude);
        var planes = DatumResolver.Rebuild(document, graph, first.SketchAfter, extrude => Next(extrude).Distance);
        Func<Guid, DatumFrame?> before = id => DatumResolver.Frame(document, id);
        var moved = planes.Datums.Where(datum => datum.Frame != before(datum.Id)).Select(datum => datum.Id).ToHashSet();
        var resketched = planes.Sketches.Select(sketch => sketch.Id).ToHashSet();
        bool Follows(ExtrudeCommand extrude)
            => resketched.Contains(extrude.SketchId) || (first.Other(extrude).Sketch is { } sketch && moved.Contains(sketch.DatumId));
        var edit = first with
        {
            Targets = extrude => first.Targets(extrude) || Follows(extrude),
            Before = extrude => first.Targets(extrude) ? first.Before(extrude) : first.Other(extrude),
            After = extrude => resketched.Contains(extrude.SketchId) ? Next(extrude) with { Sketch = planes.SketchOf(extrude.SketchId) } : Next(extrude),
            Through = extrude => !first.Targets(extrude) && first.Other(extrude).Sketch is { } sketch && moved.Contains(sketch.DatumId) ? sketch.DatumId : null,
        };

        var solids = new Solids(document, backend, list, graph, edit, before, planes.FrameOf);
        solids.Walk();

        // ADR-0059 item 3 (phase K4c, TASK-0185): after the solids, a datum on a face that a cut removed gets a fault. The
        // rebuild of the planes gives each datum that resolves no fault, so each datum in effect has the check again. The
        // names of an end that the edit changes come from the state after the edit; the names of an end that it does not
        // change come from the kept solid of its committed key.
        DatumResolver.ExtrudeState StateAfter(ExtrudeCommand extrude)
        {
            var input = edit.Targets(extrude) ? edit.After(extrude) : edit.Other(extrude);
            return new DatumResolver.ExtrudeState(input.Sketch, input.Distance);
        }
        var names = new Dictionary<Guid, IReadOnlySet<Kernel.FaceTag>?>();
        IReadOnlySet<Kernel.FaceTag>? TagsOf(Guid end)
        {
            if (names.TryGetValue(end, out var known))
                return known;
            Kernel.KernelSolid? solid = null;
            if (solids.Changed.FirstOrDefault(body => body.Handle.Id == end) is { } rebuilt)
                solid = rebuilt.Fault is null ? KernelProjection.Of(document.DocumentId, graph, end, StateAfter, planes.FrameOf).Solid : null;
            else if (document.Bodies.FirstOrDefault(body => body.Handle.Id == end) is { } live)
                solid = KernelProjection.OfRecord(document, live).Solid;
            return names[end] = solid is null ? null : KernelProjection.Tags(solid);
        }

        var rebuiltDatums = planes.Datums.ToDictionary(datum => datum.Id);
        // The order of the log, never the order of a collection of the Document.
        var inEffect = document.Datums.OrderBy(datum => graph.Order(datum.Id)).Select(datum => rebuiltDatums.GetValueOrDefault(datum.Id, datum)).ToList();
        var (checkedDatums, gone) = FaceGone.Check(inEffect, id => document.Datums.FirstOrDefault(datum => datum.Id == id), graph, TagsOf);
        var datums = checkedDatums.Where(datum => !document.Datums.Contains(datum)).ToList();
        return new Outcome(solids.Changed, datums, planes.Sketches, [.. planes.Diagnostics, .. solids.Diagnostics, .. gone], Refusal(document, graph, solids.Changed, TagsOf));
    }

    // R-0115 (P0.512, TASK-1231): a step after the edited one runs again too, and it can lose a face of its own. This is the one place that compares
    // each rebuilt body with its state now. A body whose rebuild fails keeps its shape and its faces, so it loses nothing. When the body has a fault
    // now, nobody knows its faces, so a name that the new body does not have counts as lost. An open of a file applies each entry
    // as the session that wrote it did (finding E100), so it refuses nothing here.
    private static ErrorDetail? Refusal(Document document, FeatureGraph graph, IReadOnlyList<BodyRecord> changed, Func<Guid, IReadOnlySet<Kernel.FaceTag>?> after)
    {
        if (changed.Count == 0 || SketchResults.ApplyingEntry.Value)
            return null;
        var before = new Dictionary<Guid, IReadOnlySet<Kernel.FaceTag>?>();
        return Commands.FaceReaders.Record(document, Lost) is { } reader
            ? new ErrorDetail(DiagnosticCodes.FeatureNotRemovable, $"{reader} names a face that this change takes out. Change it or remove it first.")
            : null;

        bool Lost(Guid? body, DatumReference face)
        {
            // A copy shows the faces of its source, so a joint on a copy reads the source.
            var end = KernelProjection.End(graph, body ?? face.FeatureId).End;
            if (document.Bodies.FirstOrDefault(live => live.Handle.Id == end)?.Source is { } source)
                end = KernelProjection.End(graph, source).End;
            if (changed.FirstOrDefault(item => item.Handle.Id == end) is not { Fault: null } rebuilt)
                return false;
            var tag = new Kernel.FaceTag(face.FeatureId, face.Element, face.ItemId);
            if (after(rebuilt.Handle.Id) is not { } made || made.Contains(tag))
                return false;
            if (!before.TryGetValue(rebuilt.Handle.Id, out var now))
            {
                var solid = KernelProjection.OfRecord(document, document.Bodies.First(live => live.Handle.Id == rebuilt.Handle.Id)).Solid;
                before[rebuilt.Handle.Id] = now = solid is null ? null : KernelProjection.Tags(solid);
            }
            return now?.Contains(tag) ?? true;
        }
    }

    // The parameters of an extrude in one state, with the frame of the datum of its sketch in that state (ADR-0051
    // item 5).
    private static (ExtrudeParameters? Parameters, string? Reason) Parameters(ExtrudeInput input, Func<Guid, DatumFrame?> frames)
        => input.Sketch is not { } sketch
            ? (null, $"The sketch '{input.SketchId}' is not live.")
            : frames(sketch.DatumId) is { } frame
                ? ExtrudeProfile.Parameters(sketch, input.Distance, frame)
                : (null, $"The datum '{sketch.DatumId}' of the sketch '{sketch.Id}' does not exist.");

    // The data of a warning of the regeneration: the body, and the datum through which it follows the edit (finding
    // E126).
    private static Dictionary<string, object?> Data(Guid body, Guid? through)
        => through is { } datum
            ? new Dictionary<string, object?> { ["bodyId"] = body, ["datumId"] = datum }
            : new Dictionary<string, object?> { ["bodyId"] = body };

    // ADR-0055 item 1, walk 2: the solids. A live extrude is the end of its own chain; a consumed extrude follows its
    // chain of Translate and Subtract to the live body at its end (ADR-0039 items 2 to 7).
    internal sealed class Solids(
        Document document, IGeometryBackend backend, FeatureList list, FeatureGraph graph, Edit edit, Func<Guid, DatumFrame?> before, Func<Guid, DatumFrame?> after,
        int place = int.MaxValue)
    {
        public IGeometryBackend Backend => backend;

        public List<BodyRecord> Changed { get; } = [];

        public List<Diagnostic> Diagnostics { get; } = [];

        public void Walk()
        {
            // The order of the log, never the order of Document.Bodies (ADR-0037 item 5) or of a set.
            var ends = new List<BodyRecord>();
            foreach (var extrude in list.Extrudes)
            {
                if (!edit.Targets(extrude) || End(extrude) is not { } end)
                    continue;
                if (!ends.Any(known => known.Handle.Id == end.Handle.Id))
                    ends.Add(end);
            }

            // ADR-0245 item 3: the end of the chain of the box or the cylinder whose size the edit changes.
            if (edit.Primitive is { } primitive
                && End(primitive.CommandId, $"The {primitive.Name} '{primitive.CommandId}' was consumed by a command that the feature graph does not know, so its solid does not follow the edit.") is { } last
                && !ends.Any(known => known.Handle.Id == last.Handle.Id))
                ends.Add(last);

            // ADR-0616 item 5: the body that reads the numbers of a step that the edit changes, as a lid reads its cut.
            foreach (var command in list.Steps)
            {
                if (ShapeStepList.Of(command)?.Reads is { } read && Changes(read)
                    && End(command.CommandId, $"The {command.Name} '{command.CommandId}' was consumed by a command that the feature graph does not know, so its solid does not follow the edit.") is { } reader
                    && !ends.Any(known => known.Handle.Id == reader.Handle.Id))
                    ends.Add(reader);
            }

            // ADR-0055 item 2: the ends in the log order of the command that creates each one.
            foreach (var end in ends.OrderBy(body => list.Order(body.Handle.Id)))
            {
                // ADR-0037 item 5 and ADR-0039 item 4: an edit that changes no extrude upstream of the end changes
                // nothing. An end with a fault is evaluated again, so a repair removes the fault.
                if (end.OwnFault() is null && !Changes(end.Handle.Id))
                    continue;

                var (key, stepChanged, failure) = Evaluate(end.Handle.Id);
                if (failure is not null)
                    Fail(end, failure);
                else if (stepChanged)
                    Changed.Add(end with { Geometry = key, Fault = null, Kind = ExactSolid.Kind(end.Kind, graph, end.Handle.Id) });
            }
        }

        // The live body at the end of the walk from an extrude through each consumer, or null. A consumer that the list
        // does not know gives W-SKETCH-EXTRUDE-CONSUMED (ADR-0039 item 7), or W-FEATURE-REBUILD-FAILED for an edit of a
        // distance (ADR-0049 item 5).
        private BodyRecord? End(ExtrudeCommand seed)
            => End(seed.CommandId, $"The extrude '{seed.CommandId}' of the sketch '{seed.SketchId}' was consumed by a command that the feature graph does not know, so its solid does not follow the edit.");

        // The live body at the end of the walk from a handle through each consumer, or null with the message.
        private BodyRecord? End(Guid seed, string unknown)
        {
            var handle = seed;
            while (true)
            {
                if (document.Bodies.FirstOrDefault(body => body.Handle.Id == handle) is { } live)
                    return live;
                // ADR-0246 item 5 (phase P25, TASK-0559): a removed body has no solid to rebuild, and its removal is no fault.
                if (list.Consumer(handle) is RemoveBodyCommand)
                    return null;
                if (list.Consumer(handle) is not { } consumer || !FeatureList.Creates(consumer))
                {
                    Diagnostics.Add(new Diagnostic(
                        Severity.Warning,
                        edit.ConsumedCode,
                        unknown,
                        Data: new Dictionary<string, object?> { ["bodyId"] = seed }));
                    return null;
                }
                handle = consumer.CommandId;
            }
        }

        // ADR-0055 item 2: true when the inputs of the step that creates the handle change with this edit. An extrude
        // that the edit targets changes when its parameters change; a Translate and a Subtract change when an operand
        // changes; a box or a cylinder changes only by an edit of its size (ADR-0245 item 3), which the check above takes.
        private bool Changes(Guid body)
        {
            var open = new Stack<Guid>([body]);
            while (open.TryPop(out var handle))
            {
                // ADR-0245 item 3: the box or the cylinder whose size the edit changes.
                if (edit.Primitive?.CommandId == handle)
                    return true;
                if (list.Step(handle) is not { } step)
                    return true;
                if (step.Profile is { } extrude && edit.Targets(extrude))
                {
                    var previous = Regeneration.Parameters(edit.Before(extrude), before).Parameters;
                    var next = Parameters(edit.After(extrude)).Parameters;
                    if (previous is not { } p || next is not { } n || !ExtrudeProfile.Same(p, n))
                        return true;
                    continue;
                }

                foreach (var operand in step.Operands)
                    open.Push(operand);
                if (step.Reads is { } read)
                    open.Push(read);
            }

            return false;
        }

        // Finding E126: the first datum, in the order of the operands, through which an extrude upstream of the handle is
        // a target of the edit, or null.
        private Guid? Through(Guid body)
        {
            var open = new Stack<Guid>([body]);
            while (open.TryPop(out var handle))
            {
                if (list.Step(handle) is not { } step)
                    continue;
                if (step.Profile is { } extrude && edit.Through(extrude) is { } datum)
                    return datum;
                foreach (var operand in step.Operands.Reverse())
                    open.Push(operand);
            }

            return null;
        }

        // ADR-0039 item 3: the key of the solid of a handle for this edit, with true when the step changed, or the reason
        // of a failure. The record of a consumed body is not in the Document, so each extrude upstream of an end that the
        // edit changes is extruded again. Each handle has one consumer in effect (ADR-0021 item 1), so the steps upstream
        // of one end are a tree and each runs one time; two extrudes that meet in one Subtract give one end, which Walk
        // takes one time.
        public (Guid Key, bool Changed, string? Failure) Evaluate(Guid handle) => DeepWalk.Step((this, handle), static at => at.Item1.Made(at.handle));

        private (Guid Key, bool Changed, string? Failure) Made(Guid handle)
        {
            // TASK-1760: the exact steps after a free base are one solid: the skin first, the exact zones last.
            if (FreeForm.MixedShape.Root(graph, handle) is { } root && root.Handle != handle)
            {
                var key = GeometryKeys.Derive(edit.Id, handle);
                var mixed = FreeForm.MixedBody.Make(backend, After, handle, key, CancellationToken.None);
                Diagnostics.AddRange(mixed.Warnings(handle));
                return mixed.Fault is { } fault ? (handle, false, fault) : (key, true, null);
            }

            var step = edit.Primitive is { } sized && sized.CommandId == handle ? ShapeStepList.Of(sized) : ShapeStepList.Of(list.CreatorBefore(handle, place));
            return step?.Rebuild(this, handle, GeometryKeys.Derive(edit.Id, handle)) ?? (handle, false, $"no command in effect creates the body '{handle}'");
        }

        // The kernel solid of the body in the state after the edit, in the frame of the body. The graph holds the new size of a box or of a
        // cylinder (P0.295).
        public (Kernel.KernelSolid? Solid, string? Reason) Kernel(Guid body) => KernelProjection.Solid(After, body);

        // The state after the edit, as a walk of the owned kernel reads it.
        public KernelWalk After => new(document.DocumentId, graph, StateAfter, after);

        // The sketch and the distance of an extrude after the edit.
        public ExtrudeInput Input(ExtrudeCommand extrude) => edit.Targets(extrude) ? edit.After(extrude) : edit.Other(extrude);

        // The parameters of an extrude with the frames after the edit.
        public (ExtrudeParameters? Parameters, string? Reason) Parameters(ExtrudeInput input) => Regeneration.Parameters(input, after);

        // The placement of an operand at the step that consumes it.
        public BodyPlacement PlacementAt(Guid operand, Command step) => list.BodyPlacement(operand, list.Order(step.CommandId));

        // P0.295 and ADR-0245 item 3: true when the box or the cylinder has a new size, from this edit or from an earlier one.
        public bool HasNewSize(Guid handle) => edit.Primitive?.CommandId == handle || list.HasNewSize(handle, place);

        // ADR-0609 item 7: the rebuild in the state before a MakeIndependent step. The record of the body that the step made can be consumed, so
        // its solid is made again, under keys of this edit and this step.
        public Solids Frozen(Guid key, Command step, KernelWalk state)
        {
            Regeneration.ExtrudeInput Kept(ExtrudeCommand extrude) => state.State(extrude) is var kept ? new(extrude.SketchId, kept.Sketch, kept.Distance) : default;
            var nothing = edit with { Id = key, Targets = _ => false, Before = Kept, After = Kept, Other = Kept, Primitive = null };
            return new Solids(document, backend, list, state.Graph, nothing, state.FrameOf, state.FrameOf, list.Order(step.CommandId));
        }

        // The sketch and the distance of an extrude in the state after the edit.
        private DatumResolver.ExtrudeState StateAfter(ExtrudeCommand extrude)
        {
            var input = Input(extrude);
            return new DatumResolver.ExtrudeState(input.Sketch, input.Distance);
        }

        // ADR-0191 item 6 (TASK-0474): the call that gives the key of the second operand of a boolean in the frame of the first,
        // as the command took it, or null when the placement moves the solid and the backend cannot move it. The call runs inside
        // Call, so a throw of the backend is the failure of the step.
        public Func<Guid>? Second(Guid key, ShapeStep step, Guid source)
        {
            var (first, operand) = (step.Operands[0], step.Operands[1]);
            var relative = Placements.Relative(PlacementAt(first, step.Command), PlacementAt(operand, step.Command));
            if (!Placements.Moves(relative))
                return () => source;
            return backend.TryGet<ITransformOps>() is { } ops ? () => Placements.Placed(ops, source, relative, Placements.OperandKey(key, operand)) : null;
        }

        // One call of the backend for one step; an exception is the failure of the step.
        public static (Guid Key, bool Changed, string? Failure) Call(Guid handle, Guid key, Action call)
        {
            try
            {
                call();
                return (key, true, null);
            }
            catch (Exception ex)
            {
                return (handle, false, $"the step '{handle}' failed in the geometry backend: {ex.Message}");
            }
        }

        // ADR-0037 item 6 (Q2 A), ADR-0039 item 5 (Q2 A) and ADR-0049 item 5: the end keeps its last solid and gets the
        // fault, and the result gives the same code. A fault that does not change gives no new record.
        private void Fail(BodyRecord end, string reason)
        {
            var fault = new BodyFault(edit.FailedCode, $"The body '{end.Handle.Id}' keeps its last solid: {reason}");
            Diagnostics.Add(new Diagnostic(
                Severity.Warning, fault.Code, fault.Message,
                Data: Data(end.Handle.Id, Through(end.Handle.Id))));
            if (end.Fault != fault)
                Changed.Add(end with { Fault = fault });
        }
    }
}
