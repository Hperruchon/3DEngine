using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Wiring;

// The straight way of a plug over its own length (ADR-0828 items 3 and 4). It reads the Document in the constructor only, so the long part runs outside the section.
internal sealed class PlugTravel
{
    private sealed record Obstacle(Guid Id, KernelSolid Solid, double Depth);

    private readonly PlugPlace? _place;
    private readonly Obstacle? _own;
    private readonly List<Obstacle> _others = [];
    private readonly List<Guid> _unread = [];
    private readonly double? _length;

    public PlugTravel(Document document, IGeometryBackend backend, PlugPlace? place, double? length, BodyRecord? own, IReadOnlySet<Guid> away)
    {
        (_place, _length) = (place, length);
        if (place is null)
            return;
        UnreadBodies.Zone zone = new(place.Point(0), place.Point(2 * place.Length), place.Radius);
        foreach (var record in LogOrder.Bodies(document).Where(body => !away.Contains(body.Handle.Id)))
        {
            var id = record.Handle.Id;
            var (solid, _) = MeasureTarget.SolidOf(document, record);
            Obstacle? read = solid is null ? null : new(id, solid, new RoundFaces(solid, KernelProjection.Curves(document, id)).Depth);
            if (read is not null && id == own!.Handle.Id)
                _own = read;
            else if (read is not null)
                _others.Add(read);
            else if (id == own!.Handle.Id || UnreadBodies.CanBeIn(document, backend, record, zone))
                _unread.Add(id);
        }
    }

    public PlugWay Way(CancellationToken ct)
    {
        if (_place is not { } place)
            return Answer(Verdict.NotVerified, "place-unknown", []);

        List<Guid> near = [], heavy = [];
        (double Travel, Guid Id)? first = null;
        foreach (var other in _others)
        {
            ct.ThrowIfCancellationRequested();
            var margin = other.Depth + FitTable.OnLimit;
            // The large box holds each place where the true body can touch the plug. A body that only touches the end of the way is free, and so is one that touches the start.
            var large = place.Swept(FitTable.OnLimit - other.Depth, (2 * place.Length) + other.Depth - FitTable.OnLimit, margin)!;
            var (isRead, shared) = Shared(large, other.Solid, ct);
            if (isRead && shared is null)
                continue;
            // The small box is always in the true way, so its material stops the plug.
            var small = place.Swept(margin, (2 * place.Length) - FitTable.OnLimit, -margin);
            if (isRead && small is not null)
                (isRead, shared) = Shared(small, other.Solid, ct);
            if (!isRead)
            {
                heavy.Add(other.Id);
            }
            else if (small is null || shared is null)
            {
                near.Add(other.Id);
            }
            else
            {
                var travel = Math.Max(0, shared.Polygons.SelectMany(polygon => polygon.Vertices).Min(place.Along) - place.Length);
                if (first is not { } known || travel < known.Travel)
                    first = (travel, other.Id);
            }
        }

        if (first is { } blocked)
            return Answer(Verdict.Refused, "blocked", [blocked.Id]) with { Travel = blocked.Travel };
        if (_unread.Count > 0)
            return Answer(Verdict.NotVerified, "body-unread", _unread);
        if (heavy.Count > 0)
            return Answer(Verdict.NotVerified, "too-much-work", heavy);
        if (near.Count > 0)
            return Answer(Verdict.Depends, "near", near);
        return OwnShape(place, ct);
    }

    // The part is a rough shape, and the seated plug is in it. Only its material in front of the plug can stop it, and the true part can have less. A round face makes the way larger, as for each other body.
    private PlugWay OwnShape(PlugPlace place, CancellationToken ct)
    {
        if (_own is not { Depth: var depth } own || place.Swept(place.Length + FitTable.OnLimit - depth, (2 * place.Length) + depth, depth - FitTable.OnLimit) is not { } front)
            return Answer(Verdict.Good, "free", []);
        var (isRead, shared) = Shared(front, own.Solid, ct);
        return isRead ? shared is null ? Answer(Verdict.Good, "free", []) : Answer(Verdict.Depends, "own-shape", []) : Answer(Verdict.NotVerified, "too-much-work", []);
    }

    private static (bool IsRead, KernelSolid? Shared) Shared(KernelSolid way, KernelSolid body, CancellationToken ct)
    {
        if (body.Polygons.Count > CheckInterferenceQueryHandler.PieceLimit)
            return (false, null);
        var ((aLow, aHigh), (bLow, bHigh)) = (Box(way), Box(body));
        if (Enumerable.Range(0, 3).Any(axis => aHigh[axis] <= bLow[axis] || bHigh[axis] <= aLow[axis]))
            return (true, null);
        return CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(way, body, count, ct), new(CheckInterferenceQueryHandler.WorkLimit));
    }

    private static (Rational[] Low, Rational[] High) Box(KernelSolid solid)
    {
        var points = solid.Polygons.SelectMany(polygon => polygon.Vertices).ToList();
        Func<Vector3R, Rational>[] axes = [point => point.X, point => point.Y, point => point.Z];
        return ([.. axes.Select(points.Min)], [.. axes.Select(points.Max)]);
    }

    private PlugWay Answer(Verdict word, string reason, IReadOnlyList<Guid> bodies) => new(Verdicts.Token(word), reason, null, _length, bodies);
}
