using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;
using Design.Mechanics;

namespace Design.Core.FreeForm;

/// <summary>What one step after the free base cuts and adds. The frame is the one of the first body.</summary>
/// <param name="Axes">The outward direction of each place where the cut opens on the base.</param>
/// <param name="Wall">The smallest distance from the cut to a plane of the base on which it does not open, 0 when there is none.</param>
internal sealed record UnfreedZone(Guid Step, string Name, KernelSolid? Removed, KernelSolid? Added, KernelSolid? Kept, double Thickness,
    IReadOnlyList<Vector3R> Axes, double Wall);

/// <summary>
/// The exact parts of a body with a free base (ADR-0879): the final body is ((skin + kept matter) - voids) + added matter. The voids go
/// last, so a pull never changes a face of a zone. The voids already continue out through each opening, past the skin.
/// </summary>
internal sealed record MixedShape(FreeSkin Skin, KernelSolid Base, KernelSolid Reference, KernelSolid? Voids, KernelSolid? Added,
    KernelSolid? Kept, IReadOnlyList<UnfreedZone> Zones)
{
    /// <summary>The free base under a body, when the first operand of each step leads to one.</summary>
    public static (FreedBase Free, Guid Handle, IReadOnlyList<ShapeStep> Steps)? Root(FeatureGraph graph, Guid end)
    {
        var steps = new List<ShapeStep>();
        for (var at = end; ;)
        {
            if (graph.Creator(at) is FreedBase free)
            {
                steps.Reverse();
                return (free, at, steps);
            }

            if (graph.Step(at) is not { Operands.Count: > 0 } step)
                return null;
            steps.Add(step);
            at = step.Operands[0];
        }
    }

    /// <summary>The parts of a body whose base is free, or the reason why a step cannot stand on it.</summary>
    public static (MixedShape? Shape, string? Fault) Of(KernelWalk walk, Guid end, CancellationToken ct,
        (Guid Step, double Thickness)? tried = null)
    {
        if (Root(walk.Graph, end) is not { } root)
            return (null, "the body does not start from a free base");
        var (skin, skinFault) = root.Free.Skin(ct);
        if (skin is null)
            return (null, skinFault!.Message);
        var (start, reason) = ShapeStepList.Of(root.Free.Base)!.Solid(walk, root.Handle);
        if (start is null)
            return (null, reason);

        var before = start;
        var keep = tried is { } one ? root.Free.Form.Kept.SetItem(one.Step, one.Thickness) : root.Free.Form.Kept;
        KernelSolid? voids = null, added = null, kept = null;
        var zones = new List<UnfreedZone>();
        var side = new List<KernelSolid>();
        foreach (var step in root.Steps)
        {
            var name = step.Command.Name;
            var (tool, fault) = step is IZoneStep works ? works.ToolOn(walk, before) : (null, "it cannot work on a free form");
            if (tool is null)
                return (null, $"the step {name}: {fault}");
            if (KernelProjection.Boolean(walk.Document, step.Command, before, tool) is not { } after)
                return (null, $"the step {name} leaves no matter");
            var (removed, more) = (PlanarBoolean.Subtract(before, after), PlanarBoolean.Subtract(after, before));
            if (more is not null && !Inside(start, more))
                return (null, $"the step {name} adds matter that touches or leaves the free base; matter can only be added inside it");
            if (removed is not null)
            {
                voids = Join(voids, removed);
                added = added is null ? null : PlanarBoolean.Subtract(added, removed);
            }

            if (more is not null)
                added = Join(added, more);
            var (axes, outward, open) = Mouths(start, removed, skin);
            if (open is not null)
                return (null, $"the step {name} {open}");
            side.AddRange(outward);

            var thickness = keep.GetValueOrDefault(step.Command.CommandId);
            KernelSolid? wall = null;
            if (thickness > 0)
            {
                if (removed is null || !Convex(tool))
                    return (null, $"matter can be kept only around a convex cut, and the step {name} is not one");
                wall = Around(start, tool, thickness);
                kept = Join(kept, wall);
            }

            zones.Add(new UnfreedZone(step.Command.CommandId, name, removed, more, wall, thickness, axes, Wall(start, removed)));
            before = after;
        }

        if (keep.Keys.FirstOrDefault(id => zones.All(zone => zone.Step != id)) is var lost && lost != Guid.Empty)
            return (null, $"the step '{lost}', around which matter is kept, does not work on this body");
        foreach (var piece in side)
            voids = Join(voids, piece);
        foreach (var plane in voids is null ? [] : Caps(start))
        {
            if (voids!.Polygons.Any(polygon => polygon.Plane.Normal.Cross(plane.Normal) is { IsZero: false } && !polygon.Plane.Normal.Dot(plane.Normal).IsZero
                && polygon.Vertices.Count(vertex => On(plane, vertex)) >= 2))
                return (null, "a cut is not straight where it opens on the free base; only a straight opening can follow the skin");
            foreach (var mouth in voids.Polygons.Where(polygon => polygon.Plane.Canonical() == plane).ToList())
                voids = Join(voids, Prism(mouth, plane.Normal * Reach(plane.Normal, plane.Offset, skin)));
        }

        return (new MixedShape(skin, start, before, voids, added, kept, zones), null);
    }

    /// <summary>The meshes of the parts, joined. The caller gives the scratch keys back.</summary>
    /// <returns>The source number of each part, or the reason why the backend cannot do it.</returns>
    public (MixedSources? Sources, string? Fault) Build(IGeometryBackend backend, Guid key)
    {
        if (backend.TryGet<ISolidMeshOps>() is not { } solids || backend.TryGet<IBooleanOps>() is not { } boolean
            || backend.TryGet<IProvenanceOps>() is not { } trace)
            return (null, "the active backend does not implement ISolidMeshOps, IBooleanOps and IProvenanceOps");
        var scratch = new List<BodyHandle>();
        BodyHandle Next()
        {
            var next = new BodyHandle(GeometryKeys.Derive(key, new Guid(scratch.Count + 1, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1])));
            scratch.Add(next);
            return next;
        }

        (BodyHandle Handle, uint Source) Part(double[] points, int[] triangles)
        {
            var (raw, marked) = (Next(), Next());
            solids.CreateSolid(raw, points, triangles);
            trace.MarkSource(marked, raw);
            return (marked, trace.Trace(marked).Sources[0]);
        }

        try
        {
            var free = Part([.. Skin.Points.SelectMany(point => new[] { point.X, point.Y, point.Z })], [.. Skin.Triangles]);
            var (body, sources) = (free.Handle, new MixedSources(free.Source, null, null, null));
            var parts = new[] { Kept, Voids, Added };
            var last = Array.FindLastIndex(parts, part => part is not null);
            for (var i = 0; i < parts.Length; i++)
            {
                if (parts[i] is not { } solid)
                    continue;
                var (points, triangles) = ExactMesh.Of(solid);
                var part = Part(points, triangles);
                var result = i == last ? new BodyHandle(key) : Next();
                if (i == 1)
                    boolean.Subtract(result, body, part.Handle);
                else
                    boolean.Union(result, body, part.Handle);
                sources = i switch { 0 => sources with { Kept = part.Source }, 1 => sources with { Voids = part.Source }, _ => sources with { Added = part.Source } };
                body = result;
            }

            // A step that changes nothing leaves only the skin.
            if (last < 0)
                trace.MarkSource(new BodyHandle(key), body);
            return (last < 0 ? sources with { Free = trace.Trace(new BodyHandle(key)).Sources[0] } : sources, null);
        }
        finally
        {
            foreach (var handle in scratch)
                backend.Release(handle);
        }
    }

    /// <summary>How far the kept matter of a zone stands out of the skin: the shortest side of the box of each piece, and the largest of
    /// them. 0 when nothing stands out, NaN when the backend cannot tell.</summary>
    public double Ledge(IGeometryBackend backend, Guid key, KernelSolid kept)
    {
        if (backend.TryGet<ISolidMeshOps>() is not { } solids || backend.TryGet<IBooleanOps>() is not { } boolean || backend.TryGet<IProvenanceOps>() is not { } trace)
            return double.NaN;
        if ((Voids is null ? kept : PlanarBoolean.Subtract(kept, Voids)) is not { } wall)
            return 0;
        var handles = Enumerable.Range(1, 3).Select(i => new BodyHandle(GeometryKeys.Derive(key, new Guid(i, 0, 0, [0, 0, 0, 0, 0, 0, 0, 2])))).ToList();
        try
        {
            // A backend refuses an empty result, so a small body far from all the others makes sure that the result has matter.
            var (points, triangles) = ExactMesh.Of(wall);
            var far = 10 + Math.Max(Skin.Points.Max(point => point.X), points.Where((_, i) => i % 3 == 0).Max());
            var first = points.Length / 3;
            solids.CreateSolid(handles[0], [.. Skin.Points.SelectMany(point => new[] { point.X, point.Y, point.Z })], [.. Skin.Triangles]);
            solids.CreateSolid(handles[1], [.. points, far, 0, 0, far + 1, 0, 0, far, 1, 0, far, 0, 1],
                [.. triangles, first, first + 2, first + 1, first, first + 1, first + 3, first, first + 3, first + 2, first + 1, first + 2, first + 3]);
            boolean.Subtract(handles[2], handles[1], handles[0]);
            return MeshPiece.All(trace.Trace(handles[2]).Mesh).Where(piece => piece.Low.X < far - 5)
                .Select(piece => piece.High - piece.Low).Select(size => Math.Min(size.X, Math.Min(size.Y, size.Z))).DefaultIfEmpty(0).Max();
        }
        finally
        {
            foreach (var handle in handles)
                backend.Release(handle);
        }
    }

    private static KernelSolid Join(KernelSolid? first, KernelSolid second) => first is null ? second : PlanarBoolean.Union(first, second)!;

    private static Rational Over(PlaneR plane, Vector3R point) => plane.Normal.Dot(point) - plane.Offset;

    private static bool On(PlaneR plane, Vector3R point) => Over(plane, point).IsZero;

    /// <summary>The plane of each face of the convex base, one time.</summary>
    internal static List<PlaneR> Planes(KernelSolid solid) => [.. solid.Polygons.Select(polygon => polygon.Plane.Canonical()).Distinct()];

    private static bool Inside(KernelSolid start, KernelSolid added) =>
        Planes(start).All(plane => added.Polygons.All(polygon => polygon.Vertices.All(vertex => Over(plane, vertex).Sign < 0)));

    private static bool Convex(KernelSolid solid)
    {
        var points = solid.Polygons.SelectMany(polygon => polygon.Vertices).Distinct().ToList();
        return Planes(solid).All(plane => points.All(point => Over(plane, point).Sign <= 0));
    }

    /// <summary>The planes that are square to all the others, or turned against them: each face of a box and the two ends of a cylinder.
    /// The order is x, y, z, and the low one first.</summary>
    internal static List<PlaneR> Caps(KernelSolid start)
    {
        var planes = Planes(start);
        static (int Axis, int Sign) Place(Vector3R normal)
        {
            var (x, y, z) = normal.ToDoubles();
            var axis = Math.Abs(x) >= Math.Abs(y) && Math.Abs(x) >= Math.Abs(z) ? 0 : Math.Abs(y) >= Math.Abs(z) ? 1 : 2;
            return (axis, Math.Sign(axis == 0 ? x : axis == 1 ? y : z));
        }

        return [.. planes.Where(plane => planes.All(other => other.Normal.Dot(plane.Normal).IsZero || other.Normal.Cross(plane.Normal).IsZero))
            .OrderBy(plane => Place(plane.Normal))];
    }

    /// <summary>The factor of a direction that takes a point at this offset 1 mm past the whole skin.</summary>
    private static Rational Reach(Vector3R direction, Rational offset, FreeSkin skin)
    {
        var (x, y, z) = direction.ToDoubles();
        var way = new Vector3D(x, y, z);
        var past = Math.Max(0, skin.Points.Max(point => point.Dot(way)) - offset.ToDouble());
        return Rational.FromDouble((past / way.Dot(way)) + (1 / way.Length()));
    }

    /// <summary>The prism from a polygon along a vector that goes out of its front.</summary>
    private static KernelSolid Prism(KernelPolygon mouth, Vector3R along)
    {
        var low = mouth.Vertices.ToList();
        var high = low.Select(point => point + along).ToList();
        var faces = new List<(string, Guid?, IReadOnlyList<Vector3R>)> { ("mouth", null, [.. low.AsEnumerable().Reverse()]), ("end", null, high) };
        for (var i = 0; i < low.Count; i++)
        {
            var next = (i + 1) % low.Count;
            faces.Add(("wall", null, [low[i], low[next], high[next], high[i]]));
        }

        return KernelSolid.Closed(mouth.Tag.Feature, faces);
    }

    /// <summary>Where a cut opens on the base. An opening on a cap goes on along the normal, and all of them together, after the last step. An
    /// opening on the round side goes on along the axis of the cut, here.</summary>
    private static (List<Vector3R> Axes, List<KernelSolid> Outward, string? Fault) Mouths(KernelSolid start, KernelSolid? removed, FreeSkin skin)
    {
        if (removed is null)
            return ([], [], null);
        var (planes, caps) = (Planes(start).ToHashSet(), Caps(start));
        var axes = caps.Where(cap => removed.Polygons.Any(polygon => polygon.Plane.Canonical() == cap)).Select(cap => cap.Normal).ToList();
        var round = removed.Polygons.Where(polygon => polygon.Plane.Canonical() is var plane && planes.Contains(plane) && !caps.Contains(plane)).ToList();
        if (round.Count == 0)
            return (axes, [], null);
        if (axes.Count > 0)
            return ([], [], "opens on the round side and on an end of the free base, and only one of the two can follow the skin");
        var hit = round.Select(polygon => polygon.Plane).Distinct().ToList();
        var walls = removed.Polygons.Where(polygon => !planes.Contains(polygon.Plane.Canonical())
            && hit.Any(plane => polygon.Vertices.Count(vertex => On(plane, vertex)) >= 2)).Select(polygon => polygon.Plane.Normal).ToList();
        var axis = walls.Select(wall => wall.Cross(walls[0])).FirstOrDefault(cross => !cross.IsZero, walls.Count == 0 ? new Vector3R(0, 0, 0) : walls[0].Cross(walls[0]));
        if (axis.IsZero || walls.Any(wall => !wall.Dot(axis).IsZero) || hit.Any(plane => plane.Normal.Dot(axis).IsZero))
            return ([], [], "is not straight where it opens on the round side of the free base");
        var outward = new List<KernelSolid>();
        foreach (var way in new[] { axis, -axis })
        {
            var mouths = round.Where(polygon => polygon.Plane.Normal.Dot(way).Sign > 0).ToList();
            if (mouths.Count == 0)
                continue;
            axes.Add(way);
            outward.AddRange(mouths.Select(mouth => Prism(mouth, way * Reach(way, mouth.Vertices.Min(vertex => vertex.Dot(way)), skin))));
        }

        return (axes, outward, null);
    }

    /// <summary>The base inside each plane of the cut moved out by the thickness. For a box it is the larger box. At a slanted corner the matter is
    /// thicker than asked, never thinner.</summary>
    private static KernelSolid Around(KernelSolid start, KernelSolid tool, double thickness)
    {
        var kept = start;
        foreach (var polygon in tool.Polygons.DistinctBy(polygon => polygon.Plane.Canonical()))
        {
            var normal = polygon.Plane.Normal;
            var point = polygon.Vertices[0] + (normal * Rational.FromDouble(thickness / new Vector3D(normal.X.ToDouble(), normal.Y.ToDouble(), normal.Z.ToDouble()).Length()));
            kept = PlanarBoolean.Cut(kept, point, normal, polygon.Tag)!;
        }

        return kept;
    }

    /// <summary>The smallest distance from a cut to a plane of the base on which it does not open.</summary>
    internal static double Wall(KernelSolid start, KernelSolid? removed) => removed is null ? 0 : Planes(start)
        .Select(plane => (plane, Gap: removed.Polygons.SelectMany(polygon => polygon.Vertices).Max(vertex => Over(plane, vertex))))
        .Where(found => found.Gap.Sign < 0)
        .Select(found => -found.Gap.ToDouble() / Math.Sqrt(found.plane.Normal.Dot(found.plane.Normal).ToDouble())).DefaultIfEmpty(0).Min();
}

