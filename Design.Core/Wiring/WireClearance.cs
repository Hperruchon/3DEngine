using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Wiring;

// The free space around the line of a wire, and the way of its plug along the line (ADR-0834 items 5 to 7). It reads the Document in the constructor only, so the long part runs outside the section.
internal sealed class WireClearance
{
    // Sheet 4.12: an arc that is cut in parts of at most 11.25 degrees is nearer to a wall than its parts by at most this part of its radius.
    private const double ArcMargin = 0.00482;

    // A wire that starts this far beside the axis of its plug is still in its plug.
    private const double AtPlug = 0.001;

    private sealed record Obstacle(Guid Id, CheckInterferenceQueryHandler.Part Part, double Depth, bool IsNear);

    private sealed record Seen(Guid Id, CheckInterferenceQueryHandler.Body Body, double Depth);

    // One end of the wire in its plug. OutOf is the distance along the line where the wire leaves the plug.
    private sealed record End(PlugPlace Place, bool IsRemovable, double OutOf)
    {
        // A ball of this radius holds the plug, so the plug can turn in it.
        public double Ball { get; } = Math.Sqrt((Place.Length * Place.Length / 4) + (Place.Radius * Place.Radius));
    }

    private readonly WirePlan _plan;
    private readonly IReadOnlyList<WireStretch> _line = [];
    private readonly double _margin;
    private readonly SheetNumber _size;
    private readonly bool _isTight;
    private readonly bool _isShort;
    private readonly (End First, End Last)? _ends;
    private readonly string? _endFault;
    private readonly List<Obstacle> _others = [];
    private readonly List<(Obstacle Body, bool AtFirst, bool AtLast)> _own = [];
    private readonly List<Guid> _unread = [];
    private readonly bool _isPlugUnread;

    public WireClearance(Document document, IGeometryBackend backend, WirePathRecord path, IReadOnlyList<ElectricPart> parts, HashSet<ElectricInput> inputs)
    {
        _plan = WirePlan.Of(document, path);
        _size = Together(document, path, inputs);
        if (_plan.Line is not { } line || _size is not { High: { } thick, Low: not null })
            return;

        _line = line.Stretches();
        _margin = _line.Any(part => part.IsArc) ? ArcMargin * _plan.Radius!.Value : 0;
        _isTight = _margin > 0 && WirePlan.SheetRadius(document, path).Radius is { } least && _plan.Radius < least - FitTable.OnLimit;
        _isShort = WirePlan.HasShortCable(document, path, line.Length);
        List<ConnectionRecord> wires = [.. path.ConnectionIds.SelectMany(id => WiringResults.Wires(document, id))];
        List<Guid> pair = [wires[0].ComponentA, wires[0].ComponentB];
        var plugs = pair.ConvertAll(id => Plug(document, parts.Single(part => part.Id == id), wires, inputs));
        // The person can draw the path from each of its two parts.
        var turned = false;
        if (plugs[0] is not { } one || plugs[1] is not { } two)
            _endFault = "end-unknown";
        else if (Ends(one, two) is { } straight)
            _ends = straight;
        else if (Ends(two, one) is { } other)
            (_ends, turned) = (other, true);
        else
            _endFault = "not-at-plug";

        var owners = pair.ConvertAll(id => parts.Single(part => part.Id == id).Component.BodyId is { } origin ? MotionResults.BodyOf(document, origin)?.Handle.Id : null);
        if (turned)
            owners.Reverse();
        var ball = _ends is { } both ? Math.Max(both.First.Ball, both.Last.Ball) : 0;
        foreach (var record in LogOrder.Bodies(document))
        {
            var id = record.Handle.Id;
            var near = record.HasExactSolid() || CanBeNear(document, backend, record, (1.5 * thick) + _margin);
            var (part, _) = CheckInterferenceQueryHandler.Prepare(document, backend, record);
            var far = part is null && _ends is not null && CanBeNear(document, backend, record, thick + _margin + (3 * ball));
            _isPlugUnread |= far;
            if (part is null)
            {
                if (near)
                    _unread.Add(id);
                continue;
            }

            Obstacle body = new(id, part, part.Solid is { } solid ? new RoundFaces(solid, KernelProjection.Curves(document, id)).Depth : 0, near);
            if (owners.Contains(id))
                _own.Add((body, owners[0] == id, owners[1] == id));
            else
                _others.Add(body);
        }
    }

