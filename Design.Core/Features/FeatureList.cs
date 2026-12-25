using System.Runtime.CompilerServices;
using Design.Contracts;
using Design.Core.Commands;

namespace Design.Core.Features;

// ADR-0054 (phase P8d1, TASK-0173): the ordered feature list, the second of the three layers of P8d. It is a fold of
// the log: each entry applies one time, in the order of the log, so a command does not walk the whole log again. An
// Undo moves the last step in effect to the undone list and removes what it gave; a Redo applies it again; each other
// entry is a new step and clears the undone list (ADR-0031). The list holds no state of the Document and never changes
// it, so a replay and an open give the same list. The list of a Document advances at each call of Of, inside the
// serial boundary of the session (ADR-0019).
public sealed class FeatureList
{
    private static readonly ConditionalWeakTable<Document, FeatureList> Lists = new();

    private readonly Lock _gate = new();
    private int _applied;
    private readonly List<Command> _done = [];
    private readonly List<Command> _undone = [];
    private readonly HashSet<Guid> _logged = [];
    private readonly HashSet<Guid> _inEffect = [];
    private readonly Dictionary<Guid, int> _order = [];
    private readonly Dictionary<Guid, Command> _creators = [];
    private readonly Dictionary<Guid, Command> _consumers = [];
    // ADR-0265 item 2 (phase P20b, TASK-0581): each distance with the place of its step, for a state before a place.
    private readonly Dictionary<Guid, List<(int Order, double Distance)>> _distances = [];
    // ADR-0245 item 3 (phase P12, TASK-0558): the SetBoxSize and SetCylinderSize steps in effect of each box and cylinder, in
    // the order of the log.
    private readonly Dictionary<Guid, List<Command>> _sizes = [];
    // ADR-0191 item 3 (phase P11.0, TASK-0474): the PlaceBody steps in effect of each body, in the order of the log.
    // ADR-0193 item 9 (phase P11a, TASK-0479): each step in effect that places the body, with the placement that it gives: a
    // PlaceBody, and each step of a joint that moves the body. Finding E251 (TASK-0488): each entry holds the place of its step in
    // the list, and _donePlaced and _undonePlaced keep the placements of each step beside it, so an Undo and a Redo move the same
    // placements and a repeated command identifier names no other step.
    private readonly Dictionary<Guid, List<(int Order, BodyPlacement Placement)>> _placements = [];
    private readonly List<IReadOnlyList<(Guid Body, BodyPlacement Placement)>?> _donePlaced = [];
    private readonly List<IReadOnlyList<(Guid Body, BodyPlacement Placement)>?> _undonePlaced = [];

    // ADR-0193 item 9: the placements that the bus of the Document recorded for the entry at a place of the log, or null for a
    // log with no Document.
    private readonly Func<int, IReadOnlyList<(Guid Body, BodyPlacement Placement)>?>? _placedBy;

    // R-0103 (ADR-0286, TASK-0634): the state that the bus froze for the entry at a place of the log, and the state of each
    // MakeIndependent step by its identifier. A log with no Document has none.
    private readonly Func<int, FrozenState?>? _frozenBy;
    private readonly Dictionary<Guid, FrozenState> _frozen = [];

    private FeatureList(Func<int, IReadOnlyList<(Guid Body, BodyPlacement Placement)>?>? placedBy = null, Func<int, FrozenState?>? frozenBy = null)
        => (_placedBy, _frozenBy) = (placedBy, frozenBy);

    // The list of the Document, advanced to the end of its log. The log of a Document only grows (ADR-0020).
    public static FeatureList Of(IDocumentView document)
    {
        // ADR-0279 item 5 (TASK-0619): the cache has the Document as its key, also for a view of a read of the session.
        var live = SectionView.Live(document);
        var list = Lists.GetValue(live, owner => new FeatureList(step => HistoryKinds.StepFollow.PlacedBy(owner, step), step => HistoryKinds.StepFollow.FrozenBy(owner, step)));
        list.Advance(live.Log);
        return list;
    }

    // A new list of a log, for a log that is not the log of a Document.
    public static FeatureList Build(IReadOnlyList<LogEntry> log)
    {
        var list = new FeatureList();
        list.Advance(log);
        return list;
    }

    // ADR-0054 item 2: the kinds of command that create an object, which are the rows of the list.
    public static bool IsFeature(Command command)
        => Creates(command) || command is CreateDatumCommand or CreateSketchCommand or PlaceImageCommand;

