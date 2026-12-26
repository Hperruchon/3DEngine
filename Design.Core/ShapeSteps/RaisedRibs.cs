using System.Globalization;
using static System.FormattableString;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0606 (row B6.2, TASK-1209): the ribs of a RepeatShape on one flat face of a solid, in the frame of the body. The first apply, the walk of
// the kernel and the rebuild use it, so each one makes the same ribs. The places are exact rational numbers. This class uses + - * / and
// Math.Sqrt only (CLAUDE.md, determinism rules 1 to 4). ADR-0316: it makes the grooves and the holes too, as ribs that go down from the face, and the
// squares of a grid.
internal sealed class RaisedRibs
{
    // Item 6: a smaller rib has corners that the numbers of the backend and of a STEP file cannot keep apart.
    private const double LeastSize = 0.001;
    private static readonly Rational Least = Rational.FromDouble(LeastSize);
    private static readonly Vector3R Step = new(Least, Least, Least);

    // Item 7: the tool of the backend starts this part of the height inside the body.
    private const int HiddenPart = 8;
    private const double MostHidden = 0.1;

    // A length that misses its limit by this number or less is on the limit, as in RepeatLayout.
    private const double NearLimit = 1e-6;
    private static readonly Rational Near = Rational.FromDouble(NearLimit);

    // A direction with a smaller part along the face, as a square, is square to the face.
    private static readonly Rational Square = new(1, 1_000_000_000_000);

    // A fixed random guid that names the tool of the step in the backend.
    private static readonly Guid ToolKey = new("5c0b7f1e-93d4-4a62-8e57-d1f6a2094b3c");

    // The four sides of a rib: side i goes from corner i to the next one.
    private static readonly string[] SideNames = ["end-a", "side-b", "end-b", "side-a"];

    private const string Top = "top";
    private const string Base = "base";
    private const string Bottom = "bottom";

    // One piece of one copy: the start of the names of its faces, its corners on the face, counter-clockwise from the low end, the planes of its
    // four sides, and its solid from the face to its top.
    internal sealed record Rib(int Copy, string Name, (Rational X, Rational Y)[] Corners, IReadOnlyList<PlaneR> Sides, KernelSolid Solid);

    // Item 3: the frame of the face: U along the row, V from the low end of a copy to its high end, and N out of the body.
    private sealed record Frame(Vector3R Origin, Vector3R U, Vector3R V, Vector3R N)
    {
        public (Rational X, Rational Y) Place(Vector3R point) => ((point - Origin).Dot(U) / U.Dot(U), (point - Origin).Dot(V) / V.Dot(V));

        public Vector3R Point((Rational X, Rational Y) place, Rational height) => Origin + (U * place.X) + (V * place.Y) + (N * height);

        // The point in the numbers of the frame: the place and the height.
        public Vector3R Local(Vector3R point) => Place(point) is var (x, y) ? new(x, y, (point - Origin).Dot(N) / N.Dot(N)) : default;
    }

    // One face of the body in the numbers of the frame.
    private sealed record Place(PlaneR Plane, (double Low, double High) X, (double Low, double High) Y, (double Low, double High) Z, Lazy<IReadOnlyList<Vector3R>> Corners);

    // Item 3: the planes that a side or a top of a rib can take: those of the body, then the upright plane through each edge of the face.
    private sealed class Stops
    {
        private readonly List<(PlaneR Plane, double X, double Y, double Z, double Offset)> _planes;

        public Stops(Frame frame, KernelSolid body, IEnumerable<IReadOnlyList<Vector3R>> loops)
            => _planes = [.. body.Polygons.Select(polygon => polygon.Plane)
                .Concat(loops.SelectMany(loop => loop.Select((corner, i) => PlaneR.Through(corner, loop[(i + 1) % loop.Count], corner + frame.N)!.Value))).Distinct()
                .Select(plane =>
                {
                    var (x, y, z) = new Vector3R(plane.Normal.Dot(frame.U), plane.Normal.Dot(frame.V), plane.Normal.Dot(frame.N)).ToDoubles();
                    var length = Math.Sqrt((x * x) + (y * y) + (z * z));
                    return (plane, x / length, y / length, z / length, (plane.Offset - plane.Normal.Dot(frame.Origin)).ToDouble() / length);
                })];

        // The first plane that misses each of the points by 0.000001 mm or less, or the rib's own plane.
        public PlaneR Or(PlaneR own, params (double X, double Y, double Z)[] points)
        {
            foreach (var (plane, x, y, z, offset) in _planes)
            {
                if (Array.TrueForAll(points, point => Math.Abs((x * point.X) + (y * point.Y) + (z * point.Z) - offset) <= NearLimit))
                    return plane;
            }

            return own;
        }
    }

    private readonly RepeatShapeCommand _repeat;
    private readonly Frame _frame;
    private readonly IReadOnlyList<Rib> _ribs;
    private (KernelSolid? Body, List<Place> Faces) _places = (null, []);

    private RaisedRibs(RepeatShapeCommand repeat, Frame frame, RepeatLayout row, RepeatLayout? second, IReadOnlyList<RepeatCopy> copies, IReadOnlyList<Rib> ribs, Rational fullLength)
    {
        (_repeat, _frame, Row, Second, Copies, _ribs, FullLength) = (repeat, frame, row, second, copies, ribs, fullLength);
        Kernel = KernelSolid.Apart(ribs.Select(rib => rib.Solid));
    }

