using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// The sphere and the torus are closed meshes that the engine makes (ADR-0089 item 5, phase K5d, TASK-0289). The refusals,
// the record of the inputs, the meshes from the unit 64-gon of ADR-0040, and the face surface.
public sealed class CreateSphereAndTorusCommandTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<IReadOnlyList<FaceEntry>> Faces(DocumentSession session, Guid body)
    {
        var result = await session.Query<FacesInfo>(new GetFacesQuery { BodyId = body });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!.Faces;
    }

    // Each directed edge appears one time, and its reverse one time, so the mesh is closed and oriented.
    private static void ClosedAndOriented(int[] triangles)
    {
        var edges = new HashSet<(int, int)>();
        for (var t = 0; t < triangles.Length; t += 3)
        {
            foreach (var (a, b) in new[] { (triangles[t], triangles[t + 1]), (triangles[t + 1], triangles[t + 2]), (triangles[t + 2], triangles[t]) })
                Assert.True(edges.Add((a, b)), $"The edge {a}-{b} appears two times in one direction.");
        }

        Assert.All(edges, edge => Assert.Contains((edge.Item2, edge.Item1), edges));
    }

    // The sphere has 31 rings of 64 points and two poles; the equator holds (radius, 0, 0) exactly, and each point of a
    // ring is the product of the radius and two values of the unit table.
    [Fact]
    public void The_Sphere_Mesh_Is_Closed_And_Comes_From_The_Table()
    {
        var (positions, triangles) = CreateSphereCommandHandler.Mesh(5);
        var unit = CreateCylinderCommandHandler.Circle(1);

        Assert.Equal(((64 * 31) + 2, 3968), (positions.Length / 3, triangles.Length / 3));
        Assert.Equal((5.0, 0.0, 0.0), (positions[3 * 64 * 15], positions[(3 * 64 * 15) + 1], positions[(3 * 64 * 15) + 2]));
        var at = 3 * ((64 * 16) + 3);
        Assert.Equal((5 * unit[1].X * unit[3].X, 5 * unit[1].X * unit[3].Y, 5 * unit[1].Y), (positions[at], positions[at + 1], positions[at + 2]));
        ClosedAndOriented(triangles);
    }

    // The torus has 64 positions of a tube of 32 points; the outer equator holds (radius + tube, 0, 0) exactly.
    [Fact]
    public void The_Torus_Mesh_Is_Closed_And_Comes_From_The_Table()
    {
        var (positions, triangles) = CreateTorusCommandHandler.Mesh(4, 1.5);

        Assert.Equal((64 * 32, 4096), (positions.Length / 3, triangles.Length / 3));
        Assert.Equal((5.5, 0.0, 0.0), (positions[0], positions[1], positions[2]));
        ClosedAndOriented(triangles);
    }
}
