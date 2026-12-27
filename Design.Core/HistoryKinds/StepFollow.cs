using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.HistoryKinds;

// ADR-0297 item 7 (P0.287, TASK-0657): the parts of a step that know what a body, a joint, a sketch or a datum is. They are the origin of
// a body, the instances and the joints that follow, and the two tables that the feature list reads. The command bus calls them at
// fixed places and names no kind. This class writes nothing in the Document: it gives each change to the bus. The bus owns one
// StepFollow, and a replay and a fork commit through a bus, so they make the same tables.
internal sealed class StepFollow(Document document, RecordKinds kinds, IGeometryBackend backend)
{
    // ADR-0193 item 9: for each applied step that changes the placement of a body, each such body and its new placement. A joint
    // places bodies that its command does not name, so the feature list reads the placements of a step here (PlacedBy), and
    // the walks of the steps give each body the placement that the step gave it. Finding E251 of the second codebase review of
    // 2026-11-28 (TASK-0488): the key is the place of the entry in the log, because a log can hold one command identifier two times
    // (E17); until TASK-0488 the key was the identifier, and the second entry of a PlaceBody that changed nothing read the
    // placements of the first.
    private readonly Dictionary<int, IReadOnlyList<StepPlace>> _placedBy = [];

    // R-0103 (ADR-0286, TASK-0634): the sketches and the frames of the datums at the step of each MakeIndependent, with the place
    // of its entry in the log as the key, as for _placedBy.
    private readonly Dictionary<int, FrozenState> _frozenBy = [];

    // ADR-0193 item 9: the placements that the step at the place of the log gave, or null when the Document has no bus or the
    // step changed no placement.
    public static IReadOnlyList<StepPlace>? PlacedBy(Document document, int entry)
        => (document.Bus as CommandBus)?.Follow._placedBy.GetValueOrDefault(entry);

    // R-0103: the state that the step at the place of the log froze, or null when the Document has no bus or the step is no
    // MakeIndependent.
    public static FrozenState? FrozenBy(Document document, int entry)
        => (document.Bus as CommandBus)?.Follow._frozenBy.GetValueOrDefault(entry);

    // ADR-0262 item 3 (phase P20a, TASK-0578): a step that consumes an instance is refused, before the log holds it.
    public ErrorDetail? Refusal(Command command, IReadOnlyList<RecordChange> changes)
        => InstanceFollow.Consumed(document, command, changes
            .Where(change => change.Action == RecordAction.Removed && change.Kind == typeof(BodyRecord))
            .Select(change => new BodyHandle(change.Id)));

    // ADR-0227 item 5 (phase K32, TASK-0539): a body that a step makes from the bodies that it consumes takes the origin of the first of
    // them, or that body itself when it has no origin. A created body that has an origin keeps it.
    public static IReadOnlyList<RecordEdit> WithOrigins(IReadOnlyList<RecordEdit> edits)
    {
        if (edits.Select(edit => edit.Action == RecordAction.Removed ? edit.Before as BodyRecord : null).FirstOrDefault(body => body is not null) is not { } first)
            return edits;
        var origin = first.Origin ?? new BodyOrigin(first.Handle.Id, first.Kind);
        return [.. edits.Select(edit => edit is { Before: null, After: BodyRecord { Origin: null } body } ? edit with { After = body with { Origin = origin } } : edit)];
    }

    // ADR-0401 item 1 (P0.501, TASK-0807): a body that a step makes from the bodies that it consumes says that the first of them with a fault
    // had it, because its triangles come from an earlier state too. The next rebuild of the new body removes this fault.
    public static IReadOnlyList<RecordEdit> WithFaults(IReadOnlyList<RecordEdit> edits)
        => edits.Select(edit => edit is { Action: RecordAction.Removed, Before: BodyRecord body } ? BodyFaults.Kept(body) : null).FirstOrDefault(fault => fault is not null) is { } kept
            ? [.. edits.Select(edit => edit is { Before: null, After: BodyRecord { Fault: null } body } ? edit with { After = body with { Fault = kept } } : edit)]
            : edits;

    // ADR-0604 item 6 (row B2.1, TASK-1205): what the step does to the making of its bodies.
    public IReadOnlyList<RecordEdit> WithMakings(Command command, IReadOnlyList<RecordEdit> edits)
        => MakingFollow.With(document, kinds, command, edits);

    // ADR-0810 item 3 (row S7.5, TASK-1632): what the step does to the contact shapes of its bodies.
    public IReadOnlyList<RecordEdit> WithContactShapes(Command command, IReadOnlyList<RecordEdit> edits)
        => ContactShapeFollow.With(document, kinds, command, edits);

    // ADR-0874 item 3 (row B18.1, TASK-1734): what the step does to the look of its bodies.
    public IReadOnlyList<RecordEdit> WithLooks(Command command, IReadOnlyList<RecordEdit> edits, out Diagnostic? dropped)
        => LookFollow.With(document, kinds, command, edits, out dropped);

    // ADR-0834 item 3 (row S5.13, TASK-1669): what the step does to the points of the wires on its bodies.
    public IReadOnlyList<RecordEdit> WithWirePaths(Command command, IReadOnlyList<RecordEdit> edits)
        => WirePathFollow.With(document, kinds, command, edits);

