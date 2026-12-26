using Design.Contracts.Geometry;
using Design.Core.Drawing;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0304 item 10 (row B3.3, TASK-0668): the corner where three rounds of one step meet. An eighth of a ball of the radius closes them, with its
// centre at the radius from the three faces. X, Y and Z are the unit directions of the three edges away from the corner, right-handed. This class
// uses + - * / only, on rational numbers.
internal sealed record BallCorner(Vector3R Point, Vector3R X, Vector3R Y, Vector3R Z, IReadOnlyList<SquareEdge> Edges)
{
    // The corners of the step with a ball: each point where three of its edges end. The law of an edge permits no fourth.
    public static IReadOnlyList<BallCorner> Of(IReadOnlyList<SquareEdge> edges)
    {
        ArgumentNullException.ThrowIfNull(edges);
        var corners = new List<BallCorner>();
        foreach (var at in edges.SelectMany(edge => new[] { (Point: edge.Start, Edge: edge, Way: edge.Along), (Point: edge.End, Edge: edge, Way: -edge.Along) }).GroupBy(end => end.Point).Where(group => group.Count() == 3))
        {
            var ends = at.ToList();
            var (x, y, z) = (ends[0].Way, ends[1].Way, ends[2].Way);
            corners.Add(x.Cross(y).Dot(z).Sign > 0
                ? new BallCorner(at.Key, x, y, z, [.. ends.Select(end => end.Edge)])
                : new BallCorner(at.Key, y, x, z, [.. ends.Select(end => end.Edge)]));
        }

        return corners;
    }

    // The item of the face of the ball. It comes from the names of the faces of the corner, so the order of the edges does not change it.
    public Guid Item => GeometryKeys.Named(string.Join(",", Edges.SelectMany(edge => new[] { $"face:{edge.Name.First}", $"face:{edge.Name.Second}" }).Distinct().Order(StringComparer.Ordinal)));

    // The true surface of the face.
    public SideCurve Ball(double radius)
    {
        var centre = At(Rational.FromDouble(radius), Rational.FromDouble(radius), Rational.FromDouble(radius));
        return new SideCurve(SideCurveKind.Sphere, centre, centre, Rational.FromDouble(radius), IsArc: true);
    }

    // The solid that the ball takes away after the three rounds: the cube of the radius at the corner, with the margin outside the body, less the
    // facets of the ball. A facet is a part of a ring between two parallel circles, so it is flat, and the border of the ball on each of the three
    // sides has the points of the arc of the round there.
    public (IReadOnlyList<Vector3R> Vertices, IReadOnlyList<int> Triangles) Mesh(RoundSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        var (r, m, n) = (section.Radius, -section.Margin, section.Arc.Count - 1);
        List<Vector3R> vertices = [At(m, m, m), At(r, m, m), At(m, r, m), At(m, m, r), At(r, r, m), At(m, r, r), At(r, m, r)];
        List<int> triangles = [];

        // The three squares outside the body.
        Quad(0, 2, 4, 1);
        Quad(0, 3, 5, 2);
        Quad(0, 1, 6, 3);

        // Ring i goes from the pole on the side of Z (0) to the arc in the plane across Z (n), and j turns from X to Y. The way from the centre to
        // a point of the arc has the parts r - Arc.X and r - Arc.Y, and their squares have the sum r².
        for (var i = 0; i <= n; i++)
        {
            var (across, up) = (r - section.Arc[i].X, r - section.Arc[i].Y);
            for (var j = 0; j <= n; j++)
                vertices.Add(At(r - (across * (r - section.Arc[j].Y) / r), r - (across * (r - section.Arc[j].X) / r), r - up));
        }

        foreach (var facet in Facets(n))
        {
            for (var k = 2; k < facet.Length; k++)
                Add(facet[0], facet[k - 1], facet[k]);
        }

        // The three sides that touch the rounds: each a fan from the outer corner of its square to the arc.
        for (var k = 0; k < n; k++)
        {
            Add(3, G(n, k + 1), G(n, k));
            Add(2, G(k + 1, 0), G(k, 0));
            Add(1, G(k, n), G(k + 1, n));
        }

        Add(3, 6, G(n, n));
        Add(3, G(n, 0), 5);
        Add(2, 5, G(n, 0));
        Add(2, G(0, 0), 4);
        Add(1, G(n, n), 6);
        Add(1, 4, G(0, 0));
        return (vertices, triangles);

        int G(int i, int j) => Grid(n, i, j);

        void Quad(int a, int b, int c, int d)
        {
            Add(a, b, c);
            Add(a, c, d);
        }

        void Add(int a, int b, int c) => triangles.AddRange([a, b, c]);
    }

