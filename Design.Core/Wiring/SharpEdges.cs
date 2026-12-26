using Design.Core.Features;
using Design.Core.Queries;
using Design.Values;
using Design.Kernel;

namespace Design.Core.Wiring;

// The edges that can cut the jacket of a wire (ADR-0834 item 6): an outer edge where the face turns by more than 45 degrees. A chamfer of 45 degrees and the small faces of a round edge are not sharp. The tip of a cone is a sharp point.
internal static class SharpEdges
{
    private const double CosineOfSharp = 0.7;
    private const double OnLine = 1e-7;

    // A tip is this first part of its edge, because a piece has two different points.
    private static readonly Rational TipPart = Rational.FromDouble(1.0 / 1024);

    // Above this count of edges near the wire, the answer is the careful one.
    private const int MostEdges = 3000;

    private readonly record struct V(double X, double Y, double Z)
    {
        public static V operator -(V a, V b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V operator *(V a, double by) => new(a.X * by, a.Y * by, a.Z * by);
        public double Dot(V b) => (X * b.X) + (Y * b.Y) + (Z * b.Z);
        public V Cross(V b) => new((Y * b.Z) - (Z * b.Y), (Z * b.X) - (X * b.Z), (X * b.Y) - (Y * b.X));
        public double Size => Math.Sqrt(Dot(this));
    }

    private readonly record struct Edge(int Face, V Normal, V From, V Way, double Length, Vector3R Start, Vector3R End);

    public static bool AreNear(KernelSolid solid, IReadOnlyList<NearestPoints.Piece> line, double reach, CancellationToken ct)
    {
        var lines = line.Select(Box).ToList();
        List<Edge> edges = [];
        for (var i = 0; i < solid.Polygons.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var polygon = solid.Polygons[i];
            var face = Box(new(polygon.Vertices));
            if (!lines.Exists(box => Gap(box, face) <= reach))
                continue;
            var normal = Of(polygon.Plane.Normal);
            normal *= 1 / normal.Size;
            for (var k = 0; k < polygon.Vertices.Count; k++)
            {
                var (start, end) = (polygon.Vertices[k], polygon.Vertices[(k + 1) % polygon.Vertices.Count]);
                var way = Of(end - start);
                edges.Add(new(i, normal, Of(start), way * (1 / way.Size), way.Size, start, end));
            }
        }

        if (edges.Count > MostEdges)
            return true;
        List<NearestPoints.Piece> sharp = [];
        foreach (var edge in edges)
        {
            ct.ThrowIfCancellationRequested();
            if (edges.Exists(other => IsSharp(edge, other)))
                sharp.Add(new([edge.Start, edge.End]));
            else if (edges.Exists(other => IsTip(edge, other)))
                sharp.Add(new([edge.Start, edge.Start + ((edge.End - edge.Start) * TipPart)]));
        }

        return sharp.Count > 0 && NearestPoints.Nearest(line, sharp, ct) is { } pair && Math.Sqrt(pair.Squared.ToDouble()) < reach - FitTable.OnLimit;
    }

    // Two faces that share a piece of an edge. Each one has its material on the left of its edge, so the two directions are opposite, and the turn of the normals says if the edge is an outer one.
    private static bool IsSharp(Edge a, Edge b)
    {
        if (a.Face == b.Face || a.Normal.Dot(b.Normal) >= CosineOfSharp || a.Way.Dot(b.Way) > 0 || a.Normal.Cross(b.Normal).Dot(a.Way) < -OnLine)
            return false;
        var from = b.From - a.From;
        var to = from - (b.Way * -b.Length);
        if (from.Cross(a.Way).Size > OnLine || to.Cross(a.Way).Size > OnLine)
            return false;
        return Math.Min(a.Length, from.Dot(a.Way)) - Math.Max(0, to.Dot(a.Way)) > OnLine;
    }

    // Two faces that share a corner only, and each one goes away behind the plane of the other one.
    private static bool IsTip(Edge a, Edge b)
        => a.Face != b.Face && a.From == b.From && a.Normal.Dot(b.Normal) < CosineOfSharp && a.Way.Dot(b.Normal) < -OnLine && b.Way.Dot(a.Normal) < -OnLine;

    private static V Of(Vector3R point)
    {
        var (x, y, z) = point.ToDoubles();
        return new(x, y, z);
    }

    private static (V Low, V High) Box(NearestPoints.Piece piece) => (Of(piece.Low), Of(piece.High));

    private static double Gap((V Low, V High) a, (V Low, V High) b)
        => new V(Axis(a.Low.X, a.High.X, b.Low.X, b.High.X), Axis(a.Low.Y, a.High.Y, b.Low.Y, b.High.Y), Axis(a.Low.Z, a.High.Z, b.Low.Z, b.High.Z)).Size;

    private static double Axis(double lowA, double highA, double lowB, double highB) => Math.Max(0, Math.Max(lowA - highB, lowB - highA));
}