    // ADR-0878 item 8 (row B17.4, TASK-1739): the formulas of a step that goes.
    public IReadOnlyList<RecordEdit> WithSizeLinks(Command command, IReadOnlyList<RecordEdit> edits)
        => SizeLinkFollow.With(document, kinds, command, edits);

    // ADR-0807 item 4 (row S3.2, TASK-1626): what the step does to the motors, the springs and the transmissions of its joints.
    public IReadOnlyList<RecordEdit> WithMechanics(IReadOnlyList<RecordEdit> edits) => MechanicsFollow.With(document, kinds, edits);

    // The tables of the step, before the log holds its command. The Document still has the state before the step.
    public void Remember(Command command, IReadOnlyList<RecordEdit> edits)
    {
        var placed = Moved(edits);
        if (placed.Count > 0)
            _placedBy[document.Log.Count] = placed;

        if (ShapeStepList.Of(command)?.Freezes == true)
            _frozenBy[document.Log.Count] = new FrozenState(
                document.Sketches.ToDictionary(sketch => sketch.Id),
                document.Datums.ToDictionary(datum => datum.Id, datum => datum.Frame));
    }

    // ADR-0227 items 1 to 4: after the changes of the handler, each joint follows its two bodies in the same commit, and the
    // tree of each changed joint places its children. The follow is a part of the step, so one Undo reverses the command and
    // the follow together, and a Redo gives both. Its events come after the events of the handler, with the next sequences.
    // ADR-0262 items 3 and 4 (phase P20a, TASK-0578): each instance follows its source first, in its own effect, so the joints read
    // the new shape of an instance; an instance whose shape changes is reshaped for the joints. The function gives the edits of the
    // whole step. "apply" is the commit of the bus.
    public IReadOnlyList<RecordEdit> After(IReadOnlyList<RecordEdit> edits, Action<IReadOnlyList<RecordEdit>> apply)
    {
        var instances = InstanceFollow.After(document, backend).Select(Edit).ToList();
        if (instances.Count > 0)
            apply(instances);

        var reshaped = edits.Concat(instances)
            .Where(edit => edit is { Before: BodyRecord before, After: BodyRecord after } && before.GeometryKey != after.GeometryKey)
            .Select(edit => edit.Id).ToHashSet();
        var datums = edits.Where(edit => edit is { Before: DatumRecord, After: not null }).Select(edit => edit.Id).ToHashSet();
        var consumed = edits.Where(edit => edit is { Before: BodyRecord, After: null }).ToDictionary(edit => edit.Id, edit => (BodyRecord)edit.Before!);
        var outcome = JointFollow.After(document, reshaped, datums, consumed);
        if (outcome.Joints.Count == 0 && outcome.Bodies.Count == 0 && instances.Count == 0)
            return edits;

        var bodies = outcome.Bodies.Select(Edit).ToList();
        var joints = outcome.Joints.Select(Edit).ToList();
        if (bodies.Count + joints.Count > 0)
            apply([.. bodies, .. joints]);

        // An instance that a joint also moves has one edit: its record before the two follows, and its last record.
        var known = instances.ToDictionary(edit => edit.Id);
        bodies = bodies.Select(edit => known.Remove(edit.Id, out var first) ? edit with { Before = first.Before } : edit).ToList();
        bodies.AddRange(instances.Where(edit => known.ContainsKey(edit.Id)));

        // ADR-0193 item 9: the follow moves bodies, so the entry of the command records their placements too.
        var entry = document.Log.Count - 1;
        var moved = Moved(bodies);
        var placed = _placedBy.GetValueOrDefault(entry)?.ToList() ?? [];
        placed.RemoveAll(item => moved.Any(move => move.Body == item.Body));
        placed.AddRange(moved);
        if (placed.Count > 0)
            _placedBy[entry] = placed;
        FeatureList.Followed(document, moved);

        // A record that the handler created or changed takes its record after the follow; each other record is a new change.
        List<RecordEdit> followed = [.. bodies, .. joints];
        var last = followed.ToDictionary(edit => (edit.Kind, edit.Id));
        var step = edits.Select(edit => edit.After is not null && last.Remove((edit.Kind, edit.Id), out var follow) ? edit with { After = follow.After } : edit).ToList();
        step.AddRange(followed.Where(edit => last.ContainsKey((edit.Kind, edit.Id))));
        return step;
    }

    // The edit from the live record to the new one.
    private RecordEdit Edit(IDesignRecord after) => new(kinds.Of(after.GetType()), after.Id,
        document.FindRecord(after.GetType(), after.Id) ?? throw new InvalidOperationException($"No live {after.GetType().Name} {after.Id} to follow."), after);

    // The bodies whose placement or mirror the edits change, with the new values of each one. ADR-0617 item 3: a new instance too, because its mirror
    // comes from the project at the step and not from the command alone.
    private static List<StepPlace> Moved(IReadOnlyList<RecordEdit> edits)
        => [.. edits
            .Where(edit => edit is { Before: BodyRecord before, After: BodyRecord after } && (before.Placement != after.Placement || before.Mirror != after.Mirror)
                || edit is { Before: null, After: BodyRecord { Source: not null } })
            .Select(edit => (BodyRecord)edit.After!).Select(body => new StepPlace(body.Handle.Id, Placements.Of(body), body.Mirror))];
}