    public RepeatLayout Row { get; }

    // The row across the first one, in a grid.
    public RepeatLayout? Second { get; }

    // The copies that the person did not leave out. The number of a square of a grid counts through each line across the row.
    public IReadOnlyList<RepeatCopy> Copies { get; }

    // The length of a copy that no sloped edge makes short.
    private Rational FullLength { get; }

    private bool IsSunk => _repeat.Shape != RepeatShapeCommand.Rib;

    private bool IsHole => _repeat.Shape == RepeatShapeCommand.Hole;

    // Two lengths from the face to the end of a rib, as heights. A groove goes the other way.
    private (double Low, double High) Band(double from, double to) => IsSunk ? (-to, -from) : (from, to);

    // Item 4: the ribs as one solid of the owned kernel. They stand on the face, with no part inside the body. Grooves are the space that leaves it.
    public KernelSolid Kernel { get; }

    // Item 6: the reason that the values of the command are wrong on each face, or null.
    public static string? ValueFault(RepeatShapeCommand repeat)
    {
        ArgumentNullException.ThrowIfNull(repeat);
        var mode = repeat.Mode ?? RepeatShapeCommand.Spacing;
        if (repeat.Shape is not (RepeatShapeCommand.Rib or RepeatShapeCommand.Groove or RepeatShapeCommand.Hole))
            return $"The shape '{repeat.Shape}' is not known: the shape is '{RepeatShapeCommand.Rib}', '{RepeatShapeCommand.Groove}' or '{RepeatShapeCommand.Hole}'.";
        if (repeat.Section is { } section && section != RepeatShapeCommand.Rectangle)
            return $"The section '{section}' is not known: the section is '{RepeatShapeCommand.Rectangle}'.";
        if (mode is not (RepeatShapeCommand.Spacing or RepeatShapeCommand.FixedCount or RepeatShapeCommand.Fixed))
            return $"The mode '{mode}' is not known: the mode is '{RepeatShapeCommand.Spacing}', '{RepeatShapeCommand.FixedCount}' or '{RepeatShapeCommand.Fixed}'.";
        if (!(double.IsFinite(repeat.Width) && repeat.Width >= LeastSize && double.IsFinite(repeat.Height) && repeat.Height >= LeastSize))
            return "The width and the height must be finite and at least 0.001 mm.";
        if (new[] { repeat.Margin, repeat.MarginLow ?? 0, repeat.MarginHigh ?? 0, repeat.Clearance ?? 0 }.Any(length => !(double.IsFinite(length) && length >= 0)))
            return "The margins and the clearance must be finite and not below zero.";
        if (!(double.IsFinite(repeat.DirectionX) && double.IsFinite(repeat.DirectionY) && double.IsFinite(repeat.DirectionZ)))
            return "The direction must be finite.";

        if (IsGrid(repeat) && (repeat.MarginLow ?? repeat.MarginHigh) is not null)
            return "A grid takes no low margin and no high margin: its margin is the same at each edge.";
        if (LeftOut(repeat) is null)
            return "The copies to leave out are numbers with commas, as '2,5' in a row and '2:3,4:1' in a grid. The first copy is 0.";
        return RowFault(repeat.Pitch, repeat.Count, "") ?? (IsGrid(repeat) ? RowFault(repeat.Pitch2, repeat.Count2, " across the row") : null);

        // A value that the mode does not use is refused, so no number of the person is left out in silence.
        string? RowFault(double? pitch, long? count, string across)
        {
            if ((mode == RepeatShapeCommand.FixedCount) == pitch is not null)
                return mode == RepeatShapeCommand.FixedCount ? $"The mode 'count' takes no pitch{across}: the pitch follows the count." : $"The mode '{mode}' needs a pitch{across}.";
            if ((mode == RepeatShapeCommand.Spacing) == count is not null)
                return mode == RepeatShapeCommand.Spacing ? $"The mode 'spacing' takes no count{across}: the count follows the pitch." : $"The mode '{mode}' needs a count{across}.";
            if (pitch is { } length && !double.IsFinite(length))
                return $"The pitch{across} must be finite.";
            return count < 1 ? $"The count{across} must be at least 1." : null;
        }
    }

    private static bool IsGrid(RepeatShapeCommand repeat) => repeat.Pitch2 is not null || repeat.Count2 is not null;

    // The copies that the person leaves out, or null when the text is wrong. The second number of a copy of a row is 0.
    private static IReadOnlyList<(int Along, int Across)>? LeftOut(RepeatShapeCommand repeat)
    {
        List<(int, int)> copies = [];
        foreach (var text in repeat.Skip?.Split(',', StringSplitOptions.TrimEntries) ?? [])
        {
            var parts = text.Split(':');
            var second = 0;
            if (parts.Length != (IsGrid(repeat) ? 2 : 1) || !IsNumber(parts[0], out var first) || (parts.Length == 2 && !IsNumber(parts[1], out second)))
                return null;
            copies.Add((first, second));
        }

        return copies;

        static bool IsNumber(string text, out int number) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }

