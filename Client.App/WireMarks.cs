using System.Numerics;
using Client.Core.Models;
using Design.Contracts.Sketch;
using Design.Core.Queries;

namespace Client.App;

using Place = (double X, double Y, double Z);

// Row S5.15 (TASK-1690, sheet electronique.md 5): the picture of a drawn wire and the holes that a finger can take. The lines are presentation (ADR-0007).
internal static class WireMarks
{
    private const int Steps = 8;
    private const double OnAxis = 0.01;

    // A point of the path in pixels. Index is its place in the path.
    internal readonly record struct Mark(int Index, Vector2 At, bool Clamp, bool Fault);

    // The line of the wire with its round bends. With no bends the line is straight from point to point.
    public static IReadOnlyList<(Vector2 A, Vector2 B)> Line(Camera camera, double width, double height, IReadOnlyList<Place> points, IReadOnlyList<WireBendInfo> bends)
    {
        var line = new List<Place>();
        for (var i = 0; i < points.Count; i++)
        {
            if (bends.FirstOrDefault(bend => bend.PointIndex == i) is not { ArcLength: > 0 } bend || i == 0 || i == points.Count - 1)
            {
                line.Add(points[i]);
                continue;
            }

            var (u, v, turn) = (Unit(Less(points[i], points[i - 1])), Unit(Less(points[i + 1], points[i])), bend.TurnDegrees * Math.PI / 180);
            var (start, radius) = (More(points[i], u, -bend.ArcStart), bend.ArcLength / turn);
            var side = Unit(More(v, u, -Math.Cos(turn)));
            for (var step = 0; step <= Steps; step++)
            {
                var angle = turn * step / Steps;
                line.Add(More(More(start, u, radius * Math.Sin(angle)), side, radius * (1 - Math.Cos(angle))));
            }
        }

        return [.. line.Zip(line.Skip(1), (a, b) => SketchOverlay.Segment(camera, width, height, a, b)).OfType<(Vector2, Vector2)>()];
    }

    public static Vector2? Pixel(Camera camera, double width, double height, Place point) => SketchOverlay.Segment(camera, width, height, point, point)?.A;

    // The holes that go through a part: the middle of the ring on a flat side that the person sees, and the middle of the ring behind it.
    // shortcut: a ring with no equal ring on a parallel side, as a countersink, is not a hole here; read the round faces when a person needs one.
    public static IEnumerable<(Place Front, Place Back, double Radius)> Holes(FacesInfo faces, Camera camera)
    {
        var rings = faces.Faces.Where(face => face.Normal is not null)
            .SelectMany(face => Rings(face).OrderByDescending(ring => ring.Radius).Skip(1).Select(ring => (Face: face, ring.Middle, ring.Radius))).ToList();
        foreach (var (face, front, radius) in rings.Where(ring => FaceOverlay.Seen(ring.Face, camera)))
        {
            var way = Of(face.Normal!);
            var back = rings.Where(ring => Dot(Of(ring.Face.Normal!), way) < -0.999).Select(ring => (ring.Middle, Depth: -Dot(Less(ring.Middle, front), way)))
                .Where(end => end.Depth > 0 && Length(More(Less(end.Middle, front), way, end.Depth)) < OnAxis).OrderBy(end => end.Depth).FirstOrDefault();
            if (back.Depth > 0)
                yield return (front, back.Middle, radius);
        }
    }

    public static Place Of(DatumPoint point) => (point.X, point.Y, point.Z);

    private static Place Of(DatumAxis way) => (way.X, way.Y, way.Z);

    public static Place Less(Place a, Place b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Place More(Place a, Place way, double by) => (a.X + (way.X * by), a.Y + (way.Y * by), a.Z + (way.Z * by));

    public static double Dot(Place a, Place b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    public static double Length(Place a) => Math.Sqrt(Dot(a, a));

    public static Place Unit(Place a) => More((0, 0, 0), a, 1 / Length(a));

    // The closed lines of the outline of a side, with the middle and half of the size of each one.
    private static IEnumerable<(Place Middle, double Radius)> Rings(FaceEntry face)
    {
        var rest = face.Outline.ToList();
        while (rest.Count > 0)
        {
            var (start, end) = (rest[0].Start, rest[0].End);
            var ring = new List<Place> { Of(end) };
            rest.RemoveAt(0);
            while (end != start && rest.FindIndex(part => part.Start == end || part.End == end) is >= 0 and var next)
            {
                end = rest[next].Start == end ? rest[next].End : rest[next].Start;
                ring.Add(Of(end));
                rest.RemoveAt(next);
            }

            if (end != start)
                continue;
            Place low = (ring.Min(at => at.X), ring.Min(at => at.Y), ring.Min(at => at.Z)), high = (ring.Max(at => at.X), ring.Max(at => at.Y), ring.Max(at => at.Z));
            var middle = More(low, Less(high, low), 0.5);
            yield return (middle, ring.Max(at => Length(Less(at, middle))));
        }
    }
}