/// <summary>The number that the triangles of each part have in the joined mesh.</summary>
internal sealed record MixedSources(uint Free, uint? Kept, uint? Voids, uint? Added);

/// <summary>The closed mesh of an exact solid. Each edge is split at each vertex on it, so two neighbours always share whole edges.</summary>
internal static class ExactMesh
{
    public static (double[] Points, int[] Triangles) Of(KernelSolid solid)
    {
        var (vertices, rings) = Brep.Rings(solid);
        var points = vertices.ToList();
        var triangles = new List<int>();
        foreach (var ring in rings)
        {
            if (ring.Count == 3)
            {
                triangles.AddRange(ring);
                continue;
            }

            // The fan starts in the middle, so three corners on one line never give a triangle without area.
            var middle = ring.Select(i => vertices[i]).Aggregate((sum, point) => sum + point) * (Rational.FromDouble(1) / Rational.FromDouble(ring.Count));
            points.Add(middle);
            for (var i = 0; i < ring.Count; i++)
                triangles.AddRange([points.Count - 1, ring[i], ring[(i + 1) % ring.Count]]);
        }

        return ([.. points.SelectMany(point => new[] { point.X.ToDouble(), point.Y.ToDouble(), point.Z.ToDouble() })], [.. triangles]);
    }
}