    // Items 5 and 8: the ribs and the new solid of the kernel, or the code and the reason of the refusal. The first apply and the rebuild call it.
    public static (RaisedRibs? Ribs, KernelSolid? Result, string? Code, string? Message) Made(RepeatShapeCommand repeat, KernelSolid body, KernelWalk walk)
    {
        ArgumentNullException.ThrowIfNull(repeat);

        // A round side with one flat facet is one plane, and it is curved in the design. A torus gives no curve, so its name says it.
        var tag = new FaceTag(repeat.FeatureId, repeat.Element, repeat.ItemId);
        if (tag.Element == SurfaceStep.Element || KernelProjection.CurvesOf(walk, repeat.BodyId).ContainsKey(tag))
            return (null, null, DiagnosticCodes.RepeatFaceCurved, $"The face '{tag}' of the body '{repeat.BodyId}' is curved, and a row goes on a flat face.");
        var (ribs, code, message) = Of(repeat, body);
        if (ribs is null)
            return (null, null, code, message);
        var result = KernelProjection.Boolean(walk.Document, repeat, body, ribs.Kernel);
        return ribs.Fault(body, result) is var (fault, reason) ? (null, null, fault, reason) : (ribs, result, null, null);
    }

    // Items 3 and 5: the ribs of the command on the face in the solid of the body, or the code and the reason of the refusal.
    public static (RaisedRibs? Ribs, string? Code, string? Message) Of(RepeatShapeCommand repeat, KernelSolid body)
    {
        ArgumentNullException.ThrowIfNull(repeat);
        ArgumentNullException.ThrowIfNull(body);
        var tag = new FaceTag(repeat.FeatureId, repeat.Element, repeat.ItemId);
        var face = body.Polygons.Where(polygon => polygon.Tag == tag).ToList();
        if (face.Count == 0)
            return (null, DiagnosticCodes.RepeatFaceNotFound, $"The body '{repeat.BodyId}' has no face '{tag}'.");
        if (face.Any(piece => piece.Plane != face[0].Plane))
            return (null, DiagnosticCodes.RepeatFaceCurved, $"The face '{tag}' of the body '{repeat.BodyId}' is not one plane, and a row goes on a flat face.");

        // Item 3: the direction goes on the plane exactly, and each axis takes the double nearest to the unit length.
        var n = face[0].Plane.Normal;
        // The largest part of the direction becomes 1, so a very small or a very large one is as good as each other one.
        var direction = Vector3R.FromDoubles(repeat.DirectionX, repeat.DirectionY, repeat.DirectionZ);
        var largest = Math.Max(Math.Abs(repeat.DirectionX), Math.Max(Math.Abs(repeat.DirectionY), Math.Abs(repeat.DirectionZ)));
        if (largest > 0)
            direction *= Rational.One / Rational.FromDouble(largest);
        var along = direction - (n * (direction.Dot(n) / n.Dot(n)));
        if (along.Dot(along) <= direction.Dot(direction) * Square)
            return (null, DiagnosticCodes.RepeatValueInvalid, "The direction is zero, or it is square to the face. The row goes along the face.");
        var frame = new Frame(face[0].Vertices[0], Unit(along), Unit(n.Cross(along)), Unit(n));

        var border = Brep.Loops(body, tag);
        var loops = border.Select(loop => (IReadOnlyList<(Rational X, Rational Y)>)[.. loop.Select(frame.Place)]).ToList();
        var corners = loops.SelectMany(loop => loop).ToList();
        var (bottom, height) = (corners.Min(corner => corner.Y), corners.Max(corner => corner.Y) - corners.Min(corner => corner.Y));
        var width = Rational.FromDouble(repeat.Width);
        var row = Layout(repeat, corners.Max(corner => corner.X) - corners.Min(corner => corner.X), repeat.Pitch, repeat.Count, out var refusal);
        if (row is null)
            return Refused(repeat, repeat.Count, refusal!);
        var second = IsGrid(repeat) ? Layout(repeat, height, repeat.Pitch2, repeat.Count2, out refusal) : null;
        if (refusal is not null)
            return Refused(repeat, repeat.Count2, refusal);
        if (second is not null && (long)row.Copies * second.Copies > PatternSteps.MostCopies)
            return Refused(repeat, null, new RepeatRefusal(RepeatRefusalReason.TooMany));

        var (low, high) = (Rational.FromDouble(repeat.MarginLow ?? 0), Rational.FromDouble(repeat.MarginHigh ?? 0));
        var made = row.Pieces(loops, Rational.FromDouble(repeat.Clearance ?? repeat.Width), low, high, second is null ? null : width);
        if (second is not null)
            made = [.. made.SelectMany(line => Enumerable.Range(0, second.Copies).Select(across => Cell(line, across)))];

        // ADR-0316: a square of a grid is there when it has its whole place on the face.
        RepeatCopy Cell(RepeatCopy line, int across)
        {
            var from = bottom + second.StartOf(across);
            var hasPlace = line.Pieces.Any(piece => piece.From <= from + Near && from + width <= piece.To + Near);
            return new RepeatCopy((line.Number * second.Copies) + across, line.Start, hasPlace ? [(from, from + width)] : [], line.IsCut && !hasPlace);
        }

        var leftOut = LeftOut(repeat)!.Where(copy => copy.Along < row.Copies && copy.Across < (second?.Copies ?? 1)).Select(copy => (copy.Along * (second?.Copies ?? 1)) + copy.Across).ToHashSet();
        if (leftOut.Count == made.Count)
            return (null, DiagnosticCodes.RepeatValueInvalid, "Each copy is left out. At least one copy must stay.");
        IReadOnlyList<RepeatCopy> copies = [.. made.Where(copy => !leftOut.Contains(copy.Number))];
        var stops = new Stops(frame, body, border);
        var ribs = copies.SelectMany(copy => copy.Pieces.Select((piece, i) => Made(repeat, frame, stops, copy.Number, second is null ? $"r{copy.Number}/{i}" : $"r{copy.Number / second.Copies}/{copy.Number % second.Copies}",
            [(copy.Start, End(copy, piece.From)), (copy.Start + width, End(copy, piece.From)), (copy.Start + width, End(copy, piece.To)), (copy.Start, End(copy, piece.To))]))).ToList();

        // RepeatLayout does not read the last 0.000001 mm of a face, so a rib at a corner with a sloped edge would go beyond the corner by a part of that.
        Rational End(RepeatCopy copy, Rational place) => corners.Where(corner => IsNear(corner.Y, place) && (IsNear(corner.X, copy.Start) || IsNear(corner.X, copy.Start + width)))
            .Select(corner => corner.Y).Append(place).First();
        return ribs.Count == 0
            ? (null, DiagnosticCodes.RepeatNoRoom, second is null ? $"No {repeat.Shape} has a free piece of two widths on this face." : $"No {repeat.Shape} of the grid has its whole place on this face.")
            : (new RaisedRibs(repeat, frame, row, second, copies, ribs, second is null ? height - low - high : width), null, null);
    }

