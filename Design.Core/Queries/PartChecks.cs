using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Drawing;
using Design.Kernel;
using Design.Making;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0615 (row B7.4, TASK-1224): each part that a person makes, on the plate of its printer and with its thinnest wall. A size that is not known, a limit
// that is absent and a search that stopped give "not-verified". A face in the air is information and changes no word here: a support can hold it.
internal static class PartChecks
{
    private const string MinWall = "minWall";

    private sealed record Job(MadePart Made, CheckInterferenceQueryHandler.Part? Part, IReadOnlyDictionary<FaceTag, SideCurve>? Curves, IReadOnlyList<WallLimit.Rule> Walls, string NoSolid);

    // It reads the Document. The function that it returns does not.
    public static Func<CancellationToken, IReadOnlyList<PartCheck>> Begin(Document document, IGeometryBackend backend, IReadOnlyList<Guid> bodies, IReadOnlyDictionary<Guid, MadePart> parts, PlateFaces plates)
    {
        var made = bodies.Select(body => parts[body]).Where(part => !part.Bought).ToList();
        var records = document.Bodies.ToDictionary(body => body.Handle.Id);
        var prepared = made.ToDictionary(part => part.BodyId, part => CheckInterferenceQueryHandler.Prepare(document, backend, records[part.BodyId]).Part);
        var curves = GapLimit.Curves(document, prepared.Values.OfType<CheckInterferenceQueryHandler.Part>());
        var rules = WallLimit.Rules(document, null, [.. made.Select(part => part.BodyId)]).Rules;
        return Rest([.. made.Select(part => new Job(part, prepared[part.BodyId], curves.GetValueOrDefault(part.BodyId), [.. rules.Where(rule => rule.Covers(part.BodyId))], document.WhyNoSolid(part.BodyId)))], plates);
    }

    private static Func<CancellationToken, IReadOnlyList<PartCheck>> Rest(IReadOnlyList<Job> all, PlateFaces plates) => ct =>
    {
        var pieces = 0L;
        var checks = new List<PartCheck>(all.Count);
        foreach (var read in all)
        {
            ct.ThrowIfCancellationRequested();
            var job = read with { Made = plates.On(read.Made) };
            pieces += job.Part?.Pieces ?? 0;
            var stopped = pieces > CheckInterferenceQueryHandler.PieceLimit ? MakingReason.SearchStopped : job.NoSolid;
            var body = job.Part is not null && stopped == job.NoSolid ? CheckInterferenceQueryHandler.Resolve(job.Part, ct).Body : null;
            checks.Add(new PartCheck(job.Made.BodyId, job.Made.ProcessId, body is null ? new PlateLine(Unknown, stopped) : OnPlate(job, body, plates) with { NotCounted = "border around the part" },
                body is null ? new WallLine(Unknown, stopped) : WallOf(job, body, ct)) { InAir = body is null ? null : InAir(job.Made, body.Solid), PlateFace = job.Made.Plate });
        }

        return checks;
    };

    private static string Unknown => Verdicts.Token(Verdict.NotVerified);

    private static AirSurfaces? InAir(MadePart part, KernelSolid solid)
    {
        if (part is not { Layered: true, Down: { } down })
            return null;
        var plate = solid.Polygons.Max(polygon => polygon.Vertices.Max(point => FlatGap.Point.Of(point).Dot(down)));
        var faces = solid.Polygons.Select(polygon => FlatGap.Face.Of([polygon])).GroupBy(face => face.Tag, face =>
                SurfaceInAir.Area([.. face.Pieces[0].Select(at => (at.X, at.Y, at.Z))], (face.Normal.X, face.Normal.Y, face.Normal.Z), (down.X, down.Y, down.Z), plate, FitTable.OnLimit))
            .Select(face => new AirFace(new DatumReference(face.Key.Feature, face.Key.Element, face.Key.Item), face.Sum()))
            .Where(face => face.Area > 0).OrderByDescending(face => face.Area).ToList();
        return new AirSurfaces(faces.Sum(face => face.Area), faces);
    }

