using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0262 items 3 and 4 (phase P20a, TASK-0578): the step of the bus that makes each instance follow its source after a command,
// in the commit of the same command, as JointFollow does for the joints. One Undo reverses the command and the follow together,
// and a replay of the log gives the same records.
// ADR-0617 item 4 (row B6.6, TASK-1227): a mirrored copy takes the mirrored shape of its source, which the backend makes when it does not hold it.
internal static class InstanceFollow
{
    // The new record of each instance that changes, in the order of the log of the instances. An instance takes the geometry key and
    // the fault of the live end of the chain of its source (item 3). An instance whose source is gone keeps its last geometry key
    // and gets the fault W-INSTANCE-SOURCE-GONE (item 4); it takes the shape of its source again when an Undo gives the source back.
    public static IReadOnlyList<BodyRecord> After(Document document, IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(document);
        var instances = document.Bodies.Where(body => body.Source is not null).ToList();
        if (instances.Count == 0)
            return [];

        var graph = FeatureGraph.Of(document);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var changed = new List<BodyRecord>();
        foreach (var instance in instances.OrderBy(body => graph.Order(body.Handle.Id)))
        {
            var next = KernelProjection.End(graph, instance.Source!.Value).End is { } end && live.TryGetValue(end, out var source) && source.Source is null
                ? Shown(instance, source, backend)
                : instance with { Fault = instance.Fault?.Code == DiagnosticCodes.InstanceSourceGone ? instance.Fault : Gone(instance) };
            if (next != instance)
                changed.Add(next);
        }

        return changed;
    }

    // Item 3: the refusal of a step that consumes an instance, or null. A RemoveBody removes an instance as it removes each body.
    public static ErrorDetail? Consumed(Document document, Command command, IEnumerable<BodyHandle> consumed)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(consumed);
        // ADR-0265 item 1 (phase P20b, TASK-0581): MakeIndependent consumes an instance to give it a shape of its own.
        if (command is RemoveBodyCommand || ShapeStepList.Of(command)?.Freezes == true)
            return null;
        var instances = consumed.Select(handle => document.Bodies.FirstOrDefault(body => body.Handle == handle)).Where(body => body?.Source is not null).ToList();
        return instances.Count == 0
            ? null
            : new ErrorDetail(
                DiagnosticCodes.InstanceConsumed,
                $"The command '{command.Name}' consumes the instance '{instances[0]!.Handle.Id}'. An instance has no shape of its own, so only PlaceBody moves it and only RemoveBody removes it (ADR-0262 item 3).");
    }

    private static BodyRecord Shown(BodyRecord instance, BodyRecord source, IGeometryBackend backend)
    {
        if (instance.Mirror is not { } mirror)
            return instance with { Geometry = source.GeometryKey, Fault = source.Fault };
        if (instance.GeometryKey == Mirrors.Key(source.GeometryKey, mirror))
            return instance with { Fault = source.Fault };
        var (key, reason) = Mirrors.Held(backend, source.GeometryKey, mirror);
        return reason is null
            ? instance with { Geometry = key, Fault = source.Fault }
            : instance with { Fault = new(DiagnosticCodes.FeatureRebuildFailed, $"The mirrored copy '{instance.Handle.Id}' keeps its last shape: {reason}.") };
    }

    private static BodyFault Gone(BodyRecord instance)
        => new(DiagnosticCodes.InstanceSourceGone, $"The source '{instance.Source}' of the instance '{instance.Handle.Id}' is gone, so the instance keeps its last shape (ADR-0262 item 4).");
}
