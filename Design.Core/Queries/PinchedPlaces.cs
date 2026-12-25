using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0305 item 2 (row B1.5, TASK-0667): the places where a solid holds by an edge or by a point only. The material has no thickness there,
// and no pair of faces measures it. The test is local: near a place of a sound solid, its faces make one closed fan, in which each edge has
// two faces. An edge with more than two faces, or a second fan, is a pinched place. The test uses doubles with a tolerance, because it only
// takes a "good" away and never gives one.
internal static class PinchedPlaces
{
    // Two points at most this length apart, in mm, are one point. A piece thinner than ten times this length has no fan of its own.
    private const double Near = 1e-9;

    // Two directions whose unit vectors differ by at most this value are one edge.
    private const double SameDirection = 1e-6;

    private readonly record struct V(double X, double Y, double Z)
    {
        public static V operator -(V a, V b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static V operator +(V a, V b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static V operator *(V a, double s) => new(a.X * s, a.Y * s, a.Z * s);

        public double Dot(V b) => (X * b.X) + (Y * b.Y) + (Z * b.Z);

        public V Cross(V b) => new((Y * b.Z) - (Z * b.Y), (Z * b.X) - (X * b.Z), (X * b.Y) - (Y * b.X));

        public double Length => Math.Sqrt(Dot(this));
    }

    private readonly record struct Box(V Low, V High)
    {
        public bool Meets(Box b)
            => Low.X <= b.High.X + Near && b.Low.X <= High.X + Near && Low.Y <= b.High.Y + Near && b.Low.Y <= High.Y + Near
                && Low.Z <= b.High.Z + Near && b.Low.Z <= High.Z + Near;
    }

    // One flat face: its corners, its unit normal and its box.
    private sealed record Face(V[] Corners, V Normal, Box Box);

    // True when the solid of the pieces has a pinched place. Null when the work passes its limit.
    public static bool? Any(NearestPoints.Tree tree, NearestPoints.WorkCount work)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(work);
        var faces = tree.Pieces.Select(Read).ToArray();
        var nodes = tree.Nodes.Select(node => new Box(Of(node.Low), Of(node.High))).ToArray();
        var seen = new HashSet<V>();
        foreach (var face in faces)
        {
            if (face is null)
                continue;
            if (Touching(tree, faces, nodes, face.Box, work) is not { } around)
                return null;

            // Each pinched edge ends at a corner of a face or where two edges cross, and so does each pinched point.
            var places = face.Corners.Concat(around.Where(other => other != face).SelectMany(other => Crossings(face, other)));
            foreach (var place in places)
            {
                if (!seen.Add(place))
                    continue;
                if (work.Add(around.Count))
                    return null;
                if (IsPinched(around, place))
                    return true;
            }
        }

        return false;
    }

    private static V Of(Vector3R point)
    {
        var (x, y, z) = point.ToDoubles();
        return new V(x, y, z);
    }

    private static Face? Read(NearestPoints.Piece piece)
    {
        if (!piece.IsPolygon)
            return null;
        var corners = piece.Vertices.Select(Of).ToArray();
        var normal = Of(piece.Normal);
        var size = normal.Length;
        var longest = 0.0;
        for (var i = 0; i < corners.Length; i++)
            longest = Math.Max(longest, (corners[(i + 1) % corners.Length] - corners[i]).Length);
        return size <= longest * Near * 10 ? null : new Face(corners, normal * (1 / size), new Box(Of(piece.Low), Of(piece.High)));
    }

    private static List<Face>? Touching(NearestPoints.Tree tree, Face?[] faces, Box[] nodes, Box box, NearestPoints.WorkCount work)
    {
        var found = new List<Face>();
        var stack = new Stack<int>([0]);
        while (stack.TryPop(out var index))
        {
            if (work.Add(1))
                return null;
            if (!nodes[index].Meets(box))
                continue;
            var node = tree.Nodes[index];
            if (!node.Leaf)
            {
                stack.Push(node.Left);
                stack.Push(node.Right);
                continue;
            }

            for (var k = node.Start; k < node.Start + node.Count; k++)
            {
                if (faces[tree.Order[k]] is { } face && face.Box.Meets(box))
                    found.Add(face);
            }
        }

        return found;
    }

    // The points where an edge of one face crosses an edge of another face, away from the corners of both.
    private static IEnumerable<V> Crossings(Face a, Face b)
    {
        for (var i = 0; i < a.Corners.Length; i++)
        {
            var (p, d) = (a.Corners[i], a.Corners[(i + 1) % a.Corners.Length] - a.Corners[i]);
            for (var j = 0; j < b.Corners.Length; j++)
            {
                var (q, e) = (b.Corners[j], b.Corners[(j + 1) % b.Corners.Length] - b.Corners[j]);
                var across = d.Cross(e);
                var square = across.Dot(across);
                if (square <= SameDirection * SameDirection * d.Dot(d) * e.Dot(e))
                    continue;
                var (s, t) = ((q - p).Cross(e).Dot(across) / square, (q - p).Cross(d).Dot(across) / square);
                var (x, y) = (p + (d * s), q + (e * t));
                if (s > 0 && s < 1 && t > 0 && t < 1 && (x - y).Length <= Near)
                    yield return x;
            }
        }
    }

    // The fans at one place. Each face that holds the place has two edges there, or it has none when the place is inside it.
    private static bool IsPinched(List<Face> around, V place)
    {
        var edges = new List<(V Direction, int Count, int Fan)>();
        var fans = 0;
        foreach (var face in around)
        {
            if (Edges(face, place) is not { } ends)
                continue;
            if (ends.Length == 0)
            {
                // A whole disc: one fan with no edge.
                fans++;
                continue;
            }

            var own = -1;
            foreach (var end in ends)
            {
                var at = edges.FindIndex(edge => (edge.Direction - end).Length <= SameDirection);
                if (at >= 0)
                {
                    if (edges[at].Count == 2)
                        return true;
                    edges[at] = edges[at] with { Count = edges[at].Count + 1 };
                }

                var fan = at >= 0 ? edges[at].Fan : own >= 0 ? own : edges.Count == 0 ? 0 : edges.Max(edge => edge.Fan) + 1;
                if (at < 0)
                    edges.Add((end, 1, fan));
                if (own >= 0 && own != fan)
                    edges = [.. edges.Select(edge => edge.Fan == own ? edge with { Fan = fan } : edge)];
                own = fan;
            }
        }

        return fans + edges.Select(edge => edge.Fan).Distinct().Count() > 1;
    }

    // The unit directions of the two edges of the face at the place: none when the place is inside the face, null when the face does not hold it.
    private static V[]? Edges(Face face, V place)
    {
        if (Math.Abs(face.Normal.Dot(place - face.Corners[0])) > Near)
            return null;
        var count = face.Corners.Length;
        for (var i = 0; i < count; i++)
        {
            var from = face.Corners[i] - place;
            if (from.Length > Near)
                continue;
            V Next(int step)
            {
                for (var k = 1; k < count; k++)
                {
                    var way = face.Corners[(((i + (step * k)) % count) + count) % count] - place;
                    if (way.Length > Near)
                        return way * (1 / way.Length);
                }

                return default;
            }

            return [Next(1), Next(-1)];
        }

        for (var i = 0; i < count; i++)
        {
            var d = face.Corners[(i + 1) % count] - face.Corners[i];
            var unit = d * (1 / Math.Max(d.Length, double.Epsilon));
            var r = place - face.Corners[i];
            var inside = face.Normal.Cross(unit).Dot(r);
            var along = r.Dot(unit);
            if (d.Length <= Near)
                continue;
            if (inside < -Near)
                return null;
            if (inside <= Near && along > 0 && along < d.Length)
                return [unit, unit * -1];
        }

        return [];
    }
}