    private static PlateLine OnPlate(Job job, CheckInterferenceQueryHandler.Body body, PlateFaces plates)
    {
        var part = job.Made;
        var missing = new List<MissingValue>();
        var open = new List<MissingValue>();
        LowHigh? x = null, y = null, z = null, cornerX = null, cornerY = null;
        if (part.ProcessId is null)
        {
            missing.Add(new MissingValue(part.BodyId, "process"));
        }
        else
        {
            (x, y, z) = (part.Length("plateX", missing), part.Length("plateY", missing), part.Length("plateZ", missing));
            (cornerX, cornerY) = (part.Length("cornerX", open), part.Length("cornerY", open));
        }

        if (part.Down is not { } down)
        {
            missing.Add(new MissingValue(part.BodyId, "down"));
            return new PlateLine(Unknown, Absent(missing)) { Missing = [.. missing, .. open] };
        }

        // The drawn part, and the part with the most that its round faces come out of their facets. A file of triangles is printed as it is.
        var position = new PlatePosition((down.X, down.Y, down.Z));
        var faces = plates.RoundOf(body.Solid, job.Curves);
        List<(double X, double Y, double Z)> points = [], around = [];
        foreach (var polygon in body.Solid.Polygons)
        {
            var corners = polygon.Vertices.Select(FlatGap.Point.Of).Select(point => (point.X, point.Y, point.Z)).ToList();
            points.AddRange(corners);
            if (faces.Out(polygon) is > 0 and var reach)
            {
                // A round wall that stands on the plate has its true height, because its faces look only to the sides. A slanted cut across it moves its
                // edge up or down, and the reach is then more than the depth of the facet.
                var piece = new NearestPoints.Piece(polygon.Vertices);
                var stands = Math.Abs(FlatGap.Point.Unit(FlatGap.Point.Of(piece.Normal)).Dot(down)) <= CheckMakingQueryHandler.NoTilt
                    && reach <= RoundGap.FacetDepth(job.Curves?.GetValueOrDefault(polygon.Tag), [piece]) * (1 + 1e-9);
                around.AddRange(corners.SelectMany(corner => position.Around(corner, reach, true).Concat(stands ? [] : position.Around(corner, reach, false))));
            }
        }

        var small = position.Placed([.. points.Distinct()]);
        var large = around.Count == 0 ? small : position.Placed([.. points.Concat(around).Distinct()]);
        var height = small.Max(point => point.Z);
        if (x is null || y is null || z is null)
        {
            var sides = new PrinterPlate(0, 0, height, 0, 0).Word(Seen(small), height);
            return new PlateLine(Unknown, Absent(missing)) { Length = sides.Length, Width = sides.Width, Height = height, Missing = [.. missing, .. open] };
        }

        // The corner that is not known can only take a word "good" away, so it is first counted as open.
        var least = new PrinterPlate(x.Low!.Value, y.Low!.Value, z.Low!.Value, cornerX?.High ?? 0, cornerY?.High ?? 0).Word(Seen(large), large.Max(point => point.Z));
        var largest = new PrinterPlate(x.High!.Value, y.High!.Value, z.High!.Value, cornerX?.Low ?? 0, cornerY?.Low ?? 0);
        var drawn = largest.Word(Seen(small), height);
        var most = drawn;
        if (drawn.Word != Verdict.Good)
        {
            var kept = position.Placed(Sure(body.Solid, faces, points));
            most = largest.Word(Seen(kept), kept.Max(point => point.Z));
        }

        var state = new[] { x, y, z, cornerX, cornerY }.OfType<LowHigh>().Min(value => value.State);
        var (word, reason) = most.Word == Verdict.Refused ? (most.Word, Text(most.Reason))
            : least.Word != most.Word ? (Verdict.NotVerified, MakingReason.NearLimit)
            : least.Word == Verdict.Good && open.Count > 0 ? (Verdict.NotVerified, MakingReason.ValueMissing)
            : (least.Word, Text(least.Reason));
        (word, reason) = Trusted(word, reason, state);
        return new PlateLine(Verdicts.Token(word), reason)
        {
            Length = drawn.Length, Width = drawn.Width, Height = height, Missing = word == Verdict.Refused ? [] : open,
        };
    }

    // Only the points that the true body has can prove a refusal. A round cut can remove each point that is as near as its true surface can be behind its
    // facets. One point alone proves nothing.
    private static IReadOnlyCollection<(double X, double Y, double Z)> Sure(KernelSolid solid, RoundFaces faces, IEnumerable<(double X, double Y, double Z)> points)
    {
        var cuts = solid.Polygons.Where(polygon => faces.Behind(polygon) > 0).Select(polygon => (Face: FlatGap.Face.Of([polygon]), Reach: faces.Behind(polygon) + FitTable.OnLimit)).ToList();
        var left = points.ToHashSet();
        foreach (var (face, _) in cuts)
            left.ExceptWith(face.Pieces[0].Select(at => (at.X, at.Y, at.Z)));

        // A point outside of the box of a facet, grown by the reach, is farther than the reach.
        foreach (var (face, reach) in cuts)
        {
            var piece = face.Pieces[0];
            var (lowX, highX) = (piece.Min(at => at.X) - reach, piece.Max(at => at.X) + reach);
            var (lowY, highY) = (piece.Min(at => at.Y) - reach, piece.Max(at => at.Y) + reach);
            var (lowZ, highZ) = (piece.Min(at => at.Z) - reach, piece.Max(at => at.Z) + reach);
            left.RemoveWhere(at => at.X >= lowX && at.X <= highX && at.Y >= lowY && at.Y <= highY && at.Z >= lowZ && at.Z <= highZ
                && DrawnPieces.FromPiece(new(at.X, at.Y, at.Z), face).Distance <= reach);
        }

        return left.Count > 0 ? left : [(0, 0, 0)];
    }