    // ADR-0039 item 1: the kinds of command that create a body.
    // ADR-0076 item 6: CreateCylinder is a creator too.
    // ADR-0083 item 1 (TASK-0258): ImportStl creates a mesh body, a feature with no input, as a box is.
    // ADR-0181 item 1 (phase K16, TASK-0433): Union and Intersect create a body, as Subtract does.
    // ADR-0198 item 5 (phase K23, TASK-0496): a Hole creates a body, as Subtract does.
    // ADR-0262 item 2 (phase P20a, TASK-0578): AddInstance creates a body and consumes none.
    // ADR-0263 item 3 (phase K21, TASK-0579): AddPattern creates a body for each copy, under the identifier of each copy.
    // ADR-0265 item 1 (phase P20b, TASK-0581): MakeIndependent creates a body and consumes the instance.
    public static bool Creates(Command command)
        => command is CreateBoxCommand or CreateCylinderCommand or CreateConeCommand or CreateSphereCommand or CreateTorusCommand or ImportStlCommand or ExtrudeCommand or TranslateCommand or RotateCommand or SubtractCommand
            or UnionCommand or IntersectCommand or HoleCommand or AddInstanceCommand or AddPatternCommand or MakeIndependentCommand;

    // ADR-0021 item 3: the bodies that a command consumes, in the order of its fields.
    public static IReadOnlyList<Guid> Operands(Command command) => command switch
    {
        TranslateCommand translate => [translate.BodyId],
        RotateCommand rotate => [rotate.BodyId],
        SubtractCommand subtract => [subtract.MinuendBodyId, subtract.SubtrahendBodyId],
        UnionCommand union => [union.FirstBodyId, union.SecondBodyId],
        IntersectCommand intersect => [intersect.FirstBodyId, intersect.SecondBodyId],
        HoleCommand hole => [hole.BodyId], // ADR-0198 item 5
        RemoveBodyCommand remove => [remove.BodyId], // ADR-0246 item 1
        MakeIndependentCommand make => [make.BodyId], // ADR-0265 item 1
        _ => [],
    };

    // The identifier of each command whose step is in effect.
    public IReadOnlySet<Guid> InEffect => _inEffect;

    // The commands whose step is in effect, in the order of the log.
    public IReadOnlyList<Command> Steps => _done;

    // True when the log holds a command with the identifier, in effect or not.
    public bool Holds(Guid commandId) => _logged.Contains(commandId);

    // The command in effect that creates the handle, or null. ADR-0245 item 3: a box or a cylinder comes with the size of
    // the last SetBoxSize or SetCylinderSize in effect, so each reader of a creator reads the size in effect.
    public Command? Creator(Guid handle) => CreatorBefore(handle, int.MaxValue);

    // ADR-0265 item 2 (phase P20b, TASK-0581): the creator in effect before the place, with the size in effect before the place.
    public Command? CreatorBefore(Guid handle, int place)
        => _creators.GetValueOrDefault(handle) is { } creator && Order(creator.CommandId) < place ? Sized(creator, place) : null;

    // The command in effect that consumes the handle, or null.
    public Command? Consumer(Guid handle) => ConsumerBefore(handle, int.MaxValue);

    // ADR-0265 item 2: the consumer in effect before the place, or null.
    public Command? ConsumerBefore(Guid handle, int place)
        => _consumers.GetValueOrDefault(handle) is { } consumer && Order(consumer.CommandId) < place ? consumer : null;

    // The place of a command among the steps in effect, for an order that a hash set does not give.
    public int Order(Guid commandId) => _order.GetValueOrDefault(commandId, int.MaxValue);

    // R-0103: the state that the MakeIndependent step froze, or null for a log with no Document.
    internal FrozenState? Frozen(Guid step)
    {
        lock (_gate)
            return _frozen.GetValueOrDefault(step);
    }

    // ADR-0049 item 2: the Extrude in effect with the identifier, live or consumed, or null.
    public ExtrudeCommand? Extrude(Guid extrudeId) => _creators.GetValueOrDefault(extrudeId) as ExtrudeCommand;

    // ADR-0049 item 3: the distance of the last SetExtrudeDistance in effect for the extrude, or else its own distance.
    public double Distance(ExtrudeCommand extrude)
        => DistanceBefore(extrude, int.MaxValue);

    // ADR-0265 item 2: the distance of the last SetExtrudeDistance in effect before the place, or else its own distance.
    public double DistanceBefore(ExtrudeCommand extrude, int place)
    {
        ArgumentNullException.ThrowIfNull(extrude);
        if (_distances.TryGetValue(extrude.CommandId, out var stack))
        {
            for (var i = stack.Count - 1; i >= 0; i--)
            {
                if (stack[i].Order < place)
                    return stack[i].Distance;
            }
        }

        return extrude.Distance;
    }

    // ADR-0049 items 3 and 7: the distance in effect of the Extrude in effect with the identifier, or null.
    public double? DistanceInEffect(Guid extrudeId) => Extrude(extrudeId) is { } extrude ? Distance(extrude) : null;