    private static RepeatLayout? Layout(RepeatShapeCommand repeat, Rational length, double? pitch, long? given, out RepeatRefusal? refusal)
    {
        var (width, margin) = (Rational.FromDouble(repeat.Width), Rational.FromDouble(repeat.Margin));
        var count = (int)Math.Min(given ?? 0, PatternSteps.MostCopies + 1L);
        return repeat.Mode switch
        {
            RepeatShapeCommand.FixedCount => RepeatLayout.Count(length, margin, width, count, PatternSteps.MostCopies, out refusal),
            RepeatShapeCommand.Fixed => RepeatLayout.Fixed(length, margin, width, Rational.FromDouble(pitch!.Value), count, PatternSteps.MostCopies, out refusal),
            _ => RepeatLayout.Spacing(length, margin, width, Rational.FromDouble(pitch!.Value), PatternSteps.MostCopies, out refusal),
        };
    }

    private static (RaisedRibs? Ribs, string? Code, string? Message) Refused(RepeatShapeCommand repeat, long? count, RepeatRefusal refusal) => refusal.Reason switch
    {
        RepeatRefusalReason.TooMany => (null, DiagnosticCodes.RepeatTooMany, $"A row or a grid has at most {PatternSteps.MostCopies} {repeat.Shape}s."),
        RepeatRefusalReason.NoRoom => (null, DiagnosticCodes.RepeatNoRoom, refusal.Fits is { } fits
            ? Invariant($"{count} {repeat.Shape}s would touch: their pitch would be {Millimetres(refusal.Pitch!.Value)} mm, and the width is {repeat.Width} mm. There is room for {fits}.")
            : $"The row needs {Millimetres(refusal.Needs!.Value)} mm, and the face has {Millimetres(refusal.Has!.Value)} mm between its two margins."),
        _ => (null, DiagnosticCodes.RepeatValueInvalid, $"The pitch goes from the start of one {repeat.Shape} to the start of the next one, so it must be larger than the width."),
    };

    // Item 8: the code and the reason that the ribs are not whole on the body, or null. Result is the solid of the kernel with the ribs.
    public (string Code, string Message)? Fault(KernelSolid body, KernelSolid? result)
    {
        ArgumentNullException.ThrowIfNull(body);
        var met = IsHole ? NotThrough(body) : Met(body, NearLimit, _repeat.Height + NearLimit);
        if (met.Count == 0 && result is not null)
            met = BrokenRibs(result);
        if (met.Count > 0 || result is null || !HasTheVolume(body, result))
            return (DiagnosticCodes.RepeatNotWhole, (IsHole
                ? Invariant($"A hole does not go through one flat wall. Its depth goes at least {Hidden} mm out of the wall, and it stops before the next shape of the body")
                : IsSunk ? "A groove goes through the wall, or into another shape of the body"
                : "A rib goes into another shape of the body, or it touches one with its top") + Where(met));
        var pinched = Pinched(body);
        if (pinched.Count > 0)
            return (DiagnosticCodes.RepeatNotWhole, (IsSunk
                ? $"A {_repeat.Shape} is open at a side, and not on the whole of it. A margin keeps it away from the edge and from the other shapes of the body"
                : "A rib touches a wall of the body with an edge only. A margin at its ends or a clearance keeps it away from the wall") + Where(pinched));

        // Item 7: the kernel needs no part inside the body, and the backend does.
        var thin = Met(body, -Hidden, -NearLimit);
        return thin.Count == 0 ? null : (DiagnosticCodes.RepeatNotWhole, IsSunk
            ? Invariant($"Above the face, a shape of the body is nearer than {Hidden} mm{Where(thin)}")
            : Invariant($"Behind the face, the body is thinner than {Hidden} mm, or an edge of the face is sharper than a right angle and needs a margin{Where(thin)}"));
    }

