using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Geometry.Manifold;

namespace Design.Tests.Geometry;

// ADR-0880 (row B9.1): two copies of one box cut a skin of eight triangles. CrossPlatformProbe makes the same calls on the
// emulator.
public sealed class ManifoldProvenanceTests
{
    [NativeManifoldFact]
    public void A_Cut_Keeps_The_Corners_And_The_Source_Of_Each_Face()
    {
        using var backend = new ManifoldGeometryBackend();
        BodyHandle New() => new(Guid.NewGuid());
        BodyHandle skin = New(), box = New(), half = New(), body = New();
        BodyHandle[] moved = [New(), New()], tools = [New(), New()];
        backend.CreateSolid(skin, [130.1, -50, 17, 70.2, -50, 17, 100, -28.3, 17, 100, -72.4, 17, 100, -50, 32.6, 100, -50, 1.7],
            [0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5]);
        backend.CreateBox(box, new BoxParameters(5.1, 6.3, 8.7));
        for (var i = 0; i < 2; i++)
        {
            backend.Translate(moved[i], box, i == 0 ? 88.3 : 105.9, -50.7, 22.35);
            backend.MarkSource(tools[i], moved[i]);
        }
        backend.Subtract(half, skin, tools[0]);
        backend.Subtract(body, half, tools[1]);

        // Two copies have one source until each one is marked.
        Assert.Equal(backend.Trace(moved[0]).Sources[0], backend.Trace(moved[1]).Sources[0]);
        BodyTrace[] sources = [backend.Trace(skin), backend.Trace(tools[0]), backend.Trace(tools[1])];
        var cut = backend.Trace(body);
        Assert.Equal(sources.Select(source => source.Sources[0]).Order(), cut.Sources.Distinct().Order());

        // Each point of a triangle is on the plane of the face that the triangle names.
        var points = Enumerable.Range(0, cut.Mesh.VertexCount).Select(i => Point(cut.Mesh, (uint)i)).ToHashSet();
        for (var i = 0; i < cut.Mesh.TriangleCount; i++)
        {
            var source = sources.Single(source => source.Sources[0] == cut.Sources[i]);
            var face = Array.IndexOf(source.Faces, cut.Faces[i]);
            Assert.True(face >= 0, $"Triangle {i} names a face that its source does not have.");
            for (var k = 0; k < 3; k++)
                Assert.InRange(Distance(source.Mesh, face, Point(cut.Mesh, cut.Mesh.Indices[3 * i + k])), -1e-7, 1e-7);
        }

        // The four corners of each tool at the bottom are inside the skin: they keep the same bits.
        foreach (var tool in sources[1..])
        {
            var corners = Enumerable.Range(0, 8).Select(i => Point(tool.Mesh, (uint)i)).Where(point => point.Z < 20).ToList();
            Assert.Equal(4, corners.Count);
            Assert.All(corners, corner => Assert.Contains(corner, points));
        }

        Assert.Throws<KeyNotFoundException>(() => backend.Trace(New()));
        Assert.Throws<KeyNotFoundException>(() => backend.MarkSource(New(), New()));
        Assert.Throws<InvalidOperationException>(() => backend.MarkSource(box, skin));
    }

    private static (double X, double Y, double Z) Point(Tessellation mesh, uint i)
        => (mesh.Positions[3 * i], mesh.Positions[3 * i + 1], mesh.Positions[3 * i + 2]);

    private static double Distance(Tessellation mesh, int triangle, (double X, double Y, double Z) p)
    {
        var (a, b, c) = (Point(mesh, mesh.Indices[3 * triangle]), Point(mesh, mesh.Indices[3 * triangle + 1]), Point(mesh, mesh.Indices[3 * triangle + 2]));
        var (ux, uy, uz, vx, vy, vz) = (b.X - a.X, b.Y - a.Y, b.Z - a.Z, c.X - a.X, c.Y - a.Y, c.Z - a.Z);
        var (x, y, z) = (uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx);
        return (x * (p.X - a.X) + y * (p.Y - a.Y) + z * (p.Z - a.Z)) / Math.Sqrt(x * x + y * y + z * z);
    }
}
