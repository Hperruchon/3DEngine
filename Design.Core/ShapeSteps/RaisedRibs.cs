using static System.FormattableString;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0606 (row B6.2, TASK-1209): the ribs of a RepeatShape on one flat face of a solid, in the frame of the body. The first apply, the walk of
// the kernel and the rebuild use it, so each one makes the same ribs. The places are exact rational numbers. This class uses + - * / and
// Math.Sqrt only (CLAUDE.md, determinism rules 1 to 4).
internal sealed class RaisedRibs
{
    // Item 6: a smaller rib has corners that the numbers of the backend and of a STEP file cannot keep apart.
    private const double LeastSize = 0.001;

    // Item 7: the tool of the backend starts this part of the height inside the body.
    private const int HiddenPart = 8;

    private const double NearLimit = 1e-6;

    // A corner that misses the border of the face by this length or less is on the border, as in RepeatLayout.
    private static readonly Rational Near = new(1, 1_000_000);

    // A direction with a smaller part along the face, as a square, is square to the face.
    private static readonly Rational Square = new(1, 1_000_000_000_000);

    // A fixed random guid that names the tool of the step in the backend.
    private static readonly Guid ToolKey = new("5c0b7f1e-93d4-4a62-8e57-d1f6a2094b3c");

    // The four sides of a rib, in the order of its corners.
    private static readonly string[] SideNames = ["end-a", "side-b", "end-b", "side-a"];
    private static readonly Guid[] SideItems = [.. Enumerable.Range(1, SideNames.Length).Select(i => new Guid(i, 0, 0, new byte[8]))];

    private const string Top = "top";
    private const string Base = "base";

    // One piece of one copy: the start of the names of its faces, and its corners on the face, counter-clockwise from the low end.
    internal sealed record Rib(int Copy, string Name, (Rational X, Rational Y)[] Corners);

    // Item 3: the frame of the face: U along the row, V from the low end of a copy to its high end, and N out of the body.
    private sealed record Frame(Vector3R Origin, Vector3R U, Vector3R V, Vector3R N)
    {
        public (Rational X, Rational Y) Place(Vector3R point) => ((point - Origin).Dot(U) / U.Dot(U), (point - Origin).Dot(V) / V.Dot(V));

        public Vector3R Point((Rational X, Rational Y) place, Rational height) => Origin + (U * place.X) + (V * place.Y) + (N * height);
    }

    private readonly RepeatShapeCommand _repeat;
    private readonly Frame _frame;
    private readonly IReadOnlyList<Rib> _ribs;
    private readonly IReadOnlyList<KernelSolid> _prisms;

    private RaisedRibs(RepeatShapeCommand repeat, Frame frame, RepeatLayout row, IReadOnlyList<RepeatCopy> copies, IReadOnlyList<Rib> ribs, Rational fullLength)
    {
        (_repeat, _frame, Row, Copies, _ribs, FullLength) = (repeat, frame, row, copies, ribs, fullLength);
        _prisms = [.. ribs.Select(Prism)];
        Kernel = KernelSolid.Apart(_prisms);
    }

    public RepeatLayout Row { get; }

    public IReadOnlyList<RepeatCopy> Copies { get; }

    // The length of a copy that no sloped edge makes short.
    private Rational FullLength { get; }

    // Item 4: the ribs as one solid of the owned kernel. They stand on the face, with no part inside the body.
    public KernelSolid Kernel { get; }