    private double Skipped => Math.Min(LeastSize, _repeat.Height / 3);

    private double Hidden => Math.Min(_repeat.Height / HiddenPart, MostHidden);

    private string Where(IReadOnlyList<Rib> ribs)
    {
        if (ribs.Count == 0)
            return ".";
        var (x, y) = ribs[0].Corners.Aggregate((a, b) => (a.X + b.X, a.Y + b.Y));
        var (px, py, pz) = _frame.Point((x / 4, y / 4), Rational.Zero).ToDoubles();
        return Invariant($": {Numbers(ribs.Select(rib => rib.Copy))}. The middle of the {(IsSunk ? "mouth" : "foot")} of the first one is ({px:0.###}, {py:0.###}, {pz:0.###}) in the frame of the body.");
    }

    // Item 8, check 1: the body gets the volume of the ribs above the face, or it loses the volume of the grooves. The two sides are fractions with no
    // rounding. A hole goes out of the wall, so NotThrough holds its volume.
    internal bool HasTheVolume(KernelSolid body, KernelSolid result)
        => IsHole || (IsSunk ? body.Volume() - result.Volume() : result.Volume() - body.Volume()) == Kernel.Volume();

    // ADR-0316: the holes that do not leave the wall by one flat face as large as the hole. An other face of the body on the way is another shape.
    private IReadOnlyList<Rib> NotThrough(KernelSolid body)
        => [.. Parts(body, NearLimit, _repeat.Height + NearLimit, -NearLimit).Where(met =>
        {
            var heights = met.Parts.SelectMany(part => part.Corners).Select(corner => corner.Z).ToList();
            var (from, to) = (met.Rib.Corners[0], met.Rib.Corners[2]);
            var area = met.Parts.Aggregate(Rational.Zero, (sum, part) => sum + AreaOf([.. part.Corners.Select(corner => (corner.X, corner.Y))]));
            return heights.Count == 0 || heights.Max() - heights.Min() > Near || heights.Min() < Rational.FromDouble(Hidden - _repeat.Height)
                || area != (to.X - from.X - (2 * Near)) * (to.Y - from.Y - (2 * Near));
        }).Select(met => met.Rib)];

    // Item 8, check 2: the ribs whose top is not whole in the result, or whose foot is not on the body. The floor of a groove is its top, and a hole has none.
    internal IReadOnlyList<Rib> BrokenRibs(KernelSolid result)
    {
        var areas = result.Polygons.Where(polygon => polygon.Tag.Feature == _repeat.CommandId).GroupBy(polygon => polygon.Tag.Element)
            .ToDictionary(group => group.Key, group => Area(group));
        return [.. _ribs.Where(rib => (IsSunk ? $"{rib.Name}/{Bottom}" : $"{rib.Name}/{Top}") is var top && (areas.ContainsKey($"{rib.Name}/{Base}") || (IsHole
            ? areas.ContainsKey(top)
            : areas.GetValueOrDefault(top) != Area(rib.Solid.Polygons.Where(polygon => polygon.Tag.Element == top)) * (IsSunk ? -1 : 1))))];
    }

    // The area of polygons of the top of a rib.
    private Rational Area(IEnumerable<KernelPolygon> polygons)
        => polygons.Aggregate(Rational.Zero, (sum, polygon) => sum + Enumerable.Range(0, polygon.Vertices.Count)
            .Aggregate(Rational.Zero, (area, i) => area + polygon.Vertices[i].Cross(polygon.Vertices[(i + 1) % polygon.Vertices.Count]).Dot(_frame.N))) / 2;

    // The ribs that a face of the body meets between two heights above the face. The sides of a rib leave out the last 0.000001 mm, so a face that
    // only touches a side is not met.
    private IReadOnlyList<Rib> Met(KernelSolid body, double low, double high)
        => [.. Parts(body, low, high, -NearLimit).Where(met => met.Parts.Count > 0).Select(met => met.Rib)];

