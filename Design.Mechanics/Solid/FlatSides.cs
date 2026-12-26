namespace Design.Mechanics.Solid;

// The flat faces of a closed surface of triangles whose corners are rounded (ADR-0406, item 7). The corners of an imported part have about 7 digits, thus the triangles of one
// flat side are not on one plane. They become one face here, and each corner moves onto the planes of its faces. The surface stays closed: a corner moves for all its triangles.
internal static class FlatSides
{
    // The rounding of a corner with 7 digits, as a part of the largest coordinate: 1 over 2 to the power 23. Half a step of float32 in the three directions together is below it.
    internal const double Rounding = 1.0 / 8388608;

    // A corner moves at most this many roundings (choice). A longer way says that the triangles are not flat sides with rounded corners.
    internal const double LongestWay = 8;

    // The rounding of a triangle grows with the way from it. Past this many times it does not grow, as the triangle is then too small to say a plane (choice).
    private const double LongestLever = 100;

    // How many times the planes and the corners look for each other (choice). A corner of three planes needs one time.
    private const int MostTurns = 40;

    // Two sides with a smaller angle, 0.06 degrees, are one side with rounded corners (choice). A ball of 100,000 triangles has larger angles.
    private const double AlmostOne = 1e-3;

    // A direction that is this near to the plane of the others gives no new plane to a corner.
    private const double SamePlane = 1e-6;

    // From the largest triangle to the smallest one: its face goes on over each edge while the next triangle is on the same plane. rounding: how far a corner can be from its true place.
    public static (int[] FaceOf, List<FlatFace> Faces) Join(IReadOnlyList<(int A, int B, int C)> triangles, IReadOnlyList<Vector3D> corners, double near, double rounding)
    {
        var faceOf = Enumerable.Repeat(-1, triangles.Count).ToArray();
        var faces = new List<FlatFace>();
        var ofEdge = ByEdge(triangles);
        foreach (var first in Enumerable.Range(0, triangles.Count).OrderByDescending(triangle => Twice(triangles[triangle], corners).Length()))
        {
            if (faceOf[first] >= 0)
                continue;
            var twice = Twice(triangles[first], corners);
            var (a, b, c) = (corners[triangles[first].A], corners[triangles[first].B], corners[triangles[first].C]);
            var (outward, size) = (twice.Unit(), twice.Length());
            var face = new FlatFace(outward, outward.Dot(a));
            faceOf[first] = faces.Count;
            var next = new Queue<int>([first]);
            while (next.TryDequeue(out var triangle))
                foreach (var beside in Beside(triangles, ofEdge, triangle))
                    if (faceOf[beside] < 0 && (Twice(triangles[beside], corners).Dot(outward) > 0 || IsLine(triangles[beside], corners, rounding))
                        && Numbers(triangles[beside]).All(corner => Math.Abs(corners[corner].Dot(outward) - face.Limit) <= near + rounding * (1 + Lever(corners[corner]))))
                    {
                        faceOf[beside] = faces.Count;
                        next.Enqueue(beside);
                    }
            faces.Add(face);

            // A place on the plane is a sum of the three corners with these parts. Each part takes the rounding of its corner with it.
            double Lever(Vector3D place) => rounding == 0 ? 0 : Math.Min(LongestLever, (Math.Abs((b - place).Cross(c - place).Dot(outward)) + Math.Abs((c - place).Cross(a - place).Dot(outward)) + Math.Abs((a - place).Cross(b - place).Dot(outward))) / size);
        }
        return (faceOf, faces);
    }

