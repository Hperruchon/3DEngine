using Design.Contracts;
using Design.Contracts.Making;
using Design.Contracts.Sketch;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;

namespace Design.Core.HistoryKinds;

// ADR-0834 item 3 (row S5.13, TASK-1669): a step that moves the shape in the frame of its body, or that puts a body in another one, moves the points of the wires with the
// matter. A new place of a body needs nothing here: the points are in its frame. The changes are a part of the step, so one Undo reverses them.
internal static class WirePathFollow
{
    public static IReadOnlyList<RecordEdit> With(Document document, RecordKinds kinds, Command command, IReadOnlyList<RecordEdit> edits)
    {
        var paths = ((IDocumentView)document).Records<WirePathRecord>().OrderBy(path => path.Id).ToList();
        var consumed = edits.Where(edit => edit.After is null).Select(edit => edit.Before).OfType<BodyRecord>().ToList();
        if (paths.Count == 0 || consumed.Count == 0 || edits.Where(edit => edit.Before is null).Select(edit => edit.After).OfType<BodyRecord>().FirstOrDefault() is not { } made)
            return edits;

        var step = ShapeStepList.Of(command);
        // The matter of the second body stays only in a union.
        if (step is not { Operands.Count: 2, Removal: null })
            consumed = [consumed[0]];
        var graph = FeatureGraph.Of(document);
        // Each body with a point: the place of its shape in the consumed bodies, its mirror, and the origin that keeps the point.
        Dictionary<Guid, (int Place, BodyDirection? Mirror, Guid Origin)> owners = [];
        foreach (var body in document.Bodies.Where(body => body.Source is not null))
            if (consumed.FindIndex(one => one.Handle.Id == KernelProjection.Source(graph, body.Source!.Value)) is >= 0 and var place)
                owners[MakingResults.OriginOf(body)] = (place, body.Mirror, MakingResults.OriginOf(body));
        for (var i = 0; i < consumed.Count; i++)
            owners[MakingResults.OriginOf(consumed[i])] = (i, null, MakingResults.OriginOf(made));

        var result = new List<RecordEdit>(edits);
        foreach (var path in paths)
        {
            var after = path with { Points = [.. path.Points.Select(point => owners.TryGetValue(point.BodyId, out var owner) ? Moved(point, owner) : point)] };
            if (!after.Points.SequenceEqual(path.Points))
                result.Add(new RecordEdit(kinds.Of(typeof(WirePathRecord)), path.Id, path, after));
        }

        return result;

        // A mirrored copy has the mirrored shape of its source, about a plane through the origin of the shape.
        WirePathPoint Moved(WirePathPoint point, (int Place, BodyDirection? Mirror, Guid Origin) owner)
        {
            var (old, now) = (Placements.Of(consumed[owner.Place]), Placements.Of(made));
            if (step?.Move is null && old == now)
                return point with { BodyId = owner.Origin };
            var from = Mirrored(new(point.X, point.Y, point.Z));
            var (x, y, z) = Placements.Apply(old, from.X, from.Y, from.Z);
            if (step?.Move is { } move)
                (x, y, z) = move.Point(x, y, z);
            (x, y, z) = Placements.Apply(Placements.Inverse(now), x, y, z);
            var to = Mirrored(new(x, y, z));
            return point with { BodyId = owner.Origin, X = to.X, Y = to.Y, Z = to.Z };

            BodyDirection Mirrored(BodyDirection numbers) => owner.Mirror is { } mirror ? Mirrors.Direction(numbers, mirror) : numbers;
        }
    }
}
