namespace Design.Mechanics.Solid;

// The places where the material of a solid is thin (ADR-0406). Bricks that are larger than a thin wall, or than a neck between two notches, move far too little, and three such grids
// agree on it. So the calculation looks for these places before it makes the bricks.
internal static class ThinMaterial
{
    // Two sides of a wall look away from each other up to this sine, 15 degrees (choice). Two sides with a larger angle are the end of a wedge, which is no thin wall.
    private const double Aslant = 0.2588;

    // The middle of the material between two places of the surface, the direction from one to the other, of length 1, and the length.
    public readonly record struct Wall(Vector3D Middle, Vector3D Along, double Mm);

    // A corner or an edge of the surface that goes into the material, as a notch does, with its triangles. To: the other end of an edge, or the same corner.
    private sealed record Tip(Vector3D From, Vector3D To, List<int> Triangles);

    // One look at two things of the surface that are near each other.
    private readonly record struct Thing(Vector3D Least, Vector3D Most, int Triangle, Tip? Tip);

    // The walls and necks that are thinner than the limit. Where the surface only bulges out, two flat pieces that look away from each other say it. Where it goes in, so
    // that the material is thinnest at an edge or a corner, that edge or corner takes part too.
    public static List<Wall> Of(ClosedSolid solid, double limit, CancellationToken stop)
    {
        var triangles = solid.Given;
        Vector3D[] outwards = [.. solid.FaceOf.Select(face => solid.Faces[face].Outward)];
        var things = Enumerable.Range(0, triangles.Count).Select(triangle => Around(triangles[triangle], triangle, null))
            .Concat(Tips(triangles, outwards).Select(tip => Around([tip.From, tip.To], -1, tip))).OrderBy(thing => thing.Least.X).ToArray();
        var walls = new List<Wall>();
        for (var one = 0; one < things.Length; one++)
        {
            stop.ThrowIfCancellationRequested();
            for (var other = one + 1; other < things.Length && things[other].Least.X <= things[one].Most.X + limit; other++)
                if (things[other].Least.Y <= things[one].Most.Y + limit && things[one].Least.Y <= things[other].Most.Y + limit
                    && things[other].Least.Z <= things[one].Most.Z + limit && things[one].Least.Z <= things[other].Most.Z + limit
                    && Between(things[one], things[other]) is { } wall && wall.Mm < limit)
                    walls.Add(wall);
        }
        return walls;

        Wall? Between(Thing one, Thing other) => (one.Tip, other.Tip) switch
        {
            (null, null) => outwards[one.Triangle].Dot(outwards[other.Triangle]) > -Straight ? null : BetweenFaces(triangles[one.Triangle], triangles[other.Triangle], outwards[other.Triangle]),
            ({ } tip, null) => FromTip(tip, triangles[other.Triangle], outwards[other.Triangle], triangles, outwards),
            (null, { } tip) => FromTip(tip, triangles[one.Triangle], outwards[one.Triangle], triangles, outwards),
            ({ } tip, { } another) => BetweenTips(tip, another, triangles, outwards),
        };
    }

    // The cosine of the same angle.
    private static readonly double Straight = Math.Sqrt(1 - Aslant * Aslant);

    private static Thing Around(Vector3D[] corners, int triangle, Tip? tip)
        => new(new(corners.Min(corner => corner.X), corners.Min(corner => corner.Y), corners.Min(corner => corner.Z)), new(corners.Max(corner => corner.X), corners.Max(corner => corner.Y), corners.Max(corner => corner.Z)), triangle, tip);

    // The edges that go in, and the corners with such an edge. An edge with no second triangle beside it goes over a corner of another triangle: it stays, as nobody knows.
    private static IEnumerable<Tip> Tips(IReadOnlyList<Vector3D[]> triangles, Vector3D[] outwards)
    {
        var ofEdge = Enumerable.Range(0, triangles.Count).SelectMany(triangle => Enumerable.Range(0, 3).Select(at => (Edge: (triangles[triangle][at], triangles[triangle][(at + 1) % 3]), triangle)))
            .ToLookup(one => one.Edge, one => one.triangle);
        var ofCorner = Enumerable.Range(0, triangles.Count).SelectMany(triangle => triangles[triangle].Select(corner => (corner, triangle))).ToLookup(one => one.corner, one => one.triangle);
        var corners = new HashSet<Vector3D>();
        foreach (var its in ofEdge)
        {
            var (from, to) = its.Key;
            foreach (var triangle in its)
            {
                var others = ofEdge[(to, from)].ToList();
                if (others.Count > 0 && (others.Exists(other => other < triangle) || !others.Exists(other => (Middle(triangles[other]) - from).Dot(outwards[triangle]) > 1e-9 * (to - from).Length())))
                    continue;
                yield return new(from, to, [triangle, .. others]);
                foreach (var corner in new[] { from, to })
                    if (corners.Add(corner))
                        yield return new(corner, corner, [.. ofCorner[corner]]);
            }
        }
    }

    private static Vector3D Middle(Vector3D[] corners) => (corners[0] + corners[1] + corners[2]) * (1.0 / 3);