    // Item 8, check 4: the ribs that touch the body beside a common surface. A part of a wall that touches a rib must lie on a side of it, or beside a
    // part that does. The first 0.001 mm above the face is left out, or a third of the height when this is less, because each wall that leans away
    // from the rib starts at its foot.
    private IReadOnlyList<Rib> Pinched(KernelSolid body)
        => [.. Parts(body, Skipped, _repeat.Height + NearLimit, NearLimit).Where(met =>
        {
            var common = met.Parts.Where(part => met.Rib.Sides.Any(side => IsOn(part.Plane, side)) && Extent(part.Corners, corner => corner.Z) > Rational.FromDouble(Skipped)
                && (Extent(part.Corners, corner => corner.X) > Least || Extent(part.Corners, corner => corner.Y) > Least)).ToList();
            if (IsSunk && Enumerable.Range(0, 4).Any(side => IsOpenInPart(met.Rib, side, met.Parts)))
                return true;

            // The hole leaves the wall by a level face, and NotThrough reads it.
            return met.Parts.Except(common).Where(part => !IsHole || Extent(part.Corners, corner => corner.Z) > Near).Any(part => part.Corners.Append(part.Corners.Aggregate((a, b) => a + b) * (Rational.One / part.Corners.Count))
                .Any(corner => !common.Any(side => InBox(side.Corners, corner - Step, corner + Step) is not null)));

            static Rational Extent(IReadOnlyList<Vector3R> corners, Func<Vector3R, Rational> of) => corners.Max(of) - corners.Min(of);
        }).Select(met => met.Rib)];

    // ADR-0316: a side of a groove is closed, or it leaves the body on the whole of it. A side of a hole is closed. The body ends at a face that looks away from the groove.
    private bool IsOpenInPart(Rib rib, int side, IEnumerable<(PlaneR Plane, IReadOnlyList<Vector3R> Corners)> parts)
    {
        var isAlongRow = side % 2 == 0;
        var outward = (isAlongRow ? _frame.V : _frame.U) * (side is 0 or 3 ? -Rational.One : Rational.One);
        var open = parts.Where(part => IsOn(part.Plane, rib.Sides[side]) && part.Plane.Normal.Dot(outward).Sign > 0)
            .Aggregate(Rational.Zero, (sum, part) => sum + AreaOf([.. part.Corners.Select(corner => (isAlongRow ? corner.X : corner.Y, corner.Z))]));
        var (from, to) = (rib.Corners[0], rib.Corners[2]);
        var (length, height) = (isAlongRow ? to.X - from.X : to.Y - from.Y, Rational.FromDouble(_repeat.Height - Skipped));
        var least = Near * 4 * (length + height);
        return open > least && (IsHole || open < (length * height) - least);
    }

    // The area of a flat polygon, with no sign.
    private static Rational AreaOf(IReadOnlyList<(Rational X, Rational Y)> corners)
    {
        var twice = Enumerable.Range(0, corners.Count).Aggregate(Rational.Zero, (sum, i) => corners[(i + 1) % corners.Count] is var next ? sum + (corners[i].X * next.Y) - (corners[i].Y * next.X) : sum);
        return (twice.Sign < 0 ? -twice : twice) / 2;
    }

    // For each rib, the parts of the faces of the body that are in its box between two lengths from the face, in the numbers of the frame. The sides of the box are
    // moved out by a length. The doubles only leave out the faces that are far from the box, and the exact corners of a face are calculated once.
    private IEnumerable<(Rib Rib, List<(PlaneR Plane, IReadOnlyList<Vector3R> Corners)> Parts)> Parts(KernelSolid body, double low, double high, double grown)
    {
        var moved = Rational.FromDouble(grown);
        (low, high) = Band(low, high);
        var faces = Places(body);
        foreach (var rib in _ribs)
        {
            var from = new Vector3R(rib.Corners[0].X - moved, rib.Corners[0].Y - moved, Rational.FromDouble(low));
            var to = new Vector3R(rib.Corners[2].X + moved, rib.Corners[2].Y + moved, Rational.FromDouble(high));
            var (first, last) = (from.ToDoubles(), to.ToDoubles());
            yield return (rib, [.. faces.Where(face => IsBeside(face.X, first.X, last.X) && IsBeside(face.Y, first.Y, last.Y) && IsBeside(face.Z, first.Z, last.Z))
                .Select(face => (face.Plane, Corners: InBox(face.Corners.Value, from, to))).Where(part => part.Corners is not null).Select(part => (part.Plane, part.Corners!))]);
        }

        static bool IsBeside((double Low, double High) face, double from, double to) => face.High >= from - NearLimit && face.Low <= to + NearLimit;
    }

    // The faces of the body in the numbers of the frame: the range of each axis in doubles, and the exact corners when a rib needs them. The checks and
    // the backend read the same body one after the other.
    private List<Place> Places(KernelSolid body)
    {
        if (ReferenceEquals(_places.Body, body))
            return _places.Faces;
        var (origin, u, v, n) = (_frame.Origin.ToDoubles(), _frame.U.ToDoubles(), _frame.V.ToDoubles(), _frame.N.ToDoubles());
        var faces = body.Polygons.Select(polygon =>
        {
            var points = polygon.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
            (double, double) Range((double X, double Y, double Z) axis)
            {
                var along = points.ConvertAll(point => ((point.X - origin.X) * axis.X) + ((point.Y - origin.Y) * axis.Y) + ((point.Z - origin.Z) * axis.Z));
                return (along.Min(), along.Max());
            }

            return new Place(polygon.Plane, Range(u), Range(v), Range(n), new(() => [.. polygon.Vertices.Select(_frame.Local)]));
        }).ToList();
        _places = (body, faces);
        return faces;
    }