    // Item 6: the reason that the values of the command are wrong on each face, or null.
    public static string? ValueFault(RepeatShapeCommand repeat)
    {
        ArgumentNullException.ThrowIfNull(repeat);
        var mode = repeat.Mode ?? RepeatShapeCommand.Spacing;
        if (repeat.Shape != RepeatShapeCommand.Rib)
            return $"The shape '{repeat.Shape}' is not known: the shape is '{RepeatShapeCommand.Rib}'.";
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

        // A value that the mode does not use is refused, so no number of the person is left out in silence.
        if ((mode == RepeatShapeCommand.FixedCount) == repeat.Pitch is not null)
            return mode == RepeatShapeCommand.FixedCount ? "The mode 'count' takes no pitch: the pitch follows the count." : $"The mode '{mode}' needs a pitch.";
        if ((mode == RepeatShapeCommand.Spacing) == repeat.Count is not null)
            return mode == RepeatShapeCommand.Spacing ? "The mode 'spacing' takes no count: the count follows the pitch." : $"The mode '{mode}' needs a count.";
        if (repeat.Pitch is { } pitch && !(double.IsFinite(pitch) && pitch > repeat.Width))
            return "The pitch goes from the start of one rib to the start of the next one, so it must be finite and larger than the width.";
        return repeat.Count < 1 ? "The count must be at least 1." : null;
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
        var direction = Vector3R.FromDoubles(repeat.DirectionX, repeat.DirectionY, repeat.DirectionZ);
        var along = direction - (n * (direction.Dot(n) / n.Dot(n)));
        if (along.Dot(along) <= direction.Dot(direction) * Square)
            return (null, DiagnosticCodes.RepeatValueInvalid, "The direction is zero, or it is square to the face. The row goes along the face.");
        var frame = new Frame(face[0].Vertices[0], Unit(along), Unit(n.Cross(along)), Unit(n));

        var loops = Brep.Loops(body, tag).Select(loop => (IReadOnlyList<(Rational X, Rational Y)>)[.. loop.Select(frame.Place)]).ToList();
        var corners = loops.SelectMany(loop => loop).ToList();
        var length = corners.Max(corner => corner.X) - corners.Min(corner => corner.X);
        var (width, margin) = (Rational.FromDouble(repeat.Width), Rational.FromDouble(repeat.Margin));
        var count = (int)Math.Min(repeat.Count ?? 0, PatternSteps.MostCopies + 1L);
        RepeatRefusal? refusal;
        var row = repeat.Mode switch
        {
            RepeatShapeCommand.FixedCount => RepeatLayout.Count(length, margin, width, count, PatternSteps.MostCopies, out refusal),
            RepeatShapeCommand.Fixed => RepeatLayout.Fixed(length, margin, width, Rational.FromDouble(repeat.Pitch!.Value), count, PatternSteps.MostCopies, out refusal),
            _ => RepeatLayout.Spacing(length, margin, width, Rational.FromDouble(repeat.Pitch!.Value), PatternSteps.MostCopies, out refusal),
        };
        if (row is null)
            return Refused(repeat, refusal!);

        var (low, high) = (Rational.FromDouble(repeat.MarginLow ?? 0), Rational.FromDouble(repeat.MarginHigh ?? 0));
        var copies = row.Pieces(loops, Rational.FromDouble(repeat.Clearance ?? repeat.Width), low, high);
        var border = Border.Of(loops);
        var ribs = copies.SelectMany(copy => copy.Pieces.Select((piece, i) => new Rib(copy.Number, $"r{copy.Number}/{i}",
        [
            Border.Snapped(border, (copy.Start, piece.From)), Border.Snapped(border, (copy.Start + width, piece.From)),
            Border.Snapped(border, (copy.Start + width, piece.To)), Border.Snapped(border, (copy.Start, piece.To)),
        ]))).ToList();
        return ribs.Count == 0
            ? (null, DiagnosticCodes.RepeatNoRoom, "No rib has a free piece of two widths on this face.")
            : (new RaisedRibs(repeat, frame, row, copies, ribs, corners.Max(corner => corner.Y) - corners.Min(corner => corner.Y) - low - high), null, null);
    }

    private static (RaisedRibs? Ribs, string? Code, string? Message) Refused(RepeatShapeCommand repeat, RepeatRefusal refusal) => refusal.Reason switch
    {
        RepeatRefusalReason.TooMany => (null, DiagnosticCodes.RepeatTooMany, $"A row has at most {PatternSteps.MostCopies} ribs."),
        RepeatRefusalReason.NoRoom => (null, DiagnosticCodes.RepeatNoRoom, refusal.Fits is { } fits
            ? Invariant($"{repeat.Count} ribs would touch: their pitch would be {Millimetres(refusal.Pitch!.Value)} mm, and the width is {repeat.Width} mm. There is room for {fits}.")
            : $"The row needs {Millimetres(refusal.Needs!.Value)} mm, and the face has {Millimetres(refusal.Has!.Value)} mm between its two margins."),
        _ => (null, DiagnosticCodes.RepeatValueInvalid, "The pitch goes from the start of one rib to the start of the next one, so it must be larger than the width."),
    };

