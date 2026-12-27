using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;

namespace Client.App.Tests;

// Row B2.5 (TASK-0674): « Réunir » (union, cut, common part) and « Trou » in the window. The window sends the commands that
// the agent sends, by touch and by mouse.
[Collection(DearImGui.Collection)]
public sealed class JoinHoleTests
{
    [Theory]
    [InlineData(0, typeof(UnionCommand))]
    [InlineData(1, typeof(SubtractCommand))]
    [InlineData(2, typeof(IntersectCommand))]
    public async Task Each_Way_Of_A_Join_Is_Its_Command_And_Selects_The_Result(int way, Type command)
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var first = await Box(host, 10, 10, 2);
        var second = await Box(host, 4, 4, 4);
        var actions = new BodyActions(host.Session);
        actions.Select(first);

        Assert.Null(actions.Join(first, second, (JoinMode)way));

        var (live, last) = await host.Session.Read((document, _) => (document.Bodies.Select(body => body.Handle.Id).ToList(), document.Log[^1].Command));
        Assert.IsType(command, last);
        Assert.Equal(actions.Selection, Assert.Single(live));
    }

    // The tap gives a point of the tessellation, so the window puts it on the plane of the face, also on a part that moved.
    [Fact]
    public async Task A_Hole_Takes_The_Point_Of_The_Face_Of_A_Moved_Part()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var plate = await Box(host, 20, 20, 4);
        var moved = await host.Session.Apply(new TranslateCommand { BodyId = plate, Dx = 100, Dy = 50, Dz = 10 });
        Assert.True(moved.Outputs.TryGet<Guid>("bodyId", out var there));
        plate = there;
        var actions = new BodyActions(host.Session);
        actions.Select(plate);
        var query = await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = plate });
        Assert.True(query.Result is not null, query.Error?.Message);
        var face = query.Result.Faces.Single(one => one.Normal is { Z: > 0.5 });

        Assert.Null(actions.Hole(plate, face.Reference, (face.Point.X + 1, face.Point.Y + 1, face.Point.Z + 0.0004), 5, 0));

        var last = Assert.IsType<HoleCommand>(await host.Session.Read((document, _) => document.Log[^1].Command));
        Assert.Equal((face.Point.Z, 5d, (double?)null), (last.Z, last.Diameter, last.Depth));
    }

    private static async Task<Guid> Box(LocalSessionHost host, double x, double y, double z)
    {
        var result = await host.Session.Apply(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var id));
        return id;
    }
}