    // The solid after the three rounds, with the ball in place of their ends. Each round loses the part of its own length that is nearer to the corner
    // than the radius, and the facets of the ball take its place: a boolean with the solid of Mesh gives the same solid in some seconds. The arcs
    // agree only when the three edges have the same three directions, digit for digit, when these are exact units at a right angle, and when they are
    // the normals of the faces. A turned body has a rounding in them: then this gives null, and the boolean closes the solid.
    public KernelSolid? Closed(KernelSolid rounded, Guid feature, RoundSection section)
    {
        ArgumentNullException.ThrowIfNull(rounded);
        ArgumentNullException.ThrowIfNull(section);
        var ways = new[] { X, Y, Z };
        if (ways.Any(way => way.Dot(way) != Rational.One) || X.Dot(Y).Sign != 0 || Y.Dot(Z).Sign != 0 || Z.Dot(X).Sign != 0
            || Edges.Any(edge => !ways.Contains(edge.In1) || !ways.Contains(edge.In2) || ways.Any(way => way != edge.In1 && way != edge.In2 && way != edge.Along && way != -edge.Along)
                || new[] { edge.First, edge.Second }.Any(plane => !ways.Any(way => plane.Normal.Cross(way).IsZero))))
            return null;
        var ends = Edges.ToDictionary(edge => new FaceTag(feature, section.Element, edge.Name.Item), edge => edge.Start == Point ? edge.Along : -edge.Along);
        var vertices = Mesh(section).Vertices;
        return rounded.Patched(
            piece => ends.TryGetValue(piece.Tag, out var way) ? CurvedDistance.Clip(piece.Vertices, p => (p - Point).Dot(way) - section.Radius)?.Vertices is { Count: > 2 } part ? part : null : piece.Vertices,
            new FaceTag(feature, section.Element, Item),
            Facets(section.Arc.Count - 1).Select(facet => (IReadOnlyList<Vector3R>)[.. facet.Reverse().Select(k => vertices[k])]));
    }

    // The flat facets of the ball by the numbers of their points in Mesh, counter-clockwise when seen from the centre of the ball.
    private static IEnumerable<int[]> Facets(int n)
        => from i in Enumerable.Range(0, n)
           from j in Enumerable.Range(0, n)
           select i == 0 ? new[] { Grid(n, 0, 0), Grid(n, 1, j), Grid(n, 1, j + 1) } : [Grid(n, i, j), Grid(n, i + 1, j), Grid(n, i + 1, j + 1), Grid(n, i, j + 1)];

    // All points of ring 0 are the pole, so they have one number.
    private static int Grid(int n, int i, int j) => 7 + (i == 0 ? 0 : (i * (n + 1)) + j);

    // SquareEdge.OtherFace for the ball: the three rounds together take less than the ball does, so a hollow between the two needs its own test.
    public bool OtherFace(KernelSolid solid, RoundSection section, Func<FaceTag, Rational?> curved)
    {
        ArgumentNullException.ThrowIfNull(solid);
        ArgumentNullException.ThrowIfNull(section);
        ArgumentNullException.ThrowIfNull(curved);
        var flats = SquareEdge.Flats(solid, curved);
        var own = Edges.SelectMany(edge => new[] { edge.First, edge.Second }).ToHashSet();
        Func<Vector3R, Rational>[] ways = [.. new[] { X, Y, Z }.Select(axis => (Func<Vector3R, Rational>)(p => (p - Point).Dot(axis)))];
        return solid.Polygons.Any(piece =>
        {
            if (own.Contains(piece.Plane))
                return false;
            var more = curved(piece.Tag) is { } bulge ? SquareEdge.Past(piece, bulge, flats) : Rational.Zero;
            IReadOnlyList<Vector3R>? part = piece.Vertices;
            foreach (var way in ways)
            {
                part = part is null ? null : CurvedDistance.Clip(part, p => way(p) + section.Margin + more)?.Vertices;
                part = part is null ? null : CurvedDistance.Clip(part, p => section.Wide + more - way(p))?.Vertices;
            }

            return part is { Count: > 2 } && part.Any(p => section.Takes(ways[0](p), ways[1](p), ways[2](p), more));
        });
    }

    private Vector3R At(Rational x, Rational y, Rational z) => Point + (X * x) + (Y * y) + (Z * z);
}
