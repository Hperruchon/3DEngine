using System.Globalization;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Wiring;
using Design.Core.HistoryKinds;
using Design.Core.Queries;
using Design.Core.Wiring;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0834 item 2 (row S5.13, TASK-1669): the rules of the commands of the path of a wire. A path that a later step makes impossible stays, and the query says it.
internal static class WirePathResults
{
    private const int MostPoints = 100;

    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WiringResults.Output("wirePathId");

    public static CommandHandlerResult Set(SetWirePathCommand set, Document document)
    {
        List<Guid> ids = [];
        foreach (var text in set.ConnectionIds.Split(','))
        {
            if (!Guid.TryParse(text.Trim(), out var id) || ids.Contains(id))
                return Invalid($"The connection '{text}' has no form of an id, or it is in connectionIds two times");
            ids.Add(id);
        }

        List<ConnectionRecord> wires = [];
        foreach (var id in ids)
        {
            var named = WiringResults.Wires(document, id);
            if (named.Count == 0)
                return WiringResults.NotFound(document, id);
            wires.AddRange(named);
        }

        if (wires.Any(wire => wire.Carrier == ConnectionRecord.Plug))
            return Invalid("Two pins that touch have no wire, so they have no path");
        if (wires.Any(wire => !Ends(wire).SetEquals(Ends(wires[0]))))
            return Invalid("The wires of one path join the same two components. Draw one path for each pair of components");
        if (set.BendRadius is { } radius && !WiringResults.IsAboveZero(radius, WiringResults.LongestMillimetres))
            return Invalid($"The bend radius '{radius}' is not a decimal number above 0 and at most {WiringResults.LongestMillimetres}, in millimetres");
        if (set.Slack is { } slack && Millimetres(slack) is not >= 0)
            return Invalid($"The slack '{slack}' is not a decimal number from 0 to {WiringResults.LongestMillimetres}, in millimetres at each end");

        var (points, fault) = Points(document, set.Points);
        if (points is null)
            return Invalid(fault!);
        List<WirePathRecord> old = [.. Paths(document).Where(path => path.ConnectionIds.Any(ids.Contains))];
        if (old.Count > 1)
            return Invalid($"The wires have {old.Count} different paths. Remove a path first");
        if (old.Count == 1 && old[0].ConnectionIds.Any(id => !ids.Contains(id)))
            return Invalid("The present path has other wires too, and they would lose it. Name all of its wires, or remove the path first");

        var after = new WirePathRecord(old.Count == 0 ? set.CommandId : old[0].Id, ids, points, set.BendRadius, set.Slack);
        if (WirePlan.Of(document, after) is { State: WirePlan.NoRoom, PointIndex: var corner })
            return Invalid($"The point {corner + 1} has no room: the points next to it are too near for the bend radius, or two points are at the same place");
        return old.Count == 0 ? MechanicsResults.Success("wirePathId", RecordChange.Created(after))
            : new WirePathKind().Same(old[0], after) ? Invalid("The path already has these values, so the command changes nothing")
            : MechanicsResults.Success("wirePathId", RecordChange.Changed(after));
    }

    public static CommandHandlerResult Remove(RemoveWirePathCommand remove, Document document)
        => Paths(document).Any(path => path.Id == remove.WirePathId) ? MechanicsResults.Success("wirePathId", RecordChange.Removed<WirePathRecord>(remove.WirePathId))
            : NotFound(remove.WirePathId);

    public static CommandHandlerResult NotFound(Guid id) => Invalid($"The project has no path with the id '{id}'");

    // The path of a wire or of its cable.
    public static WirePathRecord? Of(IDocumentView document, ConnectionRecord wire)
        => document.Records<WirePathRecord>().FirstOrDefault(path => path.ConnectionIds.Contains(NameOf(wire)));

    public static IReadOnlyList<WirePathRecord> Paths(Document document)
        => [.. GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<WirePathRecord>().ToDictionary(path => path.Id)).DistinctBy(path => path.Id)];

    // The paths when some wires leave: a path keeps its other wires, and a path with no wire leaves.
    public static IReadOnlyList<RecordChange> Without(Document document, IReadOnlyList<ConnectionRecord> wires)
    {
        var gone = wires.Select(NameOf).ToHashSet();
        return [.. Paths(document).Where(path => path.ConnectionIds.Any(gone.Contains)).Select(path =>
            path.ConnectionIds.All(gone.Contains) ? RecordChange.Removed<WirePathRecord>(path.Id)
                : RecordChange.Changed(path with { ConnectionIds = [.. path.ConnectionIds.Where(id => !gone.Contains(id))] }))];
    }

    private static Guid NameOf(ConnectionRecord wire) => wire.CableId ?? wire.Id;

    private static HashSet<Guid> Ends(ConnectionRecord wire) => [wire.ComponentA, wire.ComponentB];

    private static (IReadOnlyList<WirePathPoint>? Points, string? Fault) Points(Document document, string text)
    {
        var parts = text.Split('|');
        if (parts.Length is < 2 or > MostPoints)
            return (null, $"A path has from 2 to {MostPoints} points, and this one has {parts.Length}");
        List<WirePathPoint> points = [];
        foreach (var part in parts)
        {
            var fields = part.Trim().Split(':');
            if (fields.Length != 5 || !Guid.TryParse(fields[0], out var id) || !bool.TryParse(fields[4], out var clamp)
                || fields[1..4].Select(Millimetres).ToList() is not [{ } x, { } y, { } z])
                return (null, $"The point '{part}' has not the form bodyId:x:y:z:clamp, with numbers of at most {WiringResults.LongestMillimetres} millimetres and a clamp that is true or false");
            if (MotionResults.BodyOf(document, id) is not { } body)
                return (null, $"The body '{id}' of a point is not in the project");
            points.Add(new(MakingResults.OriginOf(body), x, y, z, clamp));
        }

        return (points, null);
    }

    private static double? Millimetres(string text)
        => DecimalText.Read(text) is not null && double.Parse(text, CultureInfo.InvariantCulture) is var number && Math.Abs(number) <= WiringResults.LongestMillimetres ? number : null;

    internal static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.WiringPathInvalid, message + " (ADR-0834 item 2).");
}
