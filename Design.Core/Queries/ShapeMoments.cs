using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Kernel;
using Design.Mechanics;

namespace Design.Core.Queries;

// Row S2.2 (docs/design/sheets/pieces-reliees.md, section 3.4): the volume in mm3, the centre in mm, and the inertia in mm5 for a density of 1.
// The inertia is about the centre. The frame is that of the shape, before the placement of the body: BodyMass.MovedBy gives the mass at a place. A
// round face counts as its facets. Each sum is exact, and each number leaves as a double with one rounding.
internal sealed record ShapeMoments(double Volume, Vector3D Centre, SymmetricMatrix Inertia)
{
    // The copy of a body that the sums need, or the reason that it has none. The solid is the one of the pair check.
    public static (CheckInterferenceQueryHandler.Part? Part, ErrorDetail? Error) Prepare(Document document, IGeometryBackend backend, BodyRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        // The points of a mesh are rounded when a placement turns them, and the check of the edges needs the points of the file.
        var (part, error) = CheckInterferenceQueryHandler.Prepare(document, backend, record with { Placement = null });
        if (part?.Pieces > CheckInterferenceQueryHandler.PieceLimit)
            error = new ErrorDetail(DiagnosticCodes.CheckWorkLimit, $"It holds {part.Pieces} pieces, above the limit of {CheckInterferenceQueryHandler.PieceLimit}.");
        return error is null ? (part, null) : (null, None(record, error));
    }

    private static ErrorDetail None(BodyRecord record, ErrorDetail reason)
        => reason with { Message = $"The inertia of the body '{record.Handle.Id}' is not calculated. {reason.Message}" };

    // The moments of the copy, or the reason that it has none. A mesh passes MeshSolidCheck too.
    public static (ShapeMoments? Moments, ErrorDetail? Error) Of(CheckInterferenceQueryHandler.Part part, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (part.Mesh is { } mesh && MeshSolidCheck.Holes(mesh) is { } hole)
            return (null, None(part.Record, hole));
        var (body, error) = CheckInterferenceQueryHandler.Resolve(part, ct);
        if (body is null)
            return (null, None(part.Record, error! with { Message = "Its triangles touch along a part of an edge, or their volumes cancel, so the check does not find its inside." }));
        if (part.Mesh is { } triangles && MeshSolidCheck.Fault(body, triangles, ct) is { } fault)
            return (null, None(part.Record, fault));
        return (Of(body.Solid, ct), null);
    }

    // The sums of the sheet. With w = a . (b x c) of each triangle and s = a + b + c: V = sum(w) / 6, C = sum(w s) / (24 V),
    // Q = sum(w (a aT + b bT + c cT + s sT)) / 120, Qc = Q - V C CT and I = trace(Qc) 1 - Qc.
    public static ShapeMoments Of(KernelSolid solid, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(solid);
        var triangles = solid.Polygons.SelectMany(polygon => Enumerable.Range(1, polygon.Vertices.Count - 2)
            .Select(i => (polygon.Vertices[0], polygon.Vertices[i], polygon.Vertices[i + 1]))).ToList();
        var sums = Sum(triangles, 0, triangles.Count, ct);
        var volume = sums.Weight / 6;
        var centre = sums.First * (Rational.One / (volume * 24));
        var squares = sums.Squares * (Rational.One / 120) - Squares(centre) * volume;
        var products = sums.Products * (Rational.One / 120) - Products(centre) * volume;
        var (x, y, z) = centre.ToDoubles();
        return new(volume.ToDouble(), new(x, y, z), new(
            (squares.Y + squares.Z).ToDouble(), (squares.X + squares.Z).ToDouble(), (squares.X + squares.Y).ToDouble(),
            (-products.Z).ToDouble(), (-products.Y).ToDouble(), (-products.X).ToDouble()));
    }

    // The body with a mass in kg, in the units of the module: kg, m and kg.m2. The mass is spread evenly in the whole shape. A weighed mass and
    // a density times a volume both come here. A mass that is not known has no number, so the caller does not call this.
    public BodyMass WithMass(double kilograms)
    {
        if (!(kilograms >= 0 && double.IsFinite(kilograms)))
            throw new ArgumentOutOfRangeException(nameof(kilograms), kilograms, "A mass is a finite number, and it is 0 or more.");
        return new(kilograms, new(Centre.X / 1000, Centre.Y / 1000, Centre.Z / 1000), Inertia * (kilograms / Volume / 1e6));
    }

    // The four sums. Products holds yz, xz and xy.
    private readonly record struct Sums(Rational Weight, Vector3R First, Vector3R Squares, Vector3R Products)
    {
        public static Sums operator +(Sums left, Sums right) => new(
            left.Weight + right.Weight, left.First + right.First, left.Squares + right.Squares, left.Products + right.Products);
    }

    // The two halves of the list, each summed in the same way: an exact sum in the order of the list keeps large denominators (KernelSolid.Volume).
    private static Sums Sum(List<(Vector3R A, Vector3R B, Vector3R C)> triangles, int start, int count, CancellationToken ct)
    {
        if (count > 1)
            return Sum(triangles, start, count / 2, ct) + Sum(triangles, start + count / 2, count - count / 2, ct);
        ct.ThrowIfCancellationRequested();
        var (a, b, c) = triangles[start];
        var weight = a.Dot(b.Cross(c));
        var sum = a + b + c;
        return new(weight, sum * weight,
            (Squares(a) + Squares(b) + Squares(c) + Squares(sum)) * weight,
            (Products(a) + Products(b) + Products(c) + Products(sum)) * weight);
    }

    private static Vector3R Squares(Vector3R point) => new(point.X * point.X, point.Y * point.Y, point.Z * point.Z);

    private static Vector3R Products(Vector3R point) => new(point.Y * point.Z, point.X * point.Z, point.X * point.Y);
}
