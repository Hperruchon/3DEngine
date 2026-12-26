namespace Design.Mechanics.Solid;

// One face of a block: its corners in their order seen from outside the block, the direction out of the block, and the number of the wall that it shares with
// another block of the same brick.
internal sealed record BlockFace(int[] Corners, Vector3D Outward, int Wall);

// A piece of material with flat faces and no hollow, that a brick can cut.
internal sealed record Block(Vector3D[] Corners, BlockFace[] Faces)
{
    // In place of the number of a wall: the face is on a side of the brick.
    public const int Cut = -1;

    public Vector3D[] CornersOf(BlockFace face) => [.. face.Corners.Select(corner => Corners[corner])];

    // The piece of the block where the direction gives less than the limit, or null. A corner nearer than `near` to the plane is on it. isLost: the corners on the
    // plane do not go round one face, thus the piece has no shape. A block that is almost as thin as `near` does this.
    public Block? Below(Vector3D direction, double limit, double near, int wall, ref bool isLost)
    {
        var over = Array.ConvertAll(Corners, corner => corner.Dot(direction) - limit);
        var sides = Array.ConvertAll(over, distance => distance > near ? 1 : distance < -near ? -1 : 0);
        if (!sides.Contains(-1))
            return null;
        if (!sides.Contains(1))
            return this;

        var (corners, isOn) = (new List<Vector3D>(), new List<bool>());
        var kept = new int[Corners.Length];
        for (var corner = 0; corner < kept.Length; corner++)
        {
            kept[corner] = corners.Count;
            if (sides[corner] <= 0)
                Add(Corners[corner], sides[corner] == 0);
        }
        // Two faces share an edge, thus its cut is one corner for the two.
        var ofEdges = new Dictionary<(int, int), int>();
        int CornerOf(int one, int other)
        {
            var (from, to) = (Math.Min(one, other), Math.Max(one, other));
            if (!ofEdges.TryGetValue((from, to), out var number))
            {
                ofEdges[(from, to)] = number = corners.Count;
                Add(Corners[from] + (Corners[to] - Corners[from]) * (over[from] / (over[from] - over[to])), true);
            }
            return number;
        }

        // The new face goes along the cut of each face that stays, the other way round.
        var (faces, next) = (new List<BlockFace>(), new Dictionary<int, int>());
        foreach (var face in Faces.Where(face => face.Corners.Any(corner => sides[corner] < 0)))
        {
            var its = new List<int>();
            for (var at = 0; at < face.Corners.Length; at++)
            {
                var (corner, after) = (face.Corners[at], face.Corners[(at + 1) % face.Corners.Length]);
                if (sides[corner] <= 0)
                    its.Add(kept[corner]);
                if (sides[corner] * sides[after] < 0)
                    its.Add(CornerOf(corner, after));
            }
            faces.Add(face with { Corners = [.. its] });
            for (var at = 0; at < its.Count; at++)
                if (isOn[its[at]] && isOn[its[(at + 1) % its.Count]])
                    next[its[(at + 1) % its.Count]] = its[at];
        }
        var around = new List<int>();
        for (var corner = next.Keys.DefaultIfEmpty(-1).Min(); around.Count < next.Count && next.ContainsKey(corner); corner = next[corner])
            around.Add(corner);
        if (around.Count < 3 || around.Count < next.Count)
        {
            isLost = true;
            return null;
        }
        faces.Add(new([.. around], direction, wall));
        return new([.. corners], [.. faces]);

        void Add(Vector3D corner, bool isOnThePlane)
        {
            corners.Add(corner);
            isOn.Add(isOnThePlane);
        }
    }

    public double VolumeMm3() => Pyramids().Sum(pyramid => pyramid.SixVolumes) / 6;

    // The faces on one side of the brick, the plane where the direction gives the limit.
    public IEnumerable<Vector3D[]> OnSide(Vector3D direction, double limit, double near)
        => Faces.Where(face => face.Wall == Cut).Select(CornersOf).Where(corners => corners.All(corner => Math.Abs(corner.Dot(direction) - limit) <= 2 * near));

    // The block as pyramids with three sides, from its first corner to each face that does not have it. Six times the volume of each one.
    public IEnumerable<(Vector3D Top, Vector3D A, Vector3D B, Vector3D C, double SixVolumes)> Pyramids()
    {
        foreach (var face in Faces.Where(face => !face.Corners.Contains(0)))
            for (var at = 1; at + 1 < face.Corners.Length; at++)
            {
                var (a, b, c) = (Corners[face.Corners[0]], Corners[face.Corners[at]], Corners[face.Corners[at + 1]]);
                yield return (Corners[0], a, b, c, (a - Corners[0]).Dot((b - Corners[0]).Cross(c - Corners[0])));
            }
    }
}

// The integrals over the material of a brick that a solid cuts (docs/design/sheets/resistance.md, section B3). The 5 x 5 x 5 points of Gauss of the brick
// stay, and each one gets the weight that makes the integral of the stiffness exact. Thus a weight can be below 0.
internal static class CutCell
{
    public const int Along = 5;

    // The points of Gauss from 0 to 1, five and seven of them.
    public static readonly double[] Places = FivePlaces();
    private static readonly double[] SevenPlaces = [.. new[] { -0.9491079123427585, -0.7415311855993944, -0.4058451513773972, 0, 0.4058451513773972, 0.7415311855993944, 0.9491079123427585 }
        .Select(place => (1 + place) / 2)];
    private static readonly double[] SevenWeights = [.. new[] { 0.1294849661688697, 0.2797053914892767, 0.3818300505051189, 0.4179591836734694, 0.3818300505051189, 0.2797053914892767, 0.1294849661688697 }
        .Select(weight => weight / 2)];