    // The part of a convex polygon in the box from one corner to the other, or null.
    private static IReadOnlyList<Vector3R>? InBox(IReadOnlyList<Vector3R> polygon, Vector3R from, Vector3R to)
    {
        IReadOnlyList<Vector3R>? part = polygon;
        foreach (var side in new Func<Vector3R, Rational>[] { p => p.X - from.X, p => to.X - p.X, p => p.Y - from.Y, p => to.Y - p.Y, p => p.Z - from.Z, p => to.Z - p.Z })
            part = part is null ? null : CurvedDistance.Clip(part, side)?.Vertices;
        return part;
    }

    // Item 9: the warning that names the ribs that are not whole on the face, or null.
    public Diagnostic? CutWarning(Guid body)
    {
        var cut = Copies.Where(copy => copy.IsCut && copy.Pieces.Count > 0).Select(copy => copy.Number).ToList();
        var noCopy = LeftOut(_repeat)!.Where(copy => copy.Along >= Row.Copies || copy.Across >= (Second?.Copies ?? 1)).Select(copy => Second is null ? $"{copy.Along}" : $"{copy.Along}:{copy.Across}").Distinct().ToList();
        var leftOut = Copies.Where(copy => copy.IsCut && copy.Pieces.Count == 0).Select(copy => copy.Number).ToList();
        var noPlace = Copies.Where(copy => !copy.IsCut && copy.Pieces.Count == 0).Select(copy => copy.Number).ToList();
        var shorter = Copies.Where(copy => !copy.IsCut && copy.Pieces.Count == 1 && copy.Pieces[0].To - copy.Pieces[0].From + (2 * Near) < FullLength).Select(copy => copy.Number).ToList();
        (List<int> Numbers, string Text)[] parts =
        [
            (cut, "an opening of the face cuts"), (leftOut, "an opening of the face leaves no place for"),
            (shorter, "a sloped edge of the face makes shorter"), (noPlace, "a sloped edge of the face leaves no place for"),
        ];
        var said = parts.Where(part => part.Numbers.Count > 0).Select(part => $"{part.Text} {Numbers(part.Numbers)}").ToList();
        List<string> texts = said.Count == 0 ? [] : [$"Not each {_repeat.Shape} is whole: {string.Join("; ", said)}."];
        if (noCopy.Count > 0)
            texts.Add($"The {_repeat.Shape}s to leave out name a copy that is not there: {Few(noCopy)}.");
        return texts.Count == 0 ? null : new Diagnostic(Severity.Warning, DiagnosticCodes.RepeatCut, $"{string.Join(" ", texts)} The first {_repeat.Shape} is {(Second is null ? "0" : "0:0")}.",
            Data: new Dictionary<string, object?> { ["bodyId"] = body, ["cutCopies"] = Named(cut), ["leftOutCopies"] = Named(leftOut), ["shorterCopies"] = Named(shorter), ["noPlaceCopies"] = Named(noPlace), ["noCopyToLeaveOut"] = noCopy });

        object Named(List<int> copies) => Second is null ? copies : copies.ConvertAll(Label);
    }

    private string Label(int copy) => Second is null ? $"{copy}" : $"{copy / Second.Copies}:{copy % Second.Copies}";

    private static string Few(IReadOnlyList<string> texts)
        => texts.Count > 12 ? $"{string.Join(", ", texts.Take(10))} and {texts.Count - 10} more" : texts.Count == 1 ? texts[0] : $"{string.Join(", ", texts.SkipLast(1))} and {texts[^1]}";

