using System.Numerics;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Queries;
using Client.Core.Measuring;
using Client.Core.Models;

namespace Client.App;

// ADR-0075 item 3 (phase R12a, TASK-0236): the mark of the selected face, its outline in pixels of the window, and its
// line in the panel. The overlay is presentation (ADR-0007): it reads the entry of GetFaces and sends nothing.
internal static class FaceOverlay
{
    // The eye is on the outside of the face. A curved face has no one side.
    public static bool Seen(FaceEntry face, Camera camera)
    {
        ArgumentNullException.ThrowIfNull(face);
        ArgumentNullException.ThrowIfNull(camera);
        if (face.Normal is not { } normal)
            return true;
        var (eye, forward) = (camera.Eye(), camera.Axes().Forward);
        var way = !camera.NoPerspective ? (X: eye.X - face.Point.X, Y: eye.Y - face.Point.Y, Z: eye.Z - face.Point.Z) : (X: -forward.X, Y: -forward.Y, Z: -forward.Z);
        return (normal.X * way.X) + (normal.Y * way.Y) + (normal.Z * way.Z) > 0;
    }

    // Each edge of the outline that is in front of the eye, clipped to the window, in pixels. Finding V107 of the codebase
    // review of 2026-11-06 (d) (TASK-0243): the offset of a drag of the gizmo moves the outline with the body, as the
    // renderer moves the mesh; it is zero with no drag.
    public static IReadOnlyList<(Vector2 A, Vector2 B)> Of(IReadOnlyList<FaceSegment> outline, Camera camera, double width, double height,
        (double X, double Y, double Z) offset = default, BodyPlacement? preview = null)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(camera);
        var (dx, dy, dz) = offset;
        (double, double, double) Point(DatumPoint p)
        {
            var (x, y, z) = preview is { } change ? Placements.Apply(change, p.X, p.Y, p.Z) : (p.X, p.Y, p.Z);
            return (x + dx, y + dy, z + dz);
        }
        var lines = new List<(Vector2 A, Vector2 B)>();
        foreach (var segment in outline)
        {
            if (SketchOverlay.Segment(camera, width, height, Point(segment.Start), Point(segment.End)) is { } line)
                lines.Add(line);
        }

        return lines;
    }

    // ADR-0077 item 3 (phase R12b, TASK-0245): the edge whose segments on the screen pass nearest the point, at most
    // within pixels away, or null.
    public static EdgeEntry? Nearest(IReadOnlyList<EdgeEntry> edges, Camera camera, double width, double height, double x, double y,
        double within = 12, (double X, double Y, double Z) offset = default)
    {
        ArgumentNullException.ThrowIfNull(edges);
        EdgeEntry? nearest = null;
        var best = within * within;
        var point = new Vector2((float)x, (float)y);
        foreach (var edge in edges)
        {
            foreach (var (a, b) in Of(edge.Segments, camera, width, height, offset))
            {
                var d = DistanceSquared(point, a, b);
                if (d <= best)
                    (best, nearest) = (d, edge);
            }
        }

        return nearest;
    }

    private static double DistanceSquared(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var length = Vector2.Dot(ab, ab);
        var t = length == 0 ? 0 : Math.Clamp(Vector2.Dot(p - a, ab) / length, 0, 1);
        var nearest = a + (ab * t);
        return Vector2.DistanceSquared(p, nearest);
    }

    // ADR-0077 item 4: the line of the edge in the details of the part: its length.
    public static string EdgeText(EdgeEntry edge, string unit)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(unit);
        return WindowTexts.Say("edge.length", WindowTexts.Number(Dimensions.Format(edge.Length)), unit);
    }

    // The line of the face in the details of the part: its area.
    public static string Text(FaceEntry face, string unit)
    {
        ArgumentNullException.ThrowIfNull(face);
        ArgumentNullException.ThrowIfNull(unit);
        return WindowTexts.Say("face.area", WindowTexts.Number(Dimensions.Format(face.Area)), unit);
    }
}