    // Item 8: the code and the reason that the ribs are not whole on the body, or null. Result is the solid of the kernel with the ribs.
    public (string Code, string Message)? Fault(KernelSolid body, KernelSolid? result)
    {
        ArgumentNullException.ThrowIfNull(body);
        var met = Met(body, NearLimit, _repeat.Height + NearLimit);
        if (met.Count == 0 && result is not null)
            met = BrokenRibs(result);
        if (met.Count > 0 || result is null || !HasTheVolume(body, result))
            return (DiagnosticCodes.RepeatNotWhole, "A rib goes into another shape of the body, or it touches one with its top" + Where(met));

        // Item 7: the kernel needs no part inside the body, and the backend does.
        var thin = Met(body, -Hidden, -NearLimit);
        return thin.Count == 0 ? null : (DiagnosticCodes.RepeatNotWhole, Invariant(
            $"Behind the face, the body is thinner than {Hidden} mm, or an edge of the face is sharper than a right angle and needs a margin{Where(thin)}"));
    }

    private double Hidden => _repeat.Height / HiddenPart;

    private string Where(IReadOnlyList<Rib> ribs)
    {
        if (ribs.Count == 0)
            return ".";
        var (x, y) = ribs[0].Corners.Aggregate((a, b) => (a.X + b.X, a.Y + b.Y));
        var (px, py, pz) = _frame.Point((x / 4, y / 4), Rational.Zero).ToDoubles();
        return Invariant($": {Numbers(ribs.Select(rib => rib.Copy))}. The middle of the foot of the first one is ({px:0.###}, {py:0.###}, {pz:0.###}) in the frame of the body.");
    }

    // Item 8, check 1: the body gets the volume of the ribs above the face. The two sides are fractions with no rounding. Their difference is zero,
    // or it is below 0.000001 mm3 at a wall of a turned body, which the rounding of its axes leans by the last digit of a number.
    internal bool HasTheVolume(KernelSolid body, KernelSolid result) => IsZero(result.Volume() - body.Volume() - Kernel.Volume());

    // Item 8, check 2: the ribs whose top is not whole in the result, or whose foot is not on the body.
    internal IReadOnlyList<Rib> BrokenRibs(KernelSolid result)
    {
        var areas = result.Polygons.Where(polygon => polygon.Tag.Feature == _repeat.CommandId).GroupBy(polygon => polygon.Tag.Element)
            .ToDictionary(group => group.Key, group => Area(group));
        return [.. _ribs.Where((rib, i) => areas.ContainsKey($"{rib.Name}/{Base}")
            || !IsZero(areas.GetValueOrDefault($"{rib.Name}/{Top}") - Area(_prisms[i].Polygons.Where(polygon => polygon.Tag.Element == $"{rib.Name}/{Top}"))))];
    }

    private static bool IsZero(Rational value) => value <= Near && -value <= Near;

    // The area of polygons of the top of a rib.
    private Rational Area(IEnumerable<KernelPolygon> polygons)
        => polygons.Aggregate(Rational.Zero, (sum, polygon) => sum + Enumerable.Range(0, polygon.Vertices.Count)
            .Aggregate(Rational.Zero, (area, i) => area + polygon.Vertices[i].Cross(polygon.Vertices[(i + 1) % polygon.Vertices.Count]).Dot(_frame.N))) / 2;

    // The ribs that a face of the body meets between two heights above the face. The sides of a rib leave out the last 0.000001 mm, so a face that
    // only touches a side is not met. The numbers are doubles: each limit is far above their rounding.
    private IReadOnlyList<Rib> Met(KernelSolid body, double low, double high)
    {
        var (origin, u, v, n) = (_frame.Origin.ToDoubles(), _frame.U.ToDoubles(), _frame.V.ToDoubles(), _frame.N.ToDoubles());
        double[] At(Vector3R point)
        {
            var (x, y, z) = point.ToDoubles();
            (x, y, z) = (x - origin.X, y - origin.Y, z - origin.Z);
            return [(x * u.X) + (y * u.Y) + (z * u.Z), (x * v.X) + (y * v.Y) + (z * v.Z), (x * n.X) + (y * n.Y) + (z * n.Z)];
        }

        var faces = body.Polygons.Select(polygon => polygon.Vertices.Select(At).ToList())
            .Where(points => points.Max(point => point[2]) >= low && points.Min(point => point[2]) <= high)
            .Select(points => (Points: points, Low: points.Min(point => point[0]), High: points.Max(point => point[0]))).ToList();
        return [.. _ribs.Where(rib =>
        {
            var places = rib.Corners.Select(corner => (X: corner.X.ToDouble(), Y: corner.Y.ToDouble())).ToList();
            double[] from = [places.Min(place => place.X) + NearLimit, places.Min(place => place.Y) + NearLimit, low];
            double[] to = [places.Max(place => place.X) - NearLimit, places.Max(place => place.Y) - NearLimit, high];
            return faces.Any(face => face.High >= from[0] && face.Low <= to[0] && Meets(face.Points, from, to));
        })];
    }