    // ADR-0191 item 3: the last PlaceBody in effect of the body before the place, or null. The place is the order of a step,
    // or int.MaxValue for the state after the last step.
    // ADR-0191 items 3 and 6: the placement of the body before the place: the last PlaceBody in effect of the body, else the
    // placement that its creator gives it. A Subtract, a Union and an Intersect give the placement of their first body at
    // their step; each other creator gives the identity.
    public BodyPlacement BodyPlacement(Guid handle, int place = int.MaxValue)
    {
        while (true)
        {
            if (Placement(handle, place) is { } step)
                return step;
            var creator = Creator(handle);
            // ADR-0262 item 2 (phase P20a, TASK-0578): an instance starts at the placement of its command.
            if (creator is AddInstanceCommand add)
                return add.Placement;
            // ADR-0263 item 3: a copy of a pattern starts at the placement of PatternSteps, from the source at the step.
            if (creator is AddPatternCommand pattern)
                return PatternSteps.Copies(pattern, BodyPlacement(pattern.SourceId, Order(pattern.CommandId))).First(copy => copy.Handle == handle).Placement;
            Guid? first = creator switch
            {
                SubtractCommand subtract => subtract.MinuendBodyId,
                UnionCommand union => union.FirstBodyId,
                IntersectCommand intersect => intersect.FirstBodyId,
                HoleCommand hole => hole.BodyId, // ADR-0198 item 5: the hole keeps the placement of its body.
                MakeIndependentCommand make => make.BodyId, // ADR-0265 item 2: the new body keeps the placement of the instance.
                _ => null,
            };
            if (creator is null || first is not { } next)
                return Design.Contracts.BodyPlacement.Identity;
            place = Order(creator.CommandId);
            handle = next;
        }
    }

