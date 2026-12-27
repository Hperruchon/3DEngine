using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Fasteners;
using Design.Core.Features;
using Design.Kernel;
using Design.Values;
using Design.Values.Library;

namespace Design.Core.Queries;

// ADR-0256 (row K18, TASK-0572): the check of a screw. For each live body the query reads the line of the axis of the screw: the
// holes on the axis (the cylinders of the design whose axis is the axis of the screw) and the parts of the line in the material.
// The crossings of the line with the faces of the solid are exact; only the frame of the screw and the projections of the
// results are doubles. ADR-0305 item 3 (row B1.5, TASK-0667): the query reads also the space of the head and of the shank beside the axis,
// in doubles. The query writes nothing to the log.
public sealed class CheckScrewsQueryHandler : IQueryHandler
{
    public string QueryName => "CheckScrews";
    public int SchemaVersion => 1;

    // ADR-0256 item 2: a hole is on the axis when its axis is parallel with 1 - |cos| at most 1e-6 and at most 1e-3 mm from it.
    public const double Parallel = 1e-6;
    public const double OnAxis = 1e-3;

    // ADR-0256 item 4: the tolerance of the end of a hole and the start of the material at its bottom, in mm.
    public const double Bottom = 1e-6;

    // ADR-0305 item 3: a face that enters the head or the shank by at most this length, in mm, touches it.
    private const double Touch = CheckToolAccessQueryHandler.Touch;

    // R-0111 (P0.512, TASK-1231): the flat pieces of a round wall go into the space of a countersunk head by less than this part of the radius of the
    // head. A deeper piece is in the way for sure. The flat pieces go in between, so there the check does not know.
    private const double Flats = 0.01;

    // ADR-0875 items 3 and 4: the rules of the makers for a screw in plastic, as a part of the diameter.
    private const double Counterbore = 1.05;
    private const double Needed = 2;
    private const double TipRoom = 0.6;

    // The sheet of a wood for a building. No rule for a metric thread is for it.
    private const string Wood = "c24";

    // The known metal is the sheet of the library itself. A person can give the same key to a plastic.
    private static readonly string Metal = SheetLibrary.Texts().Select(text => DataSheetText.Read(text).Sheet!).First(sheet => sheet.Key == "6082-t6").Hash;

    // The distance of the true face from a flat piece of a round face with no curve, as a torus, for one unit of the longest line of the piece. A face
    // with 8 pieces for a turn has tan(180 / 16 degrees) / 2, and each face with more pieces has less.
    private const double Bent = 0.1;