    // The words of the path, and the least free distance to a body that is not one of its two parts.
    public (IReadOnlyList<WireFinding> Findings, double? Free, Guid? Nearest) Judge(CancellationToken ct)
    {
        if (_plan.Line is null)
            return ([new(Verdicts.Token(Verdict.NotVerified), _plan.State, [])], null, null);
        if (_size is not { Low: { } thin, High: { } thick })
            return ([new(Verdicts.Token(Verdict.NotVerified), "diameter-unknown", [])], null, null);
        if (_others.Sum(body => body.Part.Pieces) + _own.Sum(one => one.Body.Part.Pieces) > CheckInterferenceQueryHandler.PieceLimit)
            return ([new(Verdicts.Token(Verdict.NotVerified), "too-much-work", [])], null, null);

        List<Guid> blocked = [], near = [], sharp = [], shape = [], heavy = [], unread = [.. _unread];
        List<Seen> read = [];
        (double Free, Guid Id)? least = null;
        var isPlugUnread = _isPlugUnread;
        foreach (var (body, trimFirst, trimLast) in _others.Select(body => (body, false, false)).Concat(_own))
        {
            ct.ThrowIfCancellationRequested();
            var isOwn = _own.Exists(one => one.Body == body);
            if (CheckInterferenceQueryHandler.Resolve(body.Part, ct).Body is not { } solid)
            {
                // The triangles do not close a body, so nobody knows what is in it.
                if (body.IsNear)
                    unread.Add(body.Id);
                isPlugUnread = true;
                continue;
            }

            var line = isOwn ? Outside(trimFirst, trimLast) : _line;
            if (line.Count == 0)
                continue;
            if (Distance([.. line.Where(part => !part.IsArc)], solid, ct) is not { } straight || Distance([.. line.Where(part => part.IsArc)], solid, ct) is not { } arc)
            {
                heavy.Add(body.Id);
                continue;
            }

            // The true round face, and the true arc, are nearer or farther than their flat parts by at most these lengths.
            var free = Math.Min(straight, arc - _margin) - body.Depth - (thick / 2);
            var most = Math.Min(straight, arc + _margin) + body.Depth - (thin / 2);
            if (!isOwn)
            {
                read.Add(new(body.Id, solid, body.Depth));
                if (least is not { } known || free < known.Free)
                    least = (free, body.Id);
            }

            if (most < -FitTable.OnLimit)
                (isOwn ? shape : blocked).Add(body.Id);
            else if (free < -FitTable.OnLimit)
                (isOwn ? shape : near).Add(body.Id);
            else if (free < thick && SharpEdges.AreNear(solid.Solid, [.. Pieces(line)], (1.5 * thick) + _margin + body.Depth, ct))
                sharp.Add(body.Id);
        }

        List<WireFinding> findings = [];
        void Add(Verdict word, string reason, List<Guid> bodies)
        {
            if (bodies.Count > 0)
                findings.Add(new(Verdicts.Token(word), reason, bodies));
        }

        Add(Verdict.Refused, "blocked", blocked);
        Add(Verdict.NotVerified, "body-unread", unread);
        Add(Verdict.NotVerified, "too-much-work", heavy);
        Add(Verdict.Depends, "near", near);
        Add(Verdict.Depends, "own-shape", shape);
        Add(Verdict.Depends, "sharp-edge", sharp);
        if (_isTight)
            findings.Add(new(Verdicts.Token(Verdict.Depends), "bend-tight", []));
        if (_isShort)
            findings.Add(new(Verdicts.Token(Verdict.Depends), "cable-short", []));
        if (_endFault is { } fault)
            findings.Add(new(Verdicts.Token(Verdict.Depends), fault, []));
        else if (blocked.Count + heavy.Count + near.Count == 0 && (isPlugUnread || !PlugPasses(read, thick, ct)))
            findings.Add(new(Verdicts.Token(Verdict.Depends), _ends!.Value.First.IsRemovable || _ends.Value.Last.IsRemovable ? "wire-then-plug" : "plug-near", []));
        return (findings, least?.Free, least?.Id);
    }