    // True when a part of a convex polygon is in the box from one corner to the other.
    private static bool Meets(List<double[]> polygon, double[] from, double[] to)
    {
        for (var axis = 0; axis < 3 && polygon.Count > 0; axis++)
            polygon = Kept(Kept(polygon, axis, from[axis], 1), axis, to[axis], -1);
        return polygon.Count > 0;

        static List<double[]> Kept(List<double[]> points, int axis, double limit, int side)
        {
            var kept = new List<double[]>();
            for (var i = 0; i < points.Count; i++)
            {
                var (a, b) = (points[i], points[(i + 1) % points.Count]);
                var (da, db) = ((a[axis] - limit) * side, (b[axis] - limit) * side);
                if (da >= 0)
                    kept.Add(a);
                if ((da > 0 && db < 0) || (da < 0 && db > 0))
                {
                    var t = da / (da - db);
                    kept.Add([.. a.Zip(b, (p, q) => p + (t * (q - p)))]);
                }
            }

            return kept;
        }
    }

    // Item 9: the warning that names the ribs that are not whole on the face, or null.
    public Diagnostic? CutWarning(Guid body)
    {
        var cut = Copies.Where(copy => copy.IsCut && copy.Pieces.Count > 0).Select(copy => copy.Number).ToList();
        var leftOut = Copies.Where(copy => copy.IsCut && copy.Pieces.Count == 0).Select(copy => copy.Number).ToList();
        var noPlace = Copies.Where(copy => !copy.IsCut && copy.Pieces.Count == 0).Select(copy => copy.Number).ToList();
        var shorter = Copies.Where(copy => !copy.IsCut && copy.Pieces.Count == 1 && copy.Pieces[0].To - copy.Pieces[0].From + (2 * Near) < FullLength).Select(copy => copy.Number).ToList();
        (List<int> Numbers, string Text)[] parts =
        [
            (cut, "an opening of the face cuts"), (leftOut, "an opening of the face leaves no place for"),
            (shorter, "a sloped edge of the face makes shorter"), (noPlace, "a sloped edge of the face leaves no place for"),
        ];
        var said = parts.Where(part => part.Numbers.Count > 0).Select(part => $"{part.Text} {Numbers(part.Numbers)}").ToList();
        return said.Count == 0 ? null : new Diagnostic(Severity.Warning, DiagnosticCodes.RepeatCut, $"Not each rib is whole: {string.Join("; ", said)}. The first rib is 0.",
            Data: new Dictionary<string, object?> { ["bodyId"] = body, ["cutCopies"] = cut, ["leftOutCopies"] = leftOut, ["shorterCopies"] = shorter, ["noPlaceCopies"] = noPlace });
    }