    // The least distance of two flat pieces that look away from each other, where one is behind the other. The distance is 0 for a wall that the rounding of the corners made flat.
    private static Wall? BetweenFaces(Vector3D[] one, Vector3D[] other, Vector3D outward)
    {
        var part = Over(one, other, outward);
        return part.Length < 3 || !(CutCell.Area(part) > 1e-9 * CutCell.Area(one)) ? null : Nearest(part, other, outward) ?? (part.Max(corner => (other[0] - corner).Dot(outward)) == 0 ? new(part[0], outward, 0) : null);
    }

    // From an edge or a corner that goes in, straight to a flat piece behind it.
    private static Wall? FromTip(Tip tip, Vector3D[] face, Vector3D outward, IReadOnlyList<Vector3D[]> triangles, Vector3D[] outwards)
        => LooksAlong(tip, outward, triangles, outwards) && Over([tip.From, tip.To], face, outward) is { Length: > 0 } part ? Nearest(part, face, outward) : null;

    private static Wall? Nearest(Vector3D[] part, Vector3D[] face, Vector3D outward)
    {
        var nearest = part.MinBy(corner => (face[0] - corner).Dot(outward));
        var length = (face[0] - nearest).Dot(outward);
        // Below 0 the two pieces have air between them, and not material.
        return part.Max(corner => (face[0] - corner).Dot(outward)) > 0 ? new(nearest + outward * (length / 2), outward, Math.Max(0, length)) : null;
    }

    // The part of a triangle or of an edge that a flat piece covers, seen along its direction.
    private static Vector3D[] Over(Vector3D[] one, Vector3D[] face, Vector3D outward)
    {
        var part = one;
        for (var at = 0; at < 3 && part.Length > 0; at++)
        {
            var side = (face[(at + 1) % 3] - face[at]).Cross(outward);
            var over = Array.ConvertAll(part, corner => (corner - face[at]).Dot(side));
            var next = new List<Vector3D>();
            for (var corner = 0; corner < part.Length; corner++)
            {
                var after = (corner + 1) % part.Length;
                if (over[corner] <= 0)
                    next.Add(part[corner]);
                if (over[corner] > 0 != over[after] > 0 && (part.Length > 2 || corner == 0))
                    next.Add(part[corner] + (part[after] - part[corner]) * (over[corner] / (over[corner] - over[after])));
            }
            part = [.. next];
        }
        return part;
    }

    private static Wall? BetweenTips(Tip one, Tip other, IReadOnlyList<Vector3D[]> triangles, Vector3D[] outwards)
    {
        var (from, to) = NearestPlaces(one, other);
        var length = (to - from).Length();
        if (!(length > 1e-9 * Math.Max((one.To - one.From).Length(), (other.To - other.From).Length())))
            return null;
        var along = (to - from) * (1 / length);
        return LooksAlong(one, along, triangles, outwards) && LooksAlong(other, -along, triangles, outwards) ? new((from + to) * 0.5, along, length) : null;
    }

    // The two nearest places of two edges. An edge of length 0 is a corner.
    private static (Vector3D From, Vector3D To) NearestPlaces(Tip one, Tip other)
    {
        var (u, v, between) = (one.To - one.From, other.To - other.From, one.From - other.From);
        var (uu, vv, uv, u0, v0) = (u.Dot(u), v.Dot(v), u.Dot(v), u.Dot(between), v.Dot(between));
        var apart = uu * vv - uv * uv;
        var onOne = apart > 1e-12 * uu * vv ? Math.Clamp((uv * v0 - vv * u0) / apart, 0, 1) : 0;
        var onOther = vv > 0 ? Math.Clamp((uv * onOne + v0) / vv, 0, 1) : 0;
        onOne = uu > 0 ? Math.Clamp((uv * onOther - u0) / uu, 0, 1) : 0;
        return (one.From + u * onOne, other.From + v * onOther);
    }

    // True when the material goes on from the tip along this direction, and the surface around the tip goes away from it on each side.
    private static bool LooksAlong(Tip tip, Vector3D along, IReadOnlyList<Vector3D[]> triangles, Vector3D[] outwards)
    {
        var (nearest, outward) = (double.NegativeInfinity, new Vector3D(0, 0, 0));
        var edge = tip.To - tip.From;
        var isCorner = edge.Length() == 0;
        if (!isCorner && Math.Abs(edge.Unit().Dot(along)) > Aslant)
            return false;
        foreach (var triangle in tip.Triangles)
            foreach (var corner in triangles[triangle])
            {
                var away = corner - tip.From;
                if (!isCorner)
                    away -= edge * (away.Dot(edge) / edge.Dot(edge));
                if (corner == tip.From || corner == tip.To)
                    continue;
                var part = away.Unit().Dot(along);
                if (part > Aslant)
                    return false;
                // The side of the surface that is nearest to the direction says if the direction is in the material. The two triangles of an edge say it together.
                if (part > nearest + 1e-9)
                    (nearest, outward) = (part, new(0, 0, 0));
                if (part >= nearest - 1e-9)
                    outward += outwards[triangle];
            }
        return outward.Dot(along) < 0;
    }
}
