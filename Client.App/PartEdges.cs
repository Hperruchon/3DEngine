using Client.Core.Models;
using Client.Core.Picking;
using Design.Contracts.Sketch;
using Design.Core.Queries;

namespace Client.App;

using Vertex = (double X, double Y, double Z);

// Row B3.4 (TASK-0691, C27): the edges of a part before its step of rounds, by the names that the step takes. The engine rounds only the edges of
// its list, so the window finds the smooth line, the outline of a side and the four corners.
internal sealed class PartEdges
{
    // A corner is one vertex of the B-Rep, so its edges have the same numbers but for the rounding of a move.
    private const double Same = 1e-6;

    private readonly List<(string Name, EdgeEntry Entry, List<Vertex> Ends, bool Flat)> _edges;

    private readonly IReadOnlyList<FaceEntry> _faces;

    public PartEdges(FacesInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        _faces = info.Faces;
        var faces = info.Faces.ToDictionary(face => face.Reference);
        _edges = [.. info.Edges.Select(edge => (Name(edge), edge, Ends(edge), new[] { edge.First, edge.Second }.All(face => faces.GetValueOrDefault(face)?.Normal is not null)))];
    }

    // One text for one edge: a person or an agent can give its two faces in the other order.
    public static string Key(string edge) => string.Join(',', edge.Split(',').Select(face => face.Trim().ToUpperInvariant()).Order(StringComparer.Ordinal));

    public static IReadOnlyList<string> List(string? edges) => edges is null ? [] : [.. edges.Split('|').Select(edge => edge.Trim())];

    public static bool Has(IEnumerable<string> list, string edge) => list.Any(other => Key(other) == Key(edge));

    public IReadOnlyList<FaceSegment> Lines(IReadOnlyList<string> chosen) => [.. _edges.Where(edge => Has(chosen, edge.Name)).SelectMany(edge => edge.Entry.Segments)];

    // The edge under a tap, or null: the nearest line that no other side of the part hides, then the edge that the round under the tap replaced.
    public string? At(Camera camera, double width, double height, double x, double y, PickHit? hit, IReadOnlyList<string> chosen, double value)
    {
        var ray = Picker.RayThrough(camera, x, y, width, height);
        var seen = _faces.Where(face => FaceOverlay.Seen(face, camera)).Select(face => face.Reference).ToHashSet();
        var open = _edges.Where(edge => (seen.Contains(edge.Entry.First) || seen.Contains(edge.Entry.Second)) && !(hit is { } front && Depth(ray, edge.Entry) > front.Distance * 1.04)).Select(edge => edge.Entry).ToList();
        if (FaceOverlay.Nearest(open, camera, width, height, x, y) is { } near)
            return Name(near);
        return hit is not { } on ? null : _edges.Where(edge => Has(chosen, edge.Name)).Select(edge => (edge.Name, Away: edge.Entry.Segments.Min(line => Away(line, (on.Point.X, on.Point.Y, on.Point.Z)))))
            .Where(edge => edge.Away <= value * 1.001).OrderBy(edge => edge.Away).Select(edge => edge.Name).FirstOrDefault();
    }

    // C27: a round corner makes its two other edges one smooth line, so the round of one follows to the other.
    public IReadOnlyList<string> Line(string start, IReadOnlyList<string> chosen)
    {
        var line = new List<string> { start };
        for (var i = 0; i < line.Count; i++)
        {
            foreach (var end in _edges.Where(edge => Key(edge.Name) == Key(line[i])).SelectMany(edge => edge.Ends).ToList())
            {
                var others = _edges.Where(edge => Key(edge.Name) != Key(line[i]) && edge.Ends.Any(other => Near(other, end))).Select(edge => edge.Name).ToList();
                if (others.Count == 2 && others.Where(other => !Has(chosen, other)).ToList() is [var next] && !Has(line, next))
                    line.Add(next);
            }
        }

        return line;
    }

    // The outside line of a side, with no edge of its holes. A side has one outside line, the longest from end to end.
    public IReadOnlyList<string> Outline(DatumReference face)
    {
        var best = (Size: 0.0, Names: (IReadOnlyList<string>)[]);
        foreach (var loop in Loops(face))
        {
            var points = loop.SelectMany(edge => edge.Entry.Segments).Select(line => line.Start).ToList();
            var size = new Func<DatumPoint, double>[] { point => point.X, point => point.Y, point => point.Z }.Sum(of => Square(points.Max(of) - points.Min(of)));
            if (size > best.Size)
                best = (size, [.. loop.Select(edge => edge.Name)]);
        }

        return best.Names;
    }

