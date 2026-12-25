using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.Sketch;

// ADR-0039 item 1: the feature graph, a projection of the steps in effect of the log. It gives the
// command that creates each handle and the command that consumes it. A CreateBox, an Extrude, a
// Translate and a Subtract create the body whose handle is their command identifier; a Translate
// consumes its body, and a Subtract consumes its two operands (ADR-0021 item 3). The graph holds
// no state of its own and never changes the Document. ADR-0054 item 4: it is a view of the feature
// list, so the graph of a Document reads no entry of the log a second time.
public sealed class FeatureGraph
{
    private readonly FeatureList _list;

    // ADR-0245 item 3 (phase P12, TASK-0558): a creator in the state after an edit that is not yet in the log, or null.
    private readonly Command? _after;

    // ADR-0265 item 2 (phase P20b, TASK-0581): the place before which the graph sees the steps, or int.MaxValue for each step.
    private readonly int _limit;

    private FeatureGraph(FeatureList list, Command? after = null, int limit = int.MaxValue) => (_list, _after, _limit) = (list, after, limit);

    public static FeatureGraph Of(Document document) => new(FeatureList.Of(document));

    public static FeatureGraph Of(IReadOnlyList<LogEntry> log) => new(FeatureList.Build(log));

    // The command in effect that creates the handle, or null.
    public Command? Creator(Guid handle) => _after is { } after && after.CommandId == handle ? after : _list.CreatorBefore(handle, _limit);

    // ADR-0602: the step in effect that creates the handle, or null.
    internal ShapeStep? Step(Guid handle) => ShapeStepList.Of(Creator(handle));

    // ADR-0245 item 3: the graph in the state after an edit of the size of a box or a cylinder. The creator has the
    // identifier of the command in the log and the new size, so a datum on a face of the box reads the new size.
    public FeatureGraph With(Command creator) => new(_list, creator, _limit);

    // ADR-0265 item 2: the graph in the state before the place: each step at the place or after it is not in effect. The edit of With comes
    // after each step of the log, so it is not in that state (ADR-0609 item 7).
    public FeatureGraph Before(int place) => new(_list, null, Math.Min(place, _limit));

    // ADR-0265 item 2: the distance in effect of the extrude in the state of the graph.
    public double Distance(ExtrudeCommand extrude) => _list.DistanceBefore(extrude, _limit);

    // The command in effect that consumes the handle, or null.
    public Command? Consumer(Guid handle) => _list.ConsumerBefore(handle, _limit);

    // Finding E200 of the codebase review of 2026-11-10 (phase P0.140, TASK-0338): the CreateDatum in effect whose datum
    // has the id, or null; a datum takes the id of its command.
    public CreateDatumCommand? Datum(Guid datumId)
        => _list.Order(datumId) >= _limit ? null : _list.Steps.OfType<CreateDatumCommand>().FirstOrDefault(step => step.CommandId == datumId);

    // The place of a command among the steps in effect, for an order that a hash set does not give.
    public int Order(Guid commandId) => _list.Order(commandId);

    // R-0103 (ADR-0286, TASK-0634): the sketches and the frames of the datums at a MakeIndependent step, or null.
    internal FrozenState? Frozen(Guid step) => _list.Frozen(step);

    // ADR-0191 items 3 and 6 (phase P11.0, TASK-0474): the placement of the body before the place: the last PlaceBody in
    // effect of the body, else the placement that its creator gives it. A Subtract, a Union and an Intersect give the
    // placement of their first body at their step; each other creator gives the identity. The place is the order of a step,
    // or int.MaxValue for the state after the last step.
    public BodyPlacement Placement(Guid handle, int place = int.MaxValue) => _list.BodyPlacement(handle, Math.Min(place, _limit));

    // ADR-0617 item 3: the last placement and mirror that a step gave the body in this state, or null.
    internal StepPlace? Place(Guid handle) => _list.Place(handle, _limit);
}