    // The weight of each point in mm3, along x first, then y, then z. The stiffness has at most the power 4 along each direction, and the power 10 in all. Five
    // points take the first, and seven points in a pyramid take the second, with the power 2 of its shape.
    public static double[] Weights(IEnumerable<Block> blocks, Vector3D from, Vector3D size)
    {
        var weights = new double[Along * Along * Along];
        Span<double> x = stackalloc double[Along], y = stackalloc double[Along], z = stackalloc double[Along];
        foreach (var (top, a, b, c, sixVolumes) in blocks.SelectMany(block => block.Pyramids()))
            for (var point = 0; point < 343; point++)
            {
                var (one, two, three) = (point / 49, point / 7 % 7, point % 7);
                var (down, over) = (SevenPlaces[one], SevenPlaces[two]);
                var place = top + ((a - top) + ((b - a) + (c - b) * SevenPlaces[three]) * over) * down - from;
                var weight = sixVolumes * (down * down * over) * (SevenWeights[one] * SevenWeights[two] * SevenWeights[three]);
                Curves(place.X / size.X, x);
                Curves(place.Y / size.Y, y);
                Curves(place.Z / size.Z, z);
                for (var k = 0; k < Along; k++)
                    for (var j = 0; j < Along; j++)
                    {
                        var part = weight * z[k] * y[j];
                        for (var i = 0; i < Along; i++)
                            weights[i + Along * (j + Along * k)] += part * x[i];
                    }
            }
        return weights;
    }

    // Points on a flat face with no hollow, and the area of each one. They take the power 8, thus a load that changes evenly gives exact forces on the nodes.
    public static IEnumerable<(Vector3D Place, double AreaMm2)> FacePoints(Vector3D[] corners)
    {
        for (var at = 1; at + 1 < corners.Length; at++)
        {
            var (a, b, c) = (corners[0], corners[at], corners[at + 1]);
            // Three corners can be on one line, where a plane cuts through a corner.
            var twice = (b - a).Cross(c - a).Length();
            if (!(twice > 0))
                continue;
            for (var one = 0; one < Along; one++)
                for (var two = 0; two < Along; two++)
                    yield return (a + ((b - a) + (c - b) * Places[two]) * Places[one], twice * Places[one] * (FiveWeights[one] * FiveWeights[two]));
        }
    }

    private static readonly double[] FiveWeights = [.. Places.Select((_, point) => Enumerable.Range(0, 7).Sum(seven => SevenWeights[seven] * CurveOf(point, SevenPlaces[seven])))];

    // The curve of each point: 1 at its point and 0 at the four others.
    private static void Curves(double at, Span<double> curves)
    {
        var (a, b, c, d, e) = (at - Places[0], at - Places[1], at - Places[2], at - Places[3], at - Places[4]);
        var (low, high) = (a * b, d * e);
        (curves[0], curves[1], curves[2], curves[3], curves[4]) = (b * c * high * Heights[0], a * c * high * Heights[1], low * high * Heights[2], low * c * e * Heights[3], low * c * d * Heights[4]);
    }

    private static readonly double[] Heights = [.. Places.Select((at, point) => 1 / Places.Where((_, other) => other != point).Aggregate(1.0, (product, other) => product * (at - other)))];

    private static double CurveOf(int point, double at)
    {
        var curve = 1.0;
        for (var other = 0; other < Along; other++)
            if (other != point)
                curve *= (at - Places[other]) / (Places[point] - Places[other]);
        return curve;
    }

    private static double[] FivePlaces()
    {
        var (inner, outer) = (Math.Sqrt(5 - 2 * Math.Sqrt(10.0 / 7)) / 3, Math.Sqrt(5 + 2 * Math.Sqrt(10.0 / 7)) / 3);
        return [(1 - outer) / 2, (1 - inner) / 2, 0.5, (1 + inner) / 2, (1 + outer) / 2];
    }

    // The area where two flat faces on one plane cover each other. direction: across the plane, of length 1.
    public static double SharedArea(Vector3D[] one, Vector3D[] other, Vector3D direction)
    {
        var middle = other.Aggregate(new Vector3D(0, 0, 0), (sum, corner) => sum + corner) * (1.0 / other.Length);
        List<Vector3D> left = [.. one];
        for (var at = 0; at < other.Length && left.Count > 0; at++)
        {
            var across = (other[(at + 1) % other.Length] - other[at]).Cross(direction);
            if (across.Dot(middle - other[at]) < 0)
                across = -across;
            var (from, inside) = (left, Array.ConvertAll([.. left], corner => across.Dot(corner - other[at])));
            left = [];
            for (var corner = 0; corner < from.Count; corner++)
            {
                var after = (corner + 1) % from.Count;
                if (inside[corner] >= 0)
                    left.Add(from[corner]);
                if (inside[corner] * inside[after] < 0)
                    left.Add(from[corner] + (from[after] - from[corner]) * (inside[corner] / (inside[corner] - inside[after])));
            }
        }
        return left.Count < 3 ? 0 : Area(left);
    }

    public static double Area(IReadOnlyList<Vector3D> corners)
    {
        var twice = new Vector3D(0, 0, 0);
        for (var at = 1; at + 1 < corners.Count; at++)
            twice += (corners[at] - corners[0]).Cross(corners[at + 1] - corners[0]);
        return twice.Length() / 2;
    }
}