    // Row B5.12: the closed line of edges with this edge, on the side of the part that the lines of the tongue go out of. Outside line or opening.
    public IReadOnlyList<string> Rim(string edge, IReadOnlyList<FaceSegment> tongue)
    {
        if (_edges.FirstOrDefault(one => Key(one.Name) == Key(edge)).Entry is not { } entry)
            return [];
        foreach (var face in _faces.Where(face => face.Reference == entry.First || face.Reference == entry.Second))
        {
            if (face.Normal is { } n && tongue.Any(line => (n.X * (line.Start.X - face.Point.X)) + (n.Y * (line.Start.Y - face.Point.Y)) + (n.Z * (line.Start.Z - face.Point.Z)) > Same))
                return [.. Loops(face.Reference).Single(loop => loop.Any(one => Key(one.Name) == Key(edge))).Select(one => one.Name)];
        }

        return [];
    }

    private IEnumerable<List<(string Name, EdgeEntry Entry, List<Vertex> Ends, bool Flat)>> Loops(DatumReference face)
    {
        var rest = _edges.Where(edge => edge.Entry.First == face || edge.Entry.Second == face).ToList();
        while (rest.Count > 0)
        {
            var loop = rest.Take(1).ToList();
            rest.RemoveAt(0);
            while (rest.FindIndex(edge => edge.Ends.Any(end => loop.Any(other => other.Ends.Any(one => Near(one, end))))) is >= 0 and var next)
            {
                loop.Add(rest[next]);
                rest.RemoveAt(next);
            }

            yield return loop;
        }
    }

    // The four edges that stand, or none for a part that has another number of them.
    public IReadOnlyList<string> Corners()
    {
        List<string> four = [.. _edges.Where(edge => edge.Flat && edge.Entry.Segments.All(line => Math.Abs(line.Start.X - line.End.X) < Same && Math.Abs(line.Start.Y - line.End.Y) < Same)).Select(edge => edge.Name)];
        return four.Count == 4 ? four : [];
    }

    // The two edges have a common end.
    public bool Touches(string edge, IReadOnlyList<string> chosen)
    {
        var ends = _edges.Where(one => Key(one.Name) == Key(edge)).SelectMany(one => one.Ends).ToList();
        return _edges.Any(other => Has(chosen, other.Name) && other.Ends.Any(end => ends.Any(one => Near(one, end))));
    }

    private static string Name(EdgeEntry edge) => FitChecks.Names([edge.First, edge.Second]);

    // The points that only one segment has. A closed line has none.
    private static List<Vertex> Ends(EdgeEntry edge)
    {
        var points = edge.Segments.SelectMany(line => new[] { line.Start, line.End }).Select(point => (point.X, point.Y, point.Z)).ToList();
        return [.. points.Where(point => points.Count(other => Near(other, point)) == 1)];
    }

    private static double Square(double value) => value * value;

    private static bool Near(Vertex a, Vertex b) => Math.Abs(a.X - b.X) < Same && Math.Abs(a.Y - b.Y) < Same && Math.Abs(a.Z - b.Z) < Same;

    // The way along the ray to the place of the edge that is the nearest to it.
    private static double Depth(Ray ray, EdgeEntry edge)
    {
        var (o, d) = (ray.Origin, ray.Direction);
        var depth = 0.0;
        var best = double.MaxValue;
        foreach (var line in edge.Segments)
        {
            // 32 places of the line are near enough for a tolerance of 4 % of the depth.
            for (var i = 0; i <= 32; i++)
            {
                var t = i / 32.0;
                var way = (X: line.Start.X + (t * (line.End.X - line.Start.X)) - o.X, Y: line.Start.Y + (t * (line.End.Y - line.Start.Y)) - o.Y, Z: line.Start.Z + (t * (line.End.Z - line.Start.Z)) - o.Z);
                var along = (way.X * d.X) + (way.Y * d.Y) + (way.Z * d.Z);
                var off = (way.X * way.X) + (way.Y * way.Y) + (way.Z * way.Z) - (along * along);
                if (off < best)
                    (best, depth) = (off, along);
            }
        }

        return depth;
    }

    private static double Away(FaceSegment line, Vertex point)
    {
        var (x, y, z) = (line.End.X - line.Start.X, line.End.Y - line.Start.Y, line.End.Z - line.Start.Z);
        var (a, b, c) = (point.X - line.Start.X, point.Y - line.Start.Y, point.Z - line.Start.Z);
        var t = Math.Clamp(((a * x) + (b * y) + (c * z)) / ((x * x) + (y * y) + (z * z)), 0, 1);
        return Math.Sqrt(Square(a - (t * x)) + Square(b - (t * y)) + Square(c - (t * z)));
    }
}