    // One of the two plugs goes along the whole line, on the line or beside it. From beside it, the wire moves sideways to its place, and so does each plug in front of its seat.
    private bool PlugPasses(List<Seen> bodies, double thick, CancellationToken ct)
    {
        var (first, last) = _ends!.Value;
        if (Goes(first, (0, 0, 0)) || Goes(last, (0, 0, 0)))
            return true;
        var away = Math.Max(first.Ball, last.Ball);
        for (var i = 0; i < 27; i++)
        {
            var side = (X: ((i % 3) - 1) * away, Y: ((i / 3 % 3) - 1) * away, Z: ((i / 9) - 1) * away);
            if (i != 13 && bodies.TrueForAll(body => IsClear(Swept(side), body, (thick / 2) + _margin, ct) && IsClear([Seat(first, side)], body, first.Ball, ct) && IsClear([Seat(last, side)], body, last.Ball, ct))
                && (Goes(first, side) || Goes(last, side)))
                return true;
        }

        return false;

        // On a straight part the plug is along the line. Near an arc it can have each direction.
        bool Goes(End plug, (double X, double Y, double Z) side)
        {
            List<NearestPoints.Piece> along = [], turning = [];
            for (var i = 0; i < _line.Count; i++)
            {
                var points = _line[i].Points;
                if (_line[i].IsArc)
                {
                    turning.AddRange(Pieces([_line[i]], side));
                    continue;
                }

                along.AddRange(Pieces([_line[i]], side));
                var (length, reach) = (WireLine.Far(points[0], points[1]), plug.Place.Length / 2);
                if (i > 0)
                    turning.Add(Piece(points[0], WireLine.Between(points[0], points[1], Math.Min(1, reach / length)), side));
                if (i < _line.Count - 1)
                    turning.Add(Piece(points[1], WireLine.Between(points[1], points[0], Math.Min(1, reach / length)), side));
            }

            return bodies.TrueForAll(body => IsClear(along, body, plug.Place.Radius, ct) && IsClear(turning, body, plug.Ball + _margin, ct));
        }

        IReadOnlyList<NearestPoints.Piece> Swept((double X, double Y, double Z) side)
            => [.. _line.SelectMany(part => part.Points.Zip(part.Points.Skip(1), (a, b) =>
            {
                var (from, to, move) = (Exact(a), Exact(b), Exact(side));
                NearestPoints.Piece whole = new([from, to, to + move, from + move]);
                // A move along the wire gives no face, so its lines stay.
                return whole.Normal.IsZero ? new[] { new NearestPoints.Piece([from, to]), new([from + move, to + move]), new([from, from + move]) } : [whole];
            }).SelectMany(pieces => pieces))];

        // The middle of the plug when it is just out of its seat.
        static NearestPoints.Piece Seat(End end, (double X, double Y, double Z) side)
        {
            var middle = Exact(end.Place.Point(1.5 * end.Place.Length));
            return new([middle, middle + Exact(side)]);
        }
    }

    // False also when the search is too long. A body with a far box needs no search.
    private static bool IsClear(IReadOnlyList<NearestPoints.Piece> line, Seen body, double needed, CancellationToken ct)
        => line.All(piece => NearestPoints.Gap(piece.Low, piece.High, body.Body.Low, body.Body.High) >= Rational.FromDouble((needed + body.Depth) * (needed + body.Depth)))
            || Distance(line, body.Body, ct) is { } distance && distance - body.Depth >= needed - FitTable.OnLimit;