    private BodyPlacement? Placement(Guid body, int place)
    {
        if (!_placements.TryGetValue(body, out var stack))
            return null;
        for (var i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i].Order < place)
                return stack[i].Placement;
        }

        return null;
    }

    // ADR-0227 item 3 (phase K32, TASK-0539): the follow of the joints reads faces after the log holds the entry, so the list can
    // have walked the entry before the follow gave its placements. A list that walked the last entry takes the placements of the
    // follow for it; a list that did not walk it reads them from the bus later.
    internal static void Followed(Document document, IReadOnlyList<(Guid Body, BodyPlacement Placement)> placed)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(placed);
        if (placed.Count == 0 || !Lists.TryGetValue(document, out var list))
            return;
        lock (list._gate)
        {
            if (list._applied != document.Log.Count || list._done.Count == 0)
                return;
            var order = list._done.Count - 1;
            list._donePlaced[^1] = [.. (list._donePlaced[^1] ?? []).Where(item => placed.All(follow => follow.Body != item.Body)), .. placed];
            foreach (var (body, placement) in placed)
            {
                if (!list._placements.TryGetValue(body, out var stack))
                    list._placements[body] = stack = [];
                stack.RemoveAll(item => item.Order == order);
                stack.Add((order, placement));
            }
        }
    }

    private void Advance(IReadOnlyList<LogEntry> log)
    {
        lock (_gate)
        {
            for (; _applied < log.Count; _applied++)
            {
                var command = log[_applied].Command;
                _logged.Add(command.CommandId);
                // ADR-0188 item 3 (phase P16, TASK-0463): an Undo and a Redo move the last unit, as StepHistory does: the last run
                // of consecutive steps of one group, or the last step with no group. The undone list keeps each unit in the order
                // of its steps.
                switch (command)
                {
                    case UndoCommand when _done.Count > 0:
                        var first = StepHistory.UnitStart(_done, step => step.GroupId);
                        var unit = _done[first..];
                        var unitPlaced = _donePlaced[first..];
                        for (var i = unit.Count - 1; i >= 0; i--)
                            Remove(unit[i]);
                        // ADR-0190 item 3 (TASK-0473): the reversal of a failed group puts nothing on the undone list.
                        if (command.GroupId is null)
                        {
                            _undone.AddRange(unit);
                            _undonePlaced.AddRange(unitPlaced);
                        }

                        break;
                    case RedoCommand when _undone.Count > 0:
                        var start = StepHistory.UnitStart(_undone, step => step.GroupId);
                        var redone = _undone[start..];
                        var redonePlaced = _undonePlaced[start..];
                        _undone.RemoveRange(start, redone.Count);
                        _undonePlaced.RemoveRange(start, redone.Count);
                        for (var i = 0; i < redone.Count; i++)
                            Add(redone[i], redonePlaced[i]);
                        break;
                    case UndoCommand or RedoCommand:
                        break;
                    default:
                        // ADR-0193 item 9: the placements that the bus recorded for the entry, else the placement of a PlaceBody of
                        // a log with no Document.
                        Add(command, _placedBy?.Invoke(_applied) ?? (command is PlaceBodyCommand place ? [(place.BodyId, place.Placement)] : null));
                        _undone.Clear();
                        _undonePlaced.Clear();
                        if (command is MakeIndependentCommand && _frozenBy?.Invoke(_applied) is { } frozen)
                            _frozen[command.CommandId] = frozen;
                        break;
                }
            }
        }
    }

    private void Add(Command command, IReadOnlyList<(Guid Body, BodyPlacement Placement)>? placed)
    {
        var order = _done.Count;
        _donePlaced.Add(placed);
        _order[command.CommandId] = _done.Count;
        _done.Add(command);
        _inEffect.Add(command.CommandId);
        if (Creates(command))
            _creators[command.CommandId] = command;
        foreach (var copy in Copies(command))
            _creators[copy] = command;
        foreach (var operand in Operands(command))
            _consumers[operand] = command;
        if (command is SetExtrudeDistanceCommand set)
        {
            if (!_distances.TryGetValue(set.ExtrudeId, out var stack))
                _distances[set.ExtrudeId] = stack = [];
            stack.Add((order, set.Distance));
        }

        if (Resized(command) is { } target)
        {
            if (!_sizes.TryGetValue(target, out var stack))
                _sizes[target] = stack = [];
            stack.Add(command);
        }

        foreach (var (body, placement) in placed ?? [])
        {
            if (!_placements.TryGetValue(body, out var placements))
                _placements[body] = placements = [];
            placements.Add((order, placement));
        }
    }

    // ADR-0263 item 3: the identifier of each copy of a pattern; a pattern with a refusal never enters the log.
    private static IEnumerable<Guid> Copies(Command command)
        => command is AddPatternCommand pattern && PatternSteps.Refusal(pattern) is null
            ? Enumerable.Range(1, (int)((pattern.Count * (pattern.Kind == AddPatternCommand.Grid ? pattern.Count2!.Value : 1)) - 1)).Select(k => PatternSteps.Handle(pattern.CommandId, k))
            : [];

    // ADR-0245 item 3: the box or the cylinder whose size the command changes, or null.
    private static Guid? Resized(Command command) => command switch
    {
        SetBoxSizeCommand box => box.BoxId,
        SetCylinderSizeCommand cylinder => cylinder.CylinderId,
        _ => null,
    };

    // P0.295: true when a SetBoxSize or a SetCylinderSize is in effect for the box or the cylinder.
    public bool HasNewSize(Guid handle) => _sizes.TryGetValue(handle, out var stack) && stack.Count > 0;

    // ADR-0245 item 3: the creator with the size of the last SetBoxSize or SetCylinderSize in effect, or the creator as the
    // log holds it. The handler refuses a size of the other kind, so a box has only SetBoxSize steps.
    // ADR-0265 item 2: the last such step before the place.
    private Command? Sized(Command creator, int place)
    {
        if (!_sizes.TryGetValue(creator.CommandId, out var stack) || stack.LastOrDefault(step => Order(step.CommandId) < place) is not { } last)
            return creator;
        return (creator, last) switch
        {
            (CreateBoxCommand box, SetBoxSizeCommand size) => box with { SizeX = size.SizeX, SizeY = size.SizeY, SizeZ = size.SizeZ },
            (CreateCylinderCommand cylinder, SetCylinderSizeCommand size) => cylinder with { Radius = size.Radius, Height = size.Height },
            _ => creator,
        };
    }

    // The reverse of Add for the last step in effect. One handle has at most one consumer in effect (ADR-0021 item 1),
    // so the step held each consumer that it gave.
    private void Remove(Command command)
    {
        _done.RemoveAt(_done.Count - 1);
        var placed = _donePlaced[^1];
        _donePlaced.RemoveAt(_donePlaced.Count - 1);
        _order.Remove(command.CommandId);
        _inEffect.Remove(command.CommandId);
        _creators.Remove(command.CommandId);
        foreach (var copy in Copies(command))
            _creators.Remove(copy);
        foreach (var operand in Operands(command))
            _consumers.Remove(operand);
        if (command is SetExtrudeDistanceCommand set)
            _distances[set.ExtrudeId].RemoveAt(_distances[set.ExtrudeId].Count - 1);
        if (Resized(command) is { } target)
            _sizes[target].RemoveAt(_sizes[target].Count - 1);
        foreach (var (body, _) in placed ?? [])
            _placements[body].RemoveAt(_placements[body].Count - 1);
    }
}
