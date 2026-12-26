namespace Design.Mechanics.Solid;

// One flat face of a solid: the direction out of the material, of length 1, and the limit: a place p is on the face when Outward . p is the limit.
internal readonly record struct FlatFace(Vector3D Outward, double Limit);

// The part to calculate: a closed surface of triangles, with any shape and any turn (docs/design/sheets/resistance.md, section B3). It can have holes, hollows and more
// than one piece. The corners of each triangle go counterclockwise, seen from outside the material. A round face is many triangles.
public sealed class ClosedSolid
{
    // Triangles on one plane up to this part of the largest coordinate are one flat face (choice). It is far above the rounding.
    internal const double Near = 1e-12;

    // The corners go onto the planes of their faces when this changes the volume by less than this part (choice).
    private const double LargestChange = 1e-3;

    // The corners of each triangle that has an area, on the planes of its faces, and the flat face that it is on.
    internal IReadOnlyList<Vector3D[]> Triangles { get; }

    // The same triangles with the corners that the caller gave. A wall as thin as the rounding is still a wall here.
    internal IReadOnlyList<Vector3D[]> Given { get; }

    // The corners are too rounded for flat faces: a side is still more than one face, with planes that are almost the same. The cuts can then lose material or cross by the rounding.
    internal bool IsRough { get; }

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
        var its = triangles.Where(one => FlatSides.Twice(one, corners).Length() > 0).ToList();
        if (its.Count == 0)
            throw new ArgumentException("The solid has no volume.", nameof(triangles));
        var most = its.SelectMany(one => new[] { corners[one.A], corners[one.B], corners[one.C] }).Max(corner => Math.Max(Math.Abs(corner.X), Math.Max(Math.Abs(corner.Y), Math.Abs(corner.Z))));
        var (near, places) = (Near * most, corners);
        // A solid that is as thin as the rounding would lose its volume. It keeps the corners of the caller.
        if (FlatSides.Of(its, corners, near, FlatSides.Rounding * most) is { } sides && VolumeOf(corners) is var given && Math.Abs(VolumeOf(sides.Corners) - given) <= LargestChange * given)
            (FaceOf, Faces, places, IsRough) = (sides.FaceOf, sides.Faces, sides.Corners, FlatSides.AreAlmostOne(its, sides.FaceOf, sides.Faces));
        else
            ((FaceOf, Faces), IsRough) = (FlatSides.Join(its, corners, near, 0), true);
        // A triangle that was only a line has no area now.
        var isFlat = its.ConvertAll(one => FlatSides.Twice(one, places) is var twice && twice.Length() > near * near);
        FaceOf = [.. FaceOf.Where((_, triangle) => isFlat[triangle])];
        Triangles = [.. its.Where((_, triangle) => isFlat[triangle]).Select(one => new[] { places[one.A], places[one.B], places[one.C] })];
        Given = [.. its.Where((_, triangle) => isFlat[triangle]).Select(one => new[] { corners[one.A], corners[one.B], corners[one.C] })];
        var used = Triangles.SelectMany(one => one).ToList();
        (Least, Most) = (new(used.Min(corner => corner.X), used.Min(corner => corner.Y), used.Min(corner => corner.Z)), new(used.Max(corner => corner.X), used.Max(corner => corner.Y), used.Max(corner => corner.Z)));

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

        // From a corner of the solid, so that a place far from 0 costs no digits.
        double VolumeOf(IReadOnlyList<Vector3D> of) => its.Sum(one => (of[one.A] - corners[its[0].A]).Dot((of[one.B] - corners[its[0].A]).Cross(of[one.C] - corners[its[0].A]))) / 6;
    }
}