    private static double? Distance(IReadOnlyList<WireStretch> line, CheckInterferenceQueryHandler.Body body, CancellationToken ct) => Distance([.. Pieces(line)], body, ct);

    // Null: the search is too long. A line in the material has the distance 0.
    internal static double? Distance(IReadOnlyList<NearestPoints.Piece> line, CheckInterferenceQueryHandler.Body body, CancellationToken ct)
    {
        if (line.Count == 0)
            return double.PositiveInfinity;
        if (NearestPoints.Nearest(new NearestPoints.Tree(line), body.Tree, new(CheckInterferenceQueryHandler.WorkLimit), ct) is not { } pair)
            return null;
        // Each piece is one connected part, but the pieces of one list can be apart.
        return !pair.Squared.IsZero && line.Any(piece => Holds(body, piece.Vertices[0]) && GetDistanceQueryHandler.Inside(body.Solid, piece.Vertices[0], pair.Squared)) ? 0 : Math.Sqrt(pair.Squared.ToDouble());
    }

    private static bool Holds(CheckInterferenceQueryHandler.Body body, Vector3R point)
        => point.X > body.Low.X && point.Y > body.Low.Y && point.Z > body.Low.Z && point.X < body.High.X && point.Y < body.High.Y && point.Z < body.High.Z;

    // The line with no part that is in the plug of an own body. The end of a wire is flat, so its first piece out of the plug, as long as its radius, is not checked as a ball.
    // With no known plug, the two end parts are not checked against the own bodies.
    private List<WireStretch> Outside(bool trimFirst, bool trimLast)
    {
        List<WireStretch> line = [.. _line];
        if (_ends is not { } ends)
            return line.Count < 3 ? [] : line[1..^1];
        // The last end first: its length counts from the end of the line.
        var (first, last) = (ends.First.OutOf + (_size.High!.Value / 2), ends.Last.OutOf + (_size.High.Value / 2));
        if (line.Count == 1 && (trimFirst ? first : 0) + (trimLast ? last : 0) >= WireLine.Far(line[0].Points[0], line[0].Points[1]))
            return [];
        var (from, to) = (trimFirst ? Cut(line[0].Points[0], line[0].Points[1], first) : line[0].Points[0], trimLast ? Cut(line[^1].Points[1], line[^1].Points[0], last) : line[^1].Points[1]);
        line[0] = line[0] with { Points = [from, line[0].Points[1]] };
        line[^1] = line[^1] with { Points = [line[^1].Points[0], to] };
        // A short end part can be in the plug as a whole.
        line.RemoveAll(part => !part.IsArc && WireLine.Far(part.Points[0], part.Points[^1]) == 0);
        return line;
    }

    private static (double X, double Y, double Z) Cut((double X, double Y, double Z) from, (double X, double Y, double Z) to, double length)
        => WireLine.Between(from, to, Math.Min(1, length / WireLine.Far(from, to)));

    private (End First, End Last)? Ends((PlugPlace Place, bool IsRemovable) first, (PlugPlace Place, bool IsRemovable) last)
        => OutOf(first.Place, _line[0].Points[0], _line[0].Points[1]) is { } from && OutOf(last.Place, _line[^1].Points[1], _line[^1].Points[0]) is { } to
            ? (new(first.Place, first.IsRemovable, from), new(last.Place, last.IsRemovable, to)) : null;