    private static IEnumerable<(double X, double Y)> Seen(IReadOnlyList<(double X, double Y, double Z)> placed) => placed.Select(point => (point.X, point.Y));

    private static string Absent(List<MissingValue> missing) => missing.Any(item => item.Key == "process") ? MakingReason.NoProcess : MakingReason.ValueMissing;

    private static string? Text(PlateReason reason) => reason switch
    {
        PlateReason.TooHigh => MakingReason.TooHigh,
        PlateReason.TooLarge => MakingReason.TooLarge,
        PlateReason.ClosedCorner => MakingReason.ClosedCorner,
        PlateReason.Turned => MakingReason.TurnThePart,
        PlateReason.NoTurnFound => MakingReason.NoTurnFound,
        _ => null,
    };

    // ADR-0615 item 7: a guess gives no word "good" and no refusal, and a value that nobody confirmed gives no word.
    internal static (Verdict Word, string? Reason) Trusted(Verdict word, string? reason, ValueState state)
        => word == Verdict.NotVerified ? (word, reason)
            : state <= ValueState.Unconfirmed ? (Verdict.NotVerified, MakingReason.NotConfirmed)
            : state == ValueState.Supposed && word != Verdict.Depends ? (Verdict.Depends, MakingReason.Guessed)
            : (word, reason);

    // The limit of a requirement comes before the limit of the process. With more than one requirement, the worst line stays, and between
    // equal words the highest limit. A guess of a requirement can
    // refuse, as in CheckWallsAndGaps, and it never gives "good" (ADR-0615 item 7).
    private static WallLine WallOf(Job job, CheckInterferenceQueryHandler.Body body, CancellationToken ct)
    {
        var missing = new List<MissingValue>();
        LowHigh? own = null;
        if (job.Walls.Count == 0)
        {
            if (job.Made.ProcessId is null)
                missing.Add(new MissingValue(body.Id, "process"));
            else
                own = job.Made.Length(MinWall, missing);
            if (own is null)
                return new WallLine(Unknown, Absent(missing)) { Missing = missing };
        }

        var found = CheckWallsAndGapsQueryHandler.Thinnest(body.Tree, new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit), ct);
        if (found is null)
            return new WallLine(Unknown, MakingReason.SearchStopped) { Limit = own?.Low ?? job.Walls[0].Limit, RequirementId = own is null ? job.Walls[0].Id : null };
        var wall = CheckWallsAndGapsQueryHandler.Measure(body, found);
        if (own is null)
        {
            var lines = job.Walls.Select(rule => Line(rule, rule, rule.Id)).ToList();
            return lines.OrderBy(line => Verdicts.Of(line.Verdict) switch { Verdict.Refused => 0, Verdict.NotVerified => 1, _ => 2 }).ThenByDescending(line => line.Limit).First();
        }

        WallLimit.Rule At(double limit) => new(default, limit, null, true, false, null);
        var process = Line(At(own.High!.Value), At(own.Low!.Value), null);
        var (word, reason) = Trusted(Verdicts.Of(process.Verdict), process.Reason, own.State);
        return process with { Verdict = Verdicts.Token(word), Reason = reason };

        // Good is for the highest limit, and refused for the lowest one.
        WallLine Line(WallLimit.Rule high, WallLimit.Rule low, Guid? requirement)
        {
            var (good, bad) = (WallLimit.Word(body, job.Curves, wall, high, ct), WallLimit.Word(body, job.Curves, wall, low, ct));
            var (verdict, why) = bad == LimitCheck.Fail ? (Verdict.Refused, MakingReason.ThinWall)
                : good == LimitCheck.Pass ? (Verdict.Good, null)
                : (Verdict.NotVerified, wall.Thickness is null ? MakingReason.NoOppositeSide
                    : !wall.Complete ? MakingReason.SearchStopped
                    : job.Curves is null ? FitReason.MeshBody
                    : high.Guess ? MakingReason.NotConfirmed
                    : MakingReason.NearLimit);
            return new WallLine(Verdicts.Token(verdict), why) { Thickness = wall.Thickness, Limit = verdict == Verdict.Refused ? low.Limit : high.Limit, RequirementId = requirement };
        }
    }
}
