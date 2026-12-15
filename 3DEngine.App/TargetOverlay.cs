using System.Numerics;
using Engine.Contracts.Sketch;
using Engine.Core.Queries;
using ThreeDEngine.Core.Models;

namespace ThreeDEngine.Desktop;

// ADR-0243 item 2 (phase R39, TASK-0556): one target of a proposal as the window holds it: a body, and a face and an edge of it,
// with the references of GetFaces.
internal sealed record ProposalTarget(Guid BodyId, DatumReference? Face, (DatumReference First, DatumReference Second)? Edge);

// ADR-0243 item 2: the faces of each target body, kept with the geometry key of the body, so a frame asks GetFaces once for each new
// key (finding V109), as BodyActions keeps the faces of the selected body. A body with no key (no mesh in the scene) asks nothing.
// The cache holds at most 64 entries and starts again when it is full.
internal sealed class TargetFaces(Func<Guid, Guid?> keyOf, Func<Guid, FacesInfo?> query)
{
    public const int MostKept = 64;

    private readonly Dictionary<(Guid Body, Guid Key), FacesInfo?> _kept = [];

    public FacesInfo? Of(Guid body)
    {
        if (keyOf(body) is not { } key)
            return null;
        if (_kept.TryGetValue((body, key), out var kept))
            return kept;
        if (_kept.Count >= MostKept)
            _kept.Clear();
        return _kept[(body, key)] = query(body);
    }
}

// ADR-0243 item 2: the targets of the shown proposal in pixels of the window. Body holds the edges of each body target, Face the
// outline of each face target, Fills the corners of each face that the window fills, and Edge the segments of each edge target.
internal sealed record TargetLines(
    IReadOnlyList<(Vector2 A, Vector2 B)> Body,
    IReadOnlyList<(Vector2 A, Vector2 B)> Face,
    IReadOnlyList<IReadOnlyList<Vector2>> Fills,
    IReadOnlyList<(Vector2 A, Vector2 B)> Edge)
{
    public static readonly TargetLines None = new([], [], [], []);

    public bool IsEmpty => Body.Count == 0 && Face.Count == 0 && Fills.Count == 0 && Edge.Count == 0;
}

// ADR-0243 item 2 (the owner, 2026-12-15, "Amber outlines"): the window draws each target as it draws a selection, in the amber of
// a proposal, and the camera does not move. A body target shows each edge of the body, or the edges of its box when GetFaces gives
// no edge (a mesh body); a face target shows its outline, and a fill when the face is flat, has one part and no hole, and each
// corner is in the window; an edge target shows its segments. A target that the body no longer has shows nothing. The overlay is
// presentation (ADR-0007): it reads the entries of GetFaces and sends nothing.
internal static class TargetOverlay
{
    public static TargetLines Of(
        IReadOnlyList<ProposalTarget> targets,
        Func<Guid, FacesInfo?> faces,
        Func<Guid, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)?> box,
        Camera camera,
        double width,
        double height)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(box);
        ArgumentNullException.ThrowIfNull(camera);
        if (targets.Count == 0)
            return TargetLines.None;
        var (body, face, fills, edge) = (new List<(Vector2 A, Vector2 B)>(), new List<(Vector2 A, Vector2 B)>(), new List<IReadOnlyList<Vector2>>(), new List<(Vector2 A, Vector2 B)>());
        foreach (var target in targets)
        {
            var info = faces(target.BodyId);
            if (target.Face is null && target.Edge is null)
            {
                if (info is { Edges.Count: > 0 })
                {
                    foreach (var entry in info.Edges)
                        body.AddRange(FaceOverlay.Of(entry.Segments, camera, width, height));
                }
                else if (box(target.BodyId) is { } extent)
                {
                    body.AddRange(FaceOverlay.Of(BoxEdges(extent.Min, extent.Max), camera, width, height));
                }

                continue;
            }

            if (target.Face is { } reference && info?.Faces.FirstOrDefault(entry => entry.Reference == reference) is { } found)
            {
                face.AddRange(FaceOverlay.Of(found.Outline, camera, width, height));
                if (Fill(found, camera, width, height) is { } corners)
                    fills.Add(corners);
            }

            if (target.Edge is { } pair && info?.Edges.FirstOrDefault(entry => (entry.First, entry.Second) == pair || (entry.Second, entry.First) == pair) is { } along)
                edge.AddRange(FaceOverlay.Of(along.Segments, camera, width, height));
        }

        return new TargetLines(body, face, fills, edge);
    }

    // The corners of the fill of a face in pixels, or null: a fill needs a flat face of one part and no hole whose outline is one
    // closed loop, with each corner in front of the eye and in the window. The projection of such a face is a simple polygon.
    public static IReadOnlyList<Vector2>? Fill(FaceEntry face, Camera camera, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(face);
        ArgumentNullException.ThrowIfNull(camera);
        if (face.Normal is null || face.Parts != 1 || face.Holes != 0 || Loop(face.Outline) is not { Count: >= 3 } loop)
            return null;
        var corners = new List<Vector2>(loop.Count);
        for (var i = 0; i < loop.Count; i++)
        {
            var (a, b) = (loop[i], loop[(i + 1) % loop.Count]);
            if (SketchOverlay.Segment(camera, width, height, (a.X, a.Y, a.Z), (b.X, b.Y, b.Z)) is not { } line
                || line.A.X < 0 || line.A.Y < 0 || line.A.X > width || line.A.Y > height)
                return null;
            corners.Add(line.A);
        }

        return corners;
    }

    // The corners of an outline in their order around one closed loop, or null when the segments do not make one loop. The
    // segments of a B-Rep share their vertices, so the ends of two neighbour segments are equal.
    public static IReadOnlyList<DatumPoint>? Loop(IReadOnlyList<FaceSegment> outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        if (outline.Count < 3)
            return null;
        var left = outline.ToList();
        var first = left[0];
        left.RemoveAt(0);
        var loop = new List<DatumPoint> { first.Start };
        var at = first.End;
        while (left.Count > 0)
        {
            var index = left.FindIndex(segment => segment.Start == at || segment.End == at);
            if (index < 0)
                return null;
            var next = left[index];
            left.RemoveAt(index);
            loop.Add(at);
            at = next.Start == at ? next.End : next.Start;
        }

        return at == first.Start ? loop : null;
    }

    // The twelve edges of a box.
    public static IReadOnlyList<FaceSegment> BoxEdges((double X, double Y, double Z) min, (double X, double Y, double Z) max)
    {
        DatumPoint Corner(int i) => new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
        var edges = new List<FaceSegment>(12);
        for (var i = 0; i < 8; i++)
        {
            foreach (var bit in new[] { 1, 2, 4 })
            {
                if ((i & bit) == 0)
                    edges.Add(new FaceSegment(Corner(i), Corner(i | bit)));
            }
        }

        return edges;
    }
}