    public const string Pass = "pass";
    public const string Fail = "fail";
    public const string Undecided = "undecided";

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screwId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screws"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckScrewsQuery
    {
        QueryId = input.QueryId,
        ScrewId = input.Parameters.GetValueOrDefault("screwId") as Guid?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var check = (CheckScrewsQuery)query;
        var screws = GetSheetsQueryHandler.InLogOrder(document, document.Screws.ToDictionary(screw => screw.Id)).ToList();
        if (check.ScrewId is { } id)
        {
            screws = screws.Where(screw => screw.Id == id).ToList();
            if (screws.Count == 0)
                return Task.FromResult(QueryHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.ScrewNotFound, $"No screw with id '{id}' exists in the document.")));
        }

        var spaces = ScrewWay.Spaces(document);
        return Task.FromResult(QueryHandlerResult.Success(new ScrewChecksInfo([.. screws.Select(screw => Check(document, backend, screw, spaces, ct))])));
    }

    internal static ScrewCheck Check(Document document, IGeometryBackend backend, ScrewRecord screw, IReadOnlyList<ScrewWay.Space> spaces, CancellationToken ct)
    {
        var size = ScrewTable.SizeOf(screw.Size)!;
        var own = spaces.First(space => space.Id == screw.Id);
        var sizes = own.Sizes;
        var head = sizes.Head;
        if (own.Place is not { } place)
            return new ScrewCheck(screw.Id, Undecided, [], 0, false, false, own.Fault);

        // Item 1: the shank and the head along the axis. A countersunk head is under the seat, so its shank starts at k.
        var countersunk = screw.Head == ScrewRecord.Countersunk;
        var (start, end) = (countersunk ? head.Height : 0, sizes.Longest);
        var (headFrom, headTo) = countersunk ? (0.0, head.Height) : (-head.Height, 0.0);
        var o = place.Frame.Origin;
        var n = place.Frame.Normal;
        var line = new Line(Vector3R.FromDoubles(o.X, o.Y, o.Z), Vector3R.FromDoubles(n.X, n.Y, n.Z));

        // ADR-0401 item 2: a body with no exact solid that can be where the screw is. R-0111: a countersunk head can go lower by most.
        var most = countersunk ? size.Pitch / 2 / Slope(head, size.Diameter) : 0;
        var tipRoom = (TipRoom * size.Diameter) - Bottom;
        var zone = new UnreadBodies.Zone(At(o, n, headFrom), At(o, n, Math.Max(headTo, end) + Math.Max(most, tipRoom)), Math.Max(head.Diameter, size.Diameter) / 2);
        var unread = new List<Guid>();

        var crossings = new List<ScrewCrossing>();
        var (headBlocked, tipBlocked, held, open) = (false, false, false, false);
        var (sure, longest, plastic) = (0.0, 0.0, false);
        var (wood, tight, soft) = (false, false, false);
        var turn = size.Pitch - FitTable.OnLimit;
        var room = new Room(null, null, null);
        foreach (var other in LogOrder.Bodies(document))
        {
            ct.ThrowIfCancellationRequested();
            var (solid, _) = MeasureTarget.SolidOf(document, other);
            if (solid is null)
            {
                if (UnreadBodies.CanBeIn(document, backend, other, zone))
                    unread.Add(other.Handle.Id);
                continue;
            }

            var holes = Holes(document, other.Handle.Id, solid, line, o, n);
            var (closed, whole) = (0.0, 0.0);
            foreach (var hole in holes)
            {
                var (diameter, a, b) = (hole.Diameter, Math.Max(hole.From, start), Math.Min(hole.To, end));
                if (b <= a)
                    continue;
                var crossing = new ScrewCrossing(other.Handle.Id, ClassOf(hole, holes), diameter, a, b);
                crossings.Add(crossing);

                // ADR-0305 item 3: a thread holds with one whole turn or more in one hole, where the wall of the hole goes around the axis. A hole
                // that is open on one side can hold or not.
                held |= crossing.Class == ScrewTable.Tapped && hole.Closed.Any(part => Math.Min(part.To, end) - Math.Max(part.From, start) >= turn);
                open |= crossing.Class == ScrewTable.Tapped && b - a >= turn;
                if (crossing.Class == ScrewTable.Tapped)
                {
                    closed += hole.Closed.Sum(part => Math.Max(0, Math.Min(part.To, sizes.Shortest) - Math.Max(part.From, start)));
                    whole += b - a;
                }
            }

            // ADR-0875 item 4: the thread that holds for sure, with the shortest screw, and the longest thread. Two bodies do not add their threads.
            sure = Math.Max(sure, closed);
            if (whole > longest)
                (longest, plastic) = (whole, IsPlastic(document, other));
            wood |= whole > 0 && MaterialKey(document, other) == Wood;

            // ADR-0882 item 7: the room under the tip is in any body. A material that is not the known metal can be a plastic.
            var stops = InTheWay(solid, holes, line, o, n, size, sizes.Clearance, end, tipRoom);
            tight |= stops;
            soft |= (stops || whole > 0) && MaterialSheet(document, other)?.Hash != Metal;

            // ADR-0305 item 3: the space of a head above the seat, and of the shank. A hole on the axis that is as wide as the head has room for it.
            // A tapped hole gives its room one turn before and after it too, for the cone where the thread starts.
            if (countersunk)
            {
                room = room.With(ConeRoom(document, other.Handle.Id, solid, line, o, n, head, size.Diameter));
            }
            else
            {
                var rooms = holes.Where(hole => hole.Diameter >= head.Diameter - Touch).Select(hole => (hole.From, hole.To, hole.Inner));
                headBlocked |= Entered(solid, o, n, headFrom, headTo, head.Diameter / 2, [.. rooms]) is not null;
            }

            var around = holes.Select(hole => ClassOf(hole, holes) == ScrewTable.Tapped
                ? (hole.From - size.Pitch, hole.To + size.Pitch, hole.Inner) : (hole.From, hole.To, hole.Inner));
            var side = Entered(solid, o, n, start, end, size.Diameter / 2, [.. around]);

            foreach (var (from, to) in Material(solid, line))
            {
                if (Math.Min(to, headTo) > Math.Max(from, headFrom))
                    headBlocked = true;
                var (a, b) = (Math.Max(from, start), Math.Min(to, end));

                // Item 4: material that starts where a hole of the same body ends is the bottom of a blind hole.
                var isBottom = holes.Any(hole => Math.Abs(hole.To - from) <= Bottom);
                if (b <= a)
                    continue;
                if (isBottom)
                    tipBlocked = true;
                else
                    crossings.Add(new ScrewCrossing(other.Handle.Id, ScrewTable.Overlap, null, a, b));
                side = null;
            }

            if (side is var (low, high))
                crossings.Add(new ScrewCrossing(other.Handle.Id, ScrewTable.Overlap, null, low, high));
        }

        // R-0111: material in the cone of a countersunk head keeps the head out of its place. Only a wall about the axis holds the head around it. A
        // cone that is wider than the head lets it go lower, so the way of the tip must be free there too.
        var flats = Flats * head.Diameter / 2;
        headBlocked |= Least(room.Around, room.High) < -flats;
        var deep = countersunk && (!(room.Around <= size.Pitch / 2)
            || (room.Around > Touch && Stopped(document, o, n, line, size, sizes.Clearance, end, room.Around.Value / Slope(head, size.Diameter))));
        var unsure = countersunk && (deep || Least(room.Around, room.Low) < -Touch || room.Low < room.Around - flats);

        crossings.Sort((x, y) => x.From.CompareTo(y.From));
        // ADR-0875 item 4: the length that the shortest screw gives, so that the number never says more than the thread holds.
        var engagement = crossings.Where(crossing => crossing.Class == ScrewTable.Tapped).Sum(crossing => Math.Max(0, Math.Min(crossing.To, sizes.Shortest) - crossing.From));
        var seated = place.HoleDiameter < Math.Min(head.Diameter, ScrewTable.HeadOf(screw.Head, screw.Size)!.Diameter) && !headBlocked;

        // ADR-0882 item 7: another screw can be in the room under the tip too.
        var under = spaces.First(space => space.Id == screw.Id).Shank is { } shank ? shank with { To = end + tipRoom } : (AxisCylinder?)null;
        tight |= spaces.Any(other => other.Id != screw.Id && other.CanMeet(under));

        // ADR-0875 items 3 to 5: what the real sizes of the screw say.
        var bites = Bites(crossings);
        var needed = Needed * size.Diameter;
        var isShort = longest > 0 && longest < needed - Bottom && plastic && unread.Count == 0;
        var real = bites ? "The screw bites in the piece under its head, so it cannot pull that piece against the next one."
            : isShort ? $"The thread holds on {Text(sure)} to {Text(longest)} mm, and a plastic needs {Text(needed)} mm."
            : longest > 0 && sure < needed - Bottom ? $"The thread holds on {Text(sure)} to {Text(longest)} mm. The check is sure only from {Text(needed)} mm."
            : !countersunk && place.HoleDiameter > sizes.Bearing ? $"The face under the head can be only {Text(sizes.Bearing)} mm wide, and the hole is {Text(place.HoleDiameter)} mm wide."
            : wood ? "The thread is in wood, and no source gives the length that a metric thread needs there."
            : tight && soft ? $"There is material or another screw less than {Text(TipRoom * size.Diameter)} mm under the tip, and a plastic needs this room."
            : sizes.Doubt;

        // ADR-0401 item 2: a fault that the check sees stays a fault. The thread can be in a body that the check does not read.
        var crossed = ScrewWay.InTheSpaceOf(screw.Id, spaces);
        var outcome = !seated || tipBlocked || crossings.Any(crossing => crossing.Class == ScrewTable.Overlap) || (!held && !open && unread.Count == 0) || bites || isShort ? Fail
            : unread.Count > 0 || !held || unsure || crossed is not null || real is not null ? Undecided
            : Pass;
        var why = UnreadBodies.Text(unread)
            ?? (crossed is { } near ? $"The screw '{near}' can be in the space of this screw." : null)
            ?? (seated && unsure ? deep
                ? "The countersink is wider than the head or beside it, so the check does not know how deep the head goes."
                : "The head touches the material around it, so the check cannot say that the head goes into its place." : null)
            ?? (!held && open ? "The tapped hole is open on a side, so the check cannot say that the thread holds." : null)
            ?? (outcome == Fail && !bites && !isShort ? null : real);
        var hold = outcome == Pass ? HoldOf(document, crossings, size, sizes, (sure, longest), countersunk, o, n) : null;
        return new ScrewCheck(screw.Id, outcome, crossings, engagement, seated, tipBlocked, why,
            new ScrewHoldInfo(sure, longest, needed, hold?.Low, hold?.High, hold?.Weakest, hold?.Unsure ?? ["fit"]));

        // ADR-0875 item 3: a hole of 1.05 d just before the tapped hole of its body is the counterbore of a screw in plastic. It does not hold.
        string ClassOf(Hole hole, List<Hole> holes)
            => hole.Diameter >= (Counterbore * size.Diameter) - Bottom && holes.Any(next => Math.Abs(next.From - hole.To) <= Bottom && ScrewTable.ClassOf(size, next.Diameter, sizes.Clearance) == ScrewTable.Tapped)
                ? ScrewTable.Clearance : ScrewTable.ClassOf(size, hole.Diameter, sizes.Clearance);
    }

    // ADR-0875 item 5: a thread in the first piece, and a part of the way after a gap or in another body. The pieces are in the order of the way.
    private static bool Bites(List<ScrewCrossing> crossings)
    {
        var (bites, reach) = (false, crossings.Count == 0 ? 0 : crossings[0].To);
        foreach (var crossing in crossings)
        {
            if (crossing.BodyId != crossings[0].BodyId || crossing.From > reach + Touch)
                return bites;
            bites |= crossing.Class == ScrewTable.Tapped;
            reach = Math.Max(reach, crossing.To);
        }

        return false;
    }

    private static bool IsPlastic(Document document, BodyRecord body) => MaterialKey(document, body) is "pla-basic" or "petg-basic" or "petg-hf";

    private static string? MaterialKey(Document document, BodyRecord body) => MaterialSheet(document, body)?.Key;

    private static DataSheetRecord? MaterialSheet(Document document, BodyRecord body)
        => MakingResults.Of(document, body).Making?.MaterialId is { } id ? DataSheetResults.Find(document, id) : null;

    // ADR-0882: the hold of a screw that passes, when its thread is in one body only.
    private static ScrewHold.Hold? HoldOf(Document document, List<ScrewCrossing> crossings, ScrewTable.Size size, ScrewSizes sizes,
        (double Low, double High) engagement, bool countersunk, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n)
    {
        var tapped = crossings.Where(crossing => crossing.Class == ScrewTable.Tapped).ToList();
        if (tapped.Select(crossing => crossing.BodyId).Distinct().Count() != 1)
            return null;
        var first = crossings[0];
        var parts = crossings.Where(crossing => crossing.BodyId == first.BodyId).ToList();
        var (lidPull, lidIsFull) = PullOf(document, first.BodyId);
        var (pull, isFull) = PullOf(document, tapped[0].BodyId);

        // The least section of the first piece must go around the whole head. The cone of a countersunk head has no rule here, so it has no low side.
        var isWhole = lidIsFull && !countersunk && first.From <= Touch && Reach(document, first, first.From, first.To, o, n) >= sizes.Head.Diameter / 2;
        // A piece between the first one and the thread can hold the head too. Its strength is not calculated, so the first piece then has no high side.
        var isAlone = crossings.First(crossing => crossing.BodyId == tapped[0].BodyId).From <= parts[^1].To + Touch
            && crossings.All(crossing => crossing.From >= tapped[0].From || crossing.BodyId == first.BodyId || crossing.BodyId == tapped[0].BodyId);
        var lid = new ScrewHold.Lid(
            Between(isWhole ? first.To - first.From : null, isAlone ? parts.Sum(part => part.To - part.From) : null),
            LowHigh.Exact(first.HoleDiameter ?? 0), Between(countersunk ? null : sizes.Bearing, sizes.Head.Diameter), lidPull);

        // A body is no round boss, so the nearest face gives a low side only.
        var boss = 2 * Reach(document, tapped[0], tapped[0].From, tapped[^1].To, o, n);
        var thread = new ScrewHold.Plastic(LowHigh.Exact(size.Diameter), Between(isFull ? engagement.Low : null, engagement.High),
            Between(tapped.Min(part => part.HoleDiameter), tapped.Max(part => part.HoleDiameter)), Between(boss, null), pull);
        return ScrewHold.Of(thread, lid, ScrewHold.Core(size));
    }

    private static LowHigh Between(double? low, double? high) => new(low, null, high, ValueState.Measured);

    // The strength of the material of a body, and if the body is solid. A filling that is not full or not known gives no solid length.
    private static (LowHigh Pull, bool IsFull) PullOf(Document document, Guid bodyId)
    {
        var making = MakingResults.Of(document, document.Bodies.First(body => body.Handle.Id == bodyId)).Making;
        var values = making?.MaterialId is { } id && DataSheetResults.Find(document, id) is { } sheet ? DataValues.InEffect(sheet) : [];
        return (ScrewHold.PullOf(Strength("strengthInPlane"), Strength("strengthAcross")), making?.Filling == MakingRecord.Full);

        LowHigh Strength(string key) => values.FirstOrDefault(value => value.Key == key && value.Condition == MakingRecord.Full) is { } value
            ? DataValues.Numbers(value, "MPa") : new LowHigh(null, null, null, ValueState.Unknown);
    }

    // The least distance from the axis to a face of the body of the crossing, between two places along the axis. The wall of the hole itself is not counted.
    private static double Reach(Document document, ScrewCrossing crossing, double from, double to, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n)
    {
        var body = document.Bodies.First(other => other.Handle.Id == crossing.BodyId);
        var curves = KernelProjection.Curves(document, crossing.BodyId);
        var space = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), from + Touch, to - Touch, 0);
        var solid = MeasureTarget.SolidOf(document, body).Item1!;
        var bent = BentFaces(solid);
        return solid.Polygons
            .Where(piece => curves.GetValueOrDefault(piece.Tag) is not { Kind: Drawing.SideCurveKind.Cylinder } wall || !About(wall, o, n)
                || wall.Radius.ToDouble() > (crossing.HoleDiameter / 2) + Touch)
            .Min(piece =>
            {
                var points = piece.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
                // A flat piece of a round face is not on the true face.
                return space.ConeRoom(points, piece.Plane.Normal.ToDoubles(), 0) - Slack(curves.GetValueOrDefault(piece.Tag), piece, points, bent).Before;
            }) ?? 0;
    }

    private static string Text(double number) => number.ToString("0.##", CultureInfo.InvariantCulture);

    private static (double X, double Y, double Z) At(Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, double t)
        => (o.X + (t * n.X), o.Y + (t * n.Y), o.Z + (t * n.Z));

    internal readonly record struct Line(Vector3R Origin, Vector3R Direction)
    {
        public Rational At(Vector3R p) => (p - Origin).Dot(Direction);
    }

    // ADR-0305 item 3: the part along the axis, from From to To, in which a face of the solid enters the cylinder of the radius about the axis,
    // or null. In each room the radius is at most the inner radius of its hole, because the wall of the hole itself is no obstacle. The ends
    // are the ends of the faces that enter, so the part can be longer than the true one.
    private static (double Low, double High)? Entered(
        KernelSolid solid, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, double from, double to, double radius, IReadOnlyList<(double From, double To, double Inner)> rooms)
    {
        var cuts = rooms.SelectMany(room => new[] { room.From, room.To }).Where(at => at > from && at < to).Concat([from, to]).Distinct().Order().ToList();
        (double Low, double High)? found = null;
        for (var i = 0; i + 1 < cuts.Count; i++)
        {
            var middle = (cuts[i] + cuts[i + 1]) / 2;
            var free = rooms.Where(room => room.From < middle && middle < room.To).Select(room => room.Inner).Append(radius).Min();
            var space = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), cuts[i] + Touch, cuts[i + 1] - Touch, free - Touch);
            foreach (var piece in solid.Polygons)
            {
                if (space.Entered([.. piece.Vertices.Select(vertex => vertex.ToDoubles())], piece.Plane.Normal.ToDoubles()) is var (_, low, high))
                    found = found is var (first, last) ? (Math.Min(first, low), Math.Max(last, high)) : (low, high);
            }
        }

        return found;
    }

    private static double? Least(double? a, double? b) => a is { } x && b is { } y ? Math.Min(x, y) : a ?? b;

    // R-0111: the room of the cone of a countersunk head. Around is the room to the round walls about the axis. Low and High are the least and the
    // largest value that the room to each other face can have: a flat piece of a round face is not on the true face. Null is no such face.
    private sealed record Room(double? Around, double? Low, double? High)
    {
        public Room With(Room other) => new(Least(Around, other.Around), Least(Low, other.Low), Least(High, other.High));
    }

    // The room between a body and the cone, from the seat to the shank.
    private static Room ConeRoom(
        Document document, Guid body, KernelSolid solid, Line line, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, ScrewTable.Head head, double shank)
    {
        var curves = KernelProjection.Curves(document, body);
        var walls = curves.Values.Where(curve => curve.Kind != Drawing.SideCurveKind.Sphere && About(curve, o, n)).ToHashSet();
        var bent = BentFaces(solid);
        var slope = Slope(head, shank);
        var cone = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), Touch, head.Height, (head.Diameter / 2) - (slope * Touch));
        var least = new Room(null, null, null);
        // Only the part of a wall that goes around the axis holds the head on all sides. Another part is a face beside the head.
        foreach (var wall in solid.Polygons.Where(piece => curves.GetValueOrDefault(piece.Tag) is { } curve && walls.Contains(curve)).GroupBy(piece => piece.Tag))
        {
            foreach (var part in Parts([.. wall], line))
            {
                var open = Span(curves[wall.Key], part.From, part.To);
                var closed = part.Closed.Select(ring => Span(curves[wall.Key], ring.From, ring.To)).Aggregate((double?)null, Least);
                least = least.With(new Room(closed, open, open));
            }
        }

        foreach (var piece in solid.Polygons)
        {
            var points = piece.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
            var curve = curves.GetValueOrDefault(piece.Tag);
            if (curve is not null && walls.Contains(curve))
                continue;
            if (cone.ConeRoom(points, piece.Plane.Normal.ToDoubles(), shank / 2) is { } room)
            {
                var (before, behind) = Slack(curve, piece, points, bent);
                least = least.With(new Room(null, room - before, room + behind));
            }
        }

        return least;

        double? Span(Drawing.SideCurve wall, double from, double to)
        {
            var (low, high) = (Math.Max(from, cone.From), Math.Min(to, cone.To));
            return low <= high ? Math.Min(Wall(wall, low), Wall(wall, high)) : null;
        }

        double Wall(Drawing.SideCurve wall, double at)
        {
            var radius = wall.Radius.ToDouble();
            if (wall.Kind == Drawing.SideCurveKind.Cone)
            {
                var (from, to) = (cone.At(wall.Base.ToDoubles()), cone.At((wall.Base + wall.Axis).ToDoubles()));
                radius *= (to - at) / (to - from);
            }

            return radius - (head.Diameter / 2) + (slope * at);
        }
    }

    // How much the radius of the cone gets smaller for one unit along the axis.
    private static double Slope(ScrewTable.Head head, double shank) => (head.Diameter - shank) / 2 / head.Height;

    private static double Longest(List<(double X, double Y, double Z)> points)
        => Math.Sqrt(points.SelectMany(_ => points, (a, b) => ((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)) + ((a.Z - b.Z) * (a.Z - b.Z))).Max());

    // How far the true round face can be in front of its flat piece (a bar) and behind it (a hole).
    private static (double Before, double Behind) Slack(
        Drawing.SideCurve? curve, KernelPolygon piece, List<(double X, double Y, double Z)> points, HashSet<FaceTag> bent)
        => curve is not null ? Sagitta(curve, piece) : bent.Contains(piece.Tag) ? (Bent * Longest(points), Bent * Longest(points)) : (0, 0);

    private static HashSet<FaceTag> BentFaces(KernelSolid solid) => solid.Polygons.GroupBy(piece => piece.Tag)
        .Where(face => face.Any(piece => !piece.Plane.Normal.Cross(face.First().Plane.Normal).IsZero)).Select(face => face.Key).ToHashSet();

    private static (double Before, double Behind) Sagitta(Drawing.SideCurve curve, KernelPolygon piece)
    {
        var (normal, radius) = (piece.Plane.Normal.ToDoubles(), curve.Radius.ToDouble());
        var middle = (piece.Vertices[0] - curve.Base).Dot(piece.Plane.Normal);
        var across = (normal.X * normal.X) + (normal.Y * normal.Y) + (normal.Z * normal.Z);
        if (curve.Kind != Drawing.SideCurveKind.Sphere)
        {
            var axis = GetConnectorsQueryHandler.Unit(curve.Axis);
            var along = (normal.X * axis.X) + (normal.Y * axis.Y) + (normal.Z * axis.Z);
            across -= along * along;
        }

        var gap = Math.Max(0, radius - (Math.Abs(middle.ToDouble()) / Math.Sqrt(across)));
        return middle.Sign > 0 ? (gap, 0) : (0, gap);
    }

    // R-0111: a head in a countersink that is a little wide goes lower by the drop. True when something is then in the way of the shank or of the tip.
    private static bool Stopped(Document document, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, Line line, ScrewTable.Size size, double clearance, double end, double drop)
        => LogOrder.Bodies(document).Any(body =>
        {
            if (MeasureTarget.SolidOf(document, body).Solid is not { } solid)
                return false;
            return InTheWay(solid, Holes(document, body.Handle.Id, solid, line, o, n), line, o, n, size, clearance, end, drop);
        });

    // True when the body has material in the way of the tip, from the end of the screw over the drop. A tapped or a clearance hole is room.
    private static bool InTheWay(KernelSolid solid, List<Hole> holes, Line line, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, ScrewTable.Size size, double clearance, double end, double drop)
    {
        var rooms = holes.Where(hole => ScrewTable.ClassOf(size, hole.Diameter, clearance) != ScrewTable.Overlap).Select(hole => (hole.From, hole.To, hole.Inner));
        return Material(solid, line).Any(part => part.To > end && part.From < end + drop)
            || Entered(solid, o, n, end, end + drop, size.Diameter / 2, [.. rooms]) is not null;
    }

    // Item 2: true when the axis of the round face is the axis of the screw.
    private static bool About(Drawing.SideCurve curve, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n)
    {
        var a = GetConnectorsQueryHandler.Unit(curve.Axis);
        if (1 - Math.Abs((a.X * n.X) + (a.Y * n.Y) + (a.Z * n.Z)) > Parallel)
            return false;
        var (bx, by, bz) = curve.Base.ToDoubles();
        var (wx, wy, wz) = (bx - o.X, by - o.Y, bz - o.Z);
        var along = (wx * n.X) + (wy * n.Y) + (wz * n.Z);
        return (wx * wx) + (wy * wy) + (wz * wz) - (along * along) <= OnAxis * OnAxis;
    }

    // Item 2: one hole of a body on the axis: its part along the axis, its diameter, and the least distance of its flat pieces from the axis. Closed
    // are the parts in which its wall goes around the axis (ADR-0305 item 3).
    private sealed record Hole(double From, double To, double Diameter, double Inner, IReadOnlyList<(double From, double To)> Closed);

    // Item 2: each hole of the body on the axis. A wall that a slot cuts in two along the axis gives two holes.
    private static List<Hole> Holes(
        Document document, Guid body, KernelSolid solid, Line line, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n)
    {
        var holes = new List<Hole>();
        var axis = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), 0, 0, 0);
        foreach (var (tag, curve) in KernelProjection.Curves(document, body))
        {
            if (curve.Kind != Drawing.SideCurveKind.Cylinder || !About(curve, o, n))
                continue;
            // ADR-0305 item 3.3: a round face that turns outward is a bar or a round edge, and no hole.
            var wall = solid.Polygons.Where(polygon => polygon.Tag == tag && (polygon.Vertices[0] - curve.Base).Dot(polygon.Plane.Normal).Sign < 0).ToList();
            if (wall.Count == 0)
                continue;
            var inner = wall.Min(polygon =>
            {
                var points = polygon.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
                return points.Select((point, i) => axis.NearestOf(point, points[(i + 1) % points.Count]).Distance).Min();
            });
            holes.AddRange(Parts(wall, line).Select(part => new Hole(part.From, part.To, 2 * curve.Radius.ToDouble(), inner, part.Closed)));
        }

        return holes;
    }

    // ADR-0305 item 3: the parts of the axis beside which the wall has a face, each with its closed parts. Between two places of a vertex the cut of the wall across the
    // axis has the same form: it is closed when each end of each of its segments is the end of another one.
    internal static IEnumerable<(double From, double To, IReadOnlyList<(double From, double To)> Closed)> Parts(IReadOnlyList<KernelPolygon> wall, Line line)
    {
        const double same = 1e-7;
        var pieces = wall.Select(polygon => polygon.Vertices.Select(vertex => (At: line.At(vertex).ToDouble(), Point: vertex.ToDoubles())).ToList()).ToList();
        var levels = pieces.SelectMany(piece => piece.Select(vertex => vertex.At)).Distinct().Order().ToList();
        var parts = new List<(double From, double To, List<(double From, double To)> Closed)>();
        for (var i = 0; i + 1 < levels.Count; i++)
        {
            var (from, to) = (levels[i], levels[i + 1]);
            if (to - from <= same)
                continue;
            var ends = pieces.SelectMany(piece => Cut(piece, (from + to) / 2)).ToList();
            if (ends.Count == 0)
                continue;
            if (parts.Count == 0 || from - parts[^1].To > same)
                parts.Add((from, to, []));
            parts[^1] = parts[^1] with { To = to };
            if (!ends.All(end => ends.Count(other => Math.Abs(other.X - end.X) + Math.Abs(other.Y - end.Y) + Math.Abs(other.Z - end.Z) <= same) > 1))
                continue;
            var closed = parts[^1].Closed;
            if (closed.Count > 0 && from - closed[^1].To <= same)
                closed[^1] = closed[^1] with { To = to };
            else
                closed.Add((from, to));
        }

        return parts.Select(part => (part.From, part.To, (IReadOnlyList<(double, double)>)part.Closed));
    }

    // The two points where the border of the convex piece goes through the height, or none.
    private static IEnumerable<(double X, double Y, double Z)> Cut(List<(double At, (double X, double Y, double Z) Point)> piece, double height)
    {
        for (var i = 0; i < piece.Count; i++)
        {
            var (a, b) = (piece[i], piece[(i + 1) % piece.Count]);
            if (a.At < height == b.At < height)
                continue;
            var s = (height - a.At) / (b.At - a.At);
            yield return (a.Point.X + (s * (b.Point.X - a.Point.X)), a.Point.Y + (s * (b.Point.Y - a.Point.Y)), a.Point.Z + (s * (b.Point.Z - a.Point.Z)));
        }
    }

    // Item 3: each part of the line in the material of the solid. The line crosses each convex piece that it meets in its plane,
    // in or on the border; a piece parallel to the line gives no crossing. Two pieces with the same crossing and the same side
    // (one edge of two pieces) give one crossing. At one place the line enters before it leaves, so a touch at an edge gives a
    // part of no length, which the walk drops.
    internal static List<(double From, double To)> Material(KernelSolid solid, Line line)
    {
        var crossings = new SortedSet<(Rational At, int Side)>(Comparer<(Rational At, int Side)>.Create((x, y) =>
        {
            var at = x.At.CompareTo(y.At);
            return at != 0 ? at : x.Side.CompareTo(y.Side);
        }));
        foreach (var polygon in solid.Polygons)
        {
            var dn = polygon.Plane.Normal.Dot(line.Direction);
            if (dn.Sign == 0)
                continue;
            var t = (polygon.Plane.Offset - polygon.Plane.Normal.Dot(line.Origin)) / dn;
            if (Inside(polygon, line.Origin + (line.Direction * t)))
                crossings.Add((t, dn.Sign));
        }

        var parts = new List<(double, double)>();
        Rational? enter = null;
        foreach (var (at, side) in crossings)
        {
            if (side < 0)
                enter ??= at;
            else if (enter is { } from)
            {
                if (at > from)
                    parts.Add((from.ToDouble(), at.ToDouble()));
                enter = null;
            }
        }

        return parts;
    }

    // True when the point p of the plane of the convex piece is in it or on its border.
    private static bool Inside(KernelPolygon piece, Vector3R p)
    {
        var (positive, negative) = (false, false);
        var vertices = piece.Vertices;
        for (var i = 0; i < vertices.Count; i++)
        {
            var side = (vertices[(i + 1) % vertices.Count] - vertices[i]).Cross(p - vertices[i]).Dot(piece.Plane.Normal).Sign;
            positive |= side > 0;
            negative |= side < 0;
            if (positive && negative)
                return false;
        }

        return true;
    }
}