    // Item 7: the ribs in the backend: one tool of separate prisms with 8 corners and 12 triangles each, and one union or one cut. Body is the solid of the source.
    public void Run(ISolidMeshOps mesh, IBooleanOps boolean, KernelSolid body, Guid source, Guid result)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(boolean);
        var (positions, triangles) = Mesh(body);
        var tool = new BodyHandle(GeometryKeys.Derive(result, ToolKey));
        mesh.CreateSolid(tool, positions, triangles);
        if (IsSunk)
            boolean.Subtract(new BodyHandle(result), new BodyHandle(source), tool);
        else
            boolean.Union(new BodyHandle(result), new BodyHandle(source), tool);
    }

    internal (double[] Positions, int[] Triangles) Mesh(KernelSolid body)
    {
        int[] prism = [0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7];
        var (foot, top) = Band(-Hidden, _repeat.Height) is var (down, up) ? (Rational.FromDouble(down), Rational.FromDouble(up)) : default;
        double[] positions = [.. Parts(body, -Hidden, _repeat.Height + NearLimit, Hidden).Select(InTheWalls)
            .SelectMany(corners => new[] { foot, top }.SelectMany(height => corners.Select(corner => _frame.Point(corner, height).ToDoubles())))
            .SelectMany(point => new[] { point.X, point.Y, point.Z })];
        return (positions, [.. _ribs.SelectMany((_, i) => prism.Select(corner => corner + (8 * i)))]);
    }

    // Item 7: the corners of a rib for the backend. A side on a wall goes into the wall by the same length as the foot goes into the body, when no
    // other face of the body is there. A groove goes out of the body at an open side in the same way. The numbers of the backend would else leave a slit between the rib and a wall of a turned body.
    private (Rational X, Rational Y)[] InTheWalls((Rib Rib, List<(PlaneR Plane, IReadOnlyList<Vector3R> Corners)> Parts) near)
    {
        var (a, b, deep) = (near.Rib.Corners[0], near.Rib.Corners[2], Rational.FromDouble(Hidden));
        var (foot, top) = IsSunk ? (-Rational.FromDouble(_repeat.Height) - Near, deep) : (-deep, Rational.FromDouble(_repeat.Height) + Near);
        bool Deep(int side, Vector3R outward, Vector3R from, Vector3R to)
            => near.Parts.Any(part => IsOn(part.Plane, near.Rib.Sides[side]) && part.Plane.Normal.Dot(outward).Sign == (IsSunk ? 1 : -1)) && near.Parts.All(part => InBox(part.Corners, from, to) is null);

        var low = Deep(0, -_frame.V, new(a.X - deep, a.Y - deep, foot), new(b.X + deep, a.Y - Near, top)) ? a.Y - deep : a.Y;
        var high = Deep(2, _frame.V, new(a.X - deep, b.Y + Near, foot), new(b.X + deep, b.Y + deep, top)) ? b.Y + deep : b.Y;
        var start = Deep(3, -_frame.U, new(a.X - deep, a.Y - deep, foot), new(a.X - Near, b.Y + deep, top)) ? a.X - deep : a.X;
        var end = Deep(1, _frame.U, new(b.X + Near, a.Y - deep, foot), new(b.X + deep, b.Y + deep, top)) ? b.X + deep : b.X;
        return [(start, low), (end, low), (end, high), (start, high)];
    }

    private static bool IsNear(Rational a, Rational b) => a - b <= Near && b - a <= Near;

    private static bool IsOn(PlaneR plane, PlaneR side) => plane == side || plane == side.Flipped();

    // Items 3 and 4: one rib in the owned kernel, from the face to its top. Each corner is the common point of three planes, so a rib and a wall that
    // meet have the same plane, and two ribs that meet have the same corner.
    private static Rib Made(RepeatShapeCommand repeat, Frame frame, Stops stops, int copy, string name, (Rational X, Rational Y)[] corners)
    {
        var sunk = repeat.Shape != RepeatShapeCommand.Rib;
        var end = sunk ? -repeat.Height : repeat.Height;
        var at = corners.Select(corner => (X: corner.X.ToDouble(), Y: corner.Y.ToDouble())).ToArray();
        PlaneR Own(Vector3R normal, Vector3R point) => new(normal, normal.Dot(point));
        var foot = Own(frame.N, frame.Origin);
        var top = stops.Or(Own(frame.N, frame.Point(corners[0], Rational.FromDouble(end))), [.. at.Select(corner => (corner.X, corner.Y, end))]);
        PlaneR[] sides = [.. corners.Select((corner, i) => ((i + 1) % 4) is var next
            ? stops.Or(Own(i % 2 == 0 ? frame.V : frame.U, frame.Point(corner, Rational.Zero)), (at[i].X, at[i].Y, 0), (at[next].X, at[next].Y, 0), (at[i].X, at[i].Y, end), (at[next].X, at[next].Y, end))
            : default)];
        if (sunk)
            (foot, top) = (top, foot);
        Vector3R[] low = [.. sides.Select((side, i) => PlaneR.Common(sides[(i + 3) % 4], side, foot))], high = [.. sides.Select((side, i) => PlaneR.Common(sides[(i + 3) % 4], side, top))];
        var faces = SideNames.Select((side, i) => ($"{name}/{side}", (Guid?)null, (IReadOnlyList<Vector3R>)[low[i], low[(i + 1) % 4], high[(i + 1) % 4], high[i]]))
            .Append(($"{name}/{(sunk ? Bottom : Base)}", null, [.. low.Reverse()])).Append(($"{name}/{(sunk ? Base : Top)}", null, high));
        return new Rib(copy, name, corners, sides, KernelSolid.Closed(repeat.CommandId, faces));
    }

    private static Vector3R Unit(Vector3R axis) => axis * Rational.FromDouble(1 / Math.Sqrt(axis.Dot(axis).ToDouble()));

    private static string Millimetres(Rational length) => Invariant($"{length.ToDouble():0.######}");

    // The numbers of the copies as a short text: "ribs 0 to 12 and 15".
    private string Numbers(IEnumerable<int> copies)
    {
        var (one, more) = ($"{_repeat.Shape} ", $"{_repeat.Shape}s ");
        if (Second is not null)
            return copies.Distinct().Order().Select(Label).ToList() is var labels ? (labels.Count == 1 ? one : more) + Few(labels) : "";

        List<(int From, int To)> runs = [];
        foreach (var copy in copies.Distinct().Order())
        {
            if (runs.Count > 0 && runs[^1].To == copy - 1)
                runs[^1] = (runs[^1].From, copy);
            else
                runs.Add((copy, copy));
        }

        var texts = runs.SelectMany(run => run.To > run.From + 1 ? new[] { $"{run.From} to {run.To}" } : Enumerable.Range(run.From, run.To - run.From + 1).Select(copy => $"{copy}")).ToList();
        return (texts.Count == 1 && runs[0].From == runs[0].To ? one : more) + (texts.Count == 1 ? texts[0] : $"{string.Join(", ", texts.SkipLast(1))} and {texts[^1]}");
    }
}
