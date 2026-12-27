using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0184 (phase R26, TASK-0447): the section view. "Section" on the ring of the part starts a section on XZ through the middle
// of the visible bodies; "Plane", "Offset" and "Flip" change it; Escape at the level of the document or a second tap on
// "Section" ends it. No tool of the section gives an action, so nothing goes to the engine. The cut of each body is the cut of
// the owned kernel by a plane, with a cap that is a real face. ADR-0184 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class SectionViewTests
{
    private static readonly LiveBody Plate = new(Guid.Parse("84000000-0000-0000-0000-000000000001"), "Box", "Plate", true);
    private static readonly LiveBody Post = new(Guid.Parse("84000000-0000-0000-0000-000000000002"), "Cylinder", "Post", true);
    private static readonly IReadOnlyList<LiveBody> Bodies = [Plate, Post];
    private static readonly DocumentLine File = new("bracket.3de", null);

    // The box of the visible bodies that the host gives: the middle of y is 15, of x is 5 and of z is 4.

    private static KeySample Key(InputKey key) => new(key, true, KeyModifiers.None, 0);

    // Item 3: a box of 40 by 24 by 10 mm cut at its middle on x keeps half of its volume, closed by one cap of 24 by 10 mm on the
    // plane, which looks along the side that goes.
    [Fact]
    public async Task A_Box_Cut_At_Its_Middle_Keeps_Half_Its_Volume_And_One_Cap()
    {
        var (positions, indices) = await Triangles(new CreateBoxCommand { SizeX = 40, SizeY = 24, SizeZ = 10 });

        var cut = SectionMesh.Cut(positions, indices, (0, 0, 0), (1, 0, 0), solid: true);

        Assert.Equal(SectionMesh.Side.Cut, cut.Side);
        Assert.Equal(20 * 24 * 10, Volume(cut), 6);
        Assert.Equal(24 * 10, Area(cut.CapPositions, cut.CapIndices), 6);
        Assert.Equal(1, Loops(cut));
        Assert.All(Enumerable.Range(0, cut.CapPositions.Length / 3), i => Assert.Equal(0, cut.CapPositions[3 * i]));
        Assert.All(Enumerable.Range(0, cut.Positions.Length / 3), i => Assert.True(cut.Positions[3 * i] <= 0, $"A kept vertex at x = {cut.Positions[3 * i]} is on the side that goes."));
        Assert.All(Normals(cut.CapPositions, cut.CapIndices), normal => Assert.True(normal.X > 0 && normal.Y == 0 && normal.Z == 0, $"A piece of the cap looks along {normal}."));
    }

    private static async Task<(double[] Positions, uint[] Indices)> Triangles(Command command)
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var tessellation = await Tessellation(host, await Body(host, command));
        return (tessellation.Positions, tessellation.Indices);
    }

    private static async Task<Guid> Body(DesignHost host, Command command)
    {
        var result = await host.Session.Apply(command);
        Assert.Equal(CommandStatus.Applied, result.Status);
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var bodyId), $"{command.Name} gave no body.");
        return bodyId;
    }

    private static async Task<Tessellation> Tessellation(DesignHost host, Guid body)
        => (await host.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = body })).Result
           ?? throw new InvalidOperationException("The body has no tessellation.");

    // The volume of the kept part and its cap, a closed surface: the sum of a · (b × c) / 6 over the triangles.
    private static double Volume(SectionMesh.Result cut)
    {
        double Sum(double[] p, uint[] t)
        {
            var sum = 0d;
            for (var i = 0; i + 2 < t.Length; i += 3)
            {
                var (a, b, c) = (At(p, t[i]), At(p, t[i + 1]), At(p, t[i + 2]));
                sum += Vector3D.Dot(a, Vector3D.Cross(b, c)) / 6;
            }

            return sum;
        }

        return Sum(cut.Positions, cut.Indices) + Sum(cut.CapPositions, cut.CapIndices);
    }

    private static double Area(double[] p, uint[] t)
    {
        var sum = 0d;
        for (var i = 0; i + 2 < t.Length; i += 3)
            sum += Vector3D.Length(Vector3D.Cross(Vector3D.Minus(At(p, t[i + 1]), At(p, t[i])), Vector3D.Minus(At(p, t[i + 2]), At(p, t[i])))) / 2;
        return sum;
    }

    private static IEnumerable<(double X, double Y, double Z)> Normals(double[] p, uint[] t)
    {
        for (var i = 0; i + 2 < t.Length; i += 3)
            yield return Vector3D.Cross(Vector3D.Minus(At(p, t[i + 1]), At(p, t[i])), Vector3D.Minus(At(p, t[i + 2]), At(p, t[i])));
    }

    // The count of the closed loops of the open border of the kept part of a cut, which the cap closes: the edges of one triangle
    // only, joined end to end. Two vertices at one position are one vertex. The cut splits each edge of the tessellation at one
    // exact point, so the border has no T-vertex; the cap is a partition of convex pieces, which can have T-vertices, so the
    // loops come from the border of the kept part.
    private static int Loops(SectionMesh.Result cut)
    {
        var (p, t) = (cut.Positions, cut.Indices);
        var edges = new Dictionary<((double, double, double) A, (double, double, double) B), int>();
        for (var i = 0; i + 2 < t.Length; i += 3)
        {
            foreach (var (a, b) in new[] { (t[i], t[i + 1]), (t[i + 1], t[i + 2]), (t[i + 2], t[i]) })
            {
                var (from, to) = (At(p, a), At(p, b));
                if (edges.TryGetValue((to, from), out var opposite))
                {
                    if (opposite == 1)
                        edges.Remove((to, from));
                    else
                        edges[(to, from)] = opposite - 1;
                }
                else
                {
                    edges[(from, to)] = edges.GetValueOrDefault((from, to)) + 1;
                }
            }
        }

        var unused = edges.Keys.ToList();
        var loops = 0;
        while (unused.Count > 0)
        {
            var start = unused[0];
            var edge = start;
            unused.RemoveAt(0);
            while (edge.B != start.A)
            {
                var at = unused.FindIndex(next => next.A == edge.B);
                if (at < 0)
                    throw new InvalidOperationException($"The border is open at {edge.B}.");
                edge = unused[at];
                unused.RemoveAt(at);
            }

            loops++;
        }

        return loops;
    }

    private static (double X, double Y, double Z) At(double[] p, uint index) => (p[3 * index], p[(3 * index) + 1], p[(3 * index) + 2]);

    private static class Vector3D
    {
        public static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
            => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

        public static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

        public static double Length((double X, double Y, double Z) a) => Math.Sqrt(Dot(a, a));
    }
}