    // Item 7: the ribs in the backend: one tool of separate prisms with 8 corners and 12 triangles each, and one union.
    public void Run(ISolidMeshOps mesh, IBooleanOps boolean, Guid source, Guid result)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(boolean);
        var (positions, triangles) = Mesh();
        var tool = new BodyHandle(GeometryKeys.Derive(result, ToolKey));
        mesh.CreateSolid(tool, positions, triangles);
        boolean.Union(new BodyHandle(result), new BodyHandle(source), tool);
    }

    internal (double[] Positions, int[] Triangles) Mesh()
    {
        int[] prism = [0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7];
        var (foot, top) = (Rational.FromDouble(-Hidden), Rational.FromDouble(_repeat.Height));
        double[] positions = [.. _ribs.SelectMany(rib => new[] { foot, top }.SelectMany(height => rib.Corners.Select(corner => _frame.Point(corner, height).ToDoubles())))
            .SelectMany(point => new[] { point.X, point.Y, point.Z })];
        return (positions, [.. _ribs.SelectMany((_, i) => prism.Select(corner => corner + (8 * i)))]);
    }

    // Item 4: one rib in the owned kernel, from the face to its top.
    private KernelSolid Prism(Rib rib)
        => KernelSolid.Extrude(_repeat.CommandId, [.. rib.Corners.Select((corner, i) => new ProfileVertex(corner.X, corner.Y, SideItems[i]))],
                _frame.Origin, _frame.U, _frame.V, _frame.N, Rational.FromDouble(_repeat.Height))
            .Retagged(tag => new FaceTag(tag.Feature, $"{rib.Name}/{(tag.Item is { } side ? SideNames[Array.IndexOf(SideItems, side)] : tag.Element == "end" ? Top : Base)}"));

    private static Vector3R Unit(Vector3R axis) => axis * Rational.FromDouble(1 / Math.Sqrt(axis.Dot(axis).ToDouble()));

    private static string Millimetres(Rational length) => Invariant($"{length.ToDouble():0.######}");

    // The numbers of the copies as a short text: "ribs 0 to 12 and 15".
    private static string Numbers(IEnumerable<int> copies)
    {
        List<(int From, int To)> runs = [];
        foreach (var copy in copies.Distinct().Order())
        {
            if (runs.Count > 0 && runs[^1].To == copy - 1)
                runs[^1] = (runs[^1].From, copy);
            else
                runs.Add((copy, copy));
        }

        var texts = runs.SelectMany(run => run.To > run.From + 1 ? new[] { $"{run.From} to {run.To}" } : Enumerable.Range(run.From, run.To - run.From + 1).Select(copy => $"{copy}")).ToList();
        return (texts.Count == 1 && runs[0].From == runs[0].To ? "rib " : "ribs ") + (texts.Count == 1 ? texts[0] : $"{string.Join(", ", texts.SkipLast(1))} and {texts[^1]}");
    }

    // One edge of the border of the face, with its box in doubles for a quick test.
    private sealed record Border((Rational X, Rational Y) A, (Rational X, Rational Y) B, double LowX, double HighX, double LowY, double HighY)
    {
        public static List<Border> Of(IReadOnlyList<IReadOnlyList<(Rational X, Rational Y)>> loops)
            => [.. loops.SelectMany(loop => loop.Select((a, i) =>
            {
                var b = loop[(i + 1) % loop.Count];
                var (ax, ay, bx, by) = (a.X.ToDouble(), a.Y.ToDouble(), b.X.ToDouble(), b.Y.ToDouble());
                return new Border(a, b, Math.Min(ax, bx), Math.Max(ax, bx), Math.Min(ay, by), Math.Max(ay, by));
            }))];

        // Item 3: a place that misses the border by 0.000001 mm or less goes on the border. The rounding of a turned body makes its edges not
        // exactly square, so a rib would end beside the edge with a step that no number of a file can show.
        public static (Rational X, Rational Y) Snapped(IReadOnlyList<Border> borders, (Rational X, Rational Y) place)
        {
            var (x, y) = (place.X.ToDouble(), place.Y.ToDouble());
            var near = borders.Where(edge => x > edge.LowX - (2 * NearLimit) && x < edge.HighX + (2 * NearLimit) && y > edge.LowY - (2 * NearLimit) && y < edge.HighY + (2 * NearLimit)).ToList();
            foreach (var edge in near)
            {
                if (IsNear(edge.A.X, place.X) && IsNear(edge.A.Y, place.Y))
                    return edge.A;
                if (IsNear(edge.B.X, place.X) && IsNear(edge.B.Y, place.Y))
                    return edge.B;
            }

            foreach (var edge in near)
            {
                var (dx, dy) = (edge.B.X - edge.A.X, edge.B.Y - edge.A.Y);
                if (edge.HighX - edge.LowX >= edge.HighY - edge.LowY)
                {
                    var on = edge.A.Y + ((place.X - edge.A.X) * dy / dx);
                    if (Between(edge.A.X, edge.B.X, place.X) && IsNear(on, place.Y))
                        return (place.X, on);
                }
                else
                {
                    var on = edge.A.X + ((place.Y - edge.A.Y) * dx / dy);
                    if (Between(edge.A.Y, edge.B.Y, place.Y) && IsNear(on, place.X))
                        return (on, place.Y);
                }
            }

            return place;
        }

        private static bool IsNear(Rational a, Rational b) => a - b <= Near && b - a <= Near;

        private static bool Between(Rational a, Rational b, Rational value) => a < b ? a <= value && value <= b : b <= value && value <= a;
    }
}