    // The way of the wire in its plug, or null when the line does not start in the plug and go straight out of it.
    private static double? OutOf(PlugPlace plug, (double X, double Y, double Z) start, (double X, double Y, double Z) next)
    {
        var (from, to) = (plug.In(start), plug.In(next));
        var (way, rest) = (to.Along - from.Along, plug.Length - from.Along);
        if (!from.IsInSides || from.Along < -AtPlug || rest < -AtPlug || to.Along < plug.Length - AtPlug || way <= 0)
            return null;
        // The part must be parallel to the way out: a long part can be more beside it than a short one.
        var (across, up, most) = (to.Across - from.Across, to.Up - from.Up, AtPlug * Math.Max(1, way / plug.Length));
        return (across * across) + (up * up) > most * most ? null : Math.Clamp(rest / way, 0, 1) * WireLine.Far(start, next);
    }

    // The only plug of the wires at one part. Null: a pin has no plug, the wires go to two plugs, or nobody knows the place of the plug.
    private static (PlugPlace Place, bool IsRemovable)? Plug(Document document, ElectricPart part, List<ConnectionRecord> wires, HashSet<ElectricInput> inputs)
    {
        var pins = wires.SelectMany(wire => new[] { (Part: wire.ComponentA, Pin: wire.PinA), (Part: wire.ComponentB, Pin: wire.PinB) }).Where(end => end.Part == part.Id).Select(end => end.Pin).Distinct().ToList();
        var plugs = pins.ConvertAll(pin => part.Sheet.Parts.Connectors.FirstOrDefault(one => one.PinIds.Contains(pin) || part.Sheet.Parts.Pins.Any(named => named.Id == pin && named.ConnectorId == one.Id)));
        if (plugs.Any(plug => plug is null) || plugs.Distinct().Count() > 1)
        {
            inputs.Add(part.Sheet.Input("connector"));
            return null;
        }

        var body = part.Component.BodyId is { } origin ? MotionResults.BodyOf(document, origin) : null;
        inputs.UnionWith(CheckPlugAccessQueryHandler.Missing(part.Sheet, plugs[0]!, body));
        var place = PlugPlace.Of(document, part.Sheet, plugs[0]!, body);
        inputs.UnionWith(part.Sheet.Supposed);
        return place is null ? null : (place, plugs[0]!.Removable == true);
    }

    // The least and the largest diameter of the wires together. One wire of the path stops the line for sure, and the circle around all of them is enough. A row of wires is never wider than their number.
    internal static SheetNumber Together(Document document, WirePathRecord path, HashSet<ElectricInput> inputs)
    {
        var sheets = WirePlan.Sheets(document, path);
        List<SheetNumber> sizes = [.. sheets.Select(sheet => sheet?.Number("outerDiameter") ?? default)];
        for (var i = 0; i < sizes.Count; i++)
        {
            if (sizes[i] is not { Low: not null, High: not null })
                inputs.Add(new("outerDiameter", path.ConnectionIds[i]));
            inputs.UnionWith(sheets[i]?.Supposed ?? []);
        }

        if (sizes.Any(size => size is not { Low: not null, High: not null }))
            return default;
        var thick = sizes.Max(size => size.High!.Value);
        return new(sizes.Max(size => size.Low!.Value), Design.Electric.RoundHole.WiresDiameter(sizes.Count, thick) ?? sizes.Count * thick, false);
    }

    private bool CanBeNear(Document document, IGeometryBackend backend, BodyRecord record, double radius)
        => _line.Any(part => part.Points.Zip(part.Points.Skip(1)).Any(two => UnreadBodies.CanBeIn(document, backend, record, new(two.First, two.Second, radius))));

    private static IEnumerable<NearestPoints.Piece> Pieces(IEnumerable<WireStretch> line, (double X, double Y, double Z) side = default)
        => line.SelectMany(part => part.Points.Zip(part.Points.Skip(1), (a, b) => Piece(a, b, side)));

    internal static NearestPoints.Piece Piece((double X, double Y, double Z) a, (double X, double Y, double Z) b, (double X, double Y, double Z) side) => new([Exact(a) + Exact(side), Exact(b) + Exact(side)]);

    private static Vector3R Exact((double X, double Y, double Z) point) => Vector3R.FromDoubles(point.X, point.Y, point.Z);
}
