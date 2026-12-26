namespace Design.Mechanics.Solid;

// One flat face of a solid: the direction out of the material, of length 1, and the limit: a place p is on the face when Outward . p is the limit.
internal readonly record struct FlatFace(Vector3D Outward, double Limit);

// The part to calculate: a closed surface of triangles, with any shape and any turn (docs/design/sheets/resistance.md, section B3). It can have holes, hollows and more
// than one piece. The corners of each triangle go counterclockwise, seen from outside the material. A round face is many triangles.
public sealed class ClosedSolid
{
    // Triangles on one plane up to this part of the largest coordinate are one flat face (choice). It is far above the rounding.
    internal const double Near = 1e-12;

    // The corners of each triangle that has an area, and the flat face that it is on. The largest triangle of a face gives its plane.
    internal IReadOnlyList<Vector3D[]> Triangles { get; }
    internal IReadOnlyList<int> FaceOf { get; }
    internal IReadOnlyList<FlatFace> Faces { get; }

    public double VolumeMm3 { get; }

    // The integral of the place over the volume, about the point 0.
    public Vector3D FirstMomentMm4 { get; }

    internal Vector3D Least { get; }
    internal Vector3D Most { get; }

    public ClosedSolid(IReadOnlyList<Vector3D> corners, IReadOnlyList<(int A, int B, int C)> triangles)
    {
        if (corners.Any(corner => !double.IsFinite(corner.X + corner.Y + corner.Z)))
            throw new ArgumentException("A corner of the solid is not a number.", nameof(corners));
        if (triangles.Any(its => new[] { its.A, its.B, its.C }.Any(corner => corner < 0 || corner >= corners.Count) || its.A == its.B || its.B == its.C || its.C == its.A))
            throw new ArgumentException("Each triangle has three corners of the list.", nameof(triangles));
        // Each edge goes as many times one way as the other way. If not, the surface is open, or a triangle looks to the wrong side.
        var edges = triangles.SelectMany(its => new[] { (From: its.A, To: its.B), (From: its.B, To: its.C), (From: its.C, To: its.A) }).CountBy(edge => edge).ToDictionary();
        if (edges.Count == 0 || edges.Any(edge => edges.GetValueOrDefault((edge.Key.To, edge.Key.From)) != edge.Value))
            throw new ArgumentException("The surface of the solid is not closed, or a triangle looks into the material.", nameof(triangles));

        // A triangle with no area closes the surface at a corner in the middle of an edge. It has no other use.
        var its = triangles.Select(one => (Numbers: one, Corners: new[] { corners[one.A], corners[one.B], corners[one.C] })).Where(one => Twice(one.Corners).Length() > 0).ToList();
        if (its.Count == 0)
            throw new ArgumentException("The solid has no volume.", nameof(triangles));
        Triangles = [.. its.Select(one => one.Corners)];
        var used = Triangles.SelectMany(one => one).ToList();
        (Least, Most) = (new(used.Min(corner => corner.X), used.Min(corner => corner.Y), used.Min(corner => corner.Z)), new(used.Max(corner => corner.X), used.Max(corner => corner.Y), used.Max(corner => corner.Z)));
        (FaceOf, Faces) = FlatFaces(its.ConvertAll(one => one.Numbers), Triangles, Near * used.Max(corner => Math.Max(Math.Abs(corner.X), Math.Max(Math.Abs(corner.Y), Math.Abs(corner.Z)))));

        // Pyramids from the middle of the solid to each triangle. The volume of a pyramid is below 0 where the triangle looks to the middle.
        var middle = Least + (Most - Least) * 0.5;
        var (volume, moment) = (0.0, new Vector3D(0, 0, 0));
        foreach (var one in Triangles)
        {
            var (a, b, c) = (one[0] - middle, one[1] - middle, one[2] - middle);
            var part = a.Dot(b.Cross(c)) / 6;
            volume += part;
            moment += (a + b + c) * (part / 4);
        }
        (VolumeMm3, FirstMomentMm4) = (volume, moment + middle * volume);
        if (!(volume > 0 && double.IsFinite(volume)))
            throw new ArgumentException("The solid has no volume, or its surface looks into the material.", nameof(triangles));
    }

    private static Vector3D Twice(Vector3D[] corners) => (corners[1] - corners[0]).Cross(corners[2] - corners[0]);

    // From the largest triangle to the smallest one: its face goes on over each edge while the next triangle is on the same plane.
    private static (int[] FaceOf, List<FlatFace> Faces) FlatFaces(List<(int A, int B, int C)> numbers, IReadOnlyList<Vector3D[]> triangles, double near)
    {
        var faceOf = Enumerable.Repeat(-1, triangles.Count).ToArray();
        var faces = new List<FlatFace>();
        var ofEdge = numbers.SelectMany((its, triangle) => new[] { (its.A, its.B), (its.B, its.C), (its.C, its.A) }.Select(edge => (edge, triangle))).ToLookup(one => one.edge, one => one.triangle);
        foreach (var first in Enumerable.Range(0, triangles.Count).OrderByDescending(triangle => Twice(triangles[triangle]).Length()))
        {
            if (faceOf[first] >= 0)
                continue;
            var outward = Twice(triangles[first]).Unit();
            var face = new FlatFace(outward, outward.Dot(triangles[first][0]));
            faceOf[first] = faces.Count;
            var next = new Queue<int>([first]);
            while (next.TryDequeue(out var triangle))
            {
                var (a, b, c) = numbers[triangle];
                foreach (var beside in ofEdge[(b, a)].Concat(ofEdge[(c, b)]).Concat(ofEdge[(a, c)]))
                    if (faceOf[beside] < 0 && Twice(triangles[beside]).Dot(outward) > 0 && triangles[beside].All(corner => Math.Abs(corner.Dot(outward) - face.Limit) <= near))
                    {
                        faceOf[beside] = faces.Count;
                        next.Enqueue(beside);
                    }
            }
            faces.Add(face);
        }
        return (faceOf, faces);
    }
}