    // The faces of rounded corners, and the corners on their planes, or null when a corner finds no place near its own. near: a corner nearer to a plane is on it.
    public static (int[] FaceOf, List<FlatFace> Faces, Vector3D[] Corners)? Of(IReadOnlyList<(int A, int B, int C)> triangles, IReadOnlyList<Vector3D> given, double near, double rounding)
    {
        var (faceOf, faces) = Join(triangles, given, near, rounding);
        var ofFace = Enumerable.Range(0, triangles.Count).ToLookup(triangle => faceOf[triangle]);
        var cornersOf = Enumerable.Range(0, faces.Count).Select(face => ofFace[face].SelectMany(triangle => Numbers(triangles[triangle])).Distinct().ToArray()).ToArray();
        // A face of three corners has its plane from them. The corners of each other face must come to its plane, also those of a triangle on an edge of the face that is only a line.
        var ofEdge = ByEdge(triangles);
        var planesOf = Enumerable.Range(0, triangles.Count).SelectMany(triangle => (IsLine(triangles[triangle], given, rounding) ? Beside(triangles, ofEdge, triangle).Select(beside => faceOf[beside]) : [])
            .Append(faceOf[triangle]).SelectMany(face => Numbers(triangles[triangle]).Select(corner => (corner, face)))).Where(one => cornersOf[one.face].Length > 3)
            .Distinct().OrderBy(one => one.corner).ThenBy(one => one.face).ToLookup(one => one.corner, one => one.face);

        var corners = given.ToArray();
        for (var turn = 0; ; turn++)
        {
            for (var face = 0; face < faces.Count; face++)
                if (cornersOf[face].Length > 3 && cornersOf[face].Any(corner => !IsOn(corners[corner], faces[face])))
                {
                    var twice = ofFace[face].Aggregate(new Vector3D(0, 0, 0), (sum, triangle) => sum + Twice(triangles[triangle], corners));
                    if (!(twice.Length() > near * near))
                        return null;
                    var outward = twice.Unit();
                    faces[face] = new(outward, cornersOf[face].Sum(corner => corners[corner].Dot(outward)) / cornersOf[face].Length);
                }
            foreach (var its in planesOf)
                if (its.Any(face => !IsOn(corners[its.Key], faces[face])))
                    corners[its.Key] = Onto(corners[its.Key], its.Select(face => faces[face]));
            if (planesOf.Any(its => !((corners[its.Key] - given[its.Key]).Length() <= LongestWay * rounding)))
                return null;
            if (planesOf.All(its => its.All(face => IsOn(corners[its.Key], faces[face]))))
                break;
            if (turn == MostTurns)
                return null;
        }
        for (var face = 0; face < faces.Count; face++)
            if (cornersOf[face].Length == 3)
            {
                // The corners of a small triangle can move to one place or to one line. Such a triangle has no plane.
                var twice = Twice(triangles[ofFace[face].First()], corners);
                if (!(twice.Length() > near * near))
                    return null;
                faces[face] = new(twice.Unit(), twice.Unit().Dot(corners[cornersOf[face][0]]));
            }
        return (faceOf, faces, corners);

        bool IsOn(Vector3D corner, FlatFace face) => Math.Abs(corner.Dot(face.Outward) - face.Limit) <= near / 2;
    }

    // True when two faces that touch at an edge look the same way, up to this sine: they are one side with corners that are more rounded than Rounding.
    public static bool AreAlmostOne(IReadOnlyList<(int A, int B, int C)> triangles, int[] faceOf, List<FlatFace> faces)
    {
        var ofEdge = ByEdge(triangles);
        return Enumerable.Range(0, triangles.Count).Any(triangle => Beside(triangles, ofEdge, triangle).Any(beside => faceOf[beside] != faceOf[triangle]
            && faces[faceOf[triangle]].Outward is var one && faces[faceOf[beside]].Outward is var other && one.Dot(other) > 0 && one.Cross(other).Length() < AlmostOne));
    }

    // The nearest place that is on the planes. A plane that the ones before it already give changes nothing.
    private static Vector3D Onto(Vector3D corner, IEnumerable<FlatFace> planes)
    {
        var directions = new List<Vector3D>();
        foreach (var (outward, limit) in planes)
        {
            var own = directions.Aggregate(outward, (rest, direction) => rest - direction * direction.Dot(outward));
            if (own.Length() <= SamePlane)
                continue;
            corner += own * ((limit - corner.Dot(outward)) / own.Dot(own));
            directions.Add(own.Unit());
        }
        return corner;
    }

    // A triangle that is a line up to the rounding, as beside a corner in the middle of an edge. The side that it looks to says nothing.
    private static bool IsLine((int A, int B, int C) triangle, IReadOnlyList<Vector3D> corners, double rounding)
        => Twice(triangle, corners).Length() <= 4 * rounding * Math.Max((corners[triangle.B] - corners[triangle.A]).Length(), Math.Max((corners[triangle.C] - corners[triangle.B]).Length(), (corners[triangle.A] - corners[triangle.C]).Length()));

    public static Vector3D Twice((int A, int B, int C) triangle, IReadOnlyList<Vector3D> corners) => (corners[triangle.B] - corners[triangle.A]).Cross(corners[triangle.C] - corners[triangle.A]);

    private static int[] Numbers((int A, int B, int C) triangle) => [triangle.A, triangle.B, triangle.C];

    private static ILookup<(int, int), int> ByEdge(IReadOnlyList<(int A, int B, int C)> triangles)
        => triangles.SelectMany((its, triangle) => new[] { (its.A, its.B), (its.B, its.C), (its.C, its.A) }.Select(edge => (edge, triangle))).ToLookup(one => one.edge, one => one.triangle);

    private static IEnumerable<int> Beside(IReadOnlyList<(int A, int B, int C)> triangles, ILookup<(int, int), int> ofEdge, int triangle)
        => triangles[triangle] is var (a, b, c) ? ofEdge[(b, a)].Concat(ofEdge[(c, b)]).Concat(ofEdge[(a, c)]) : [];
}
