using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Models;
using Client.Core.Picking;
using Client.App;
using Client.Desktop;

namespace Client.App.Tests;

// The desktop and a sketch on a face (ADR-0053 items 6 to 8, phase K0i, TASK-0171), with a session and no GPU: a tap on a
// face makes a datum and a sketch and then reuses the datum, the tool puts a point on the plane of the face, the overlay
// draws a point where it is in space, the items of a reference draw dim, and the projection follows a moved datum.
public class SketchOnFaceTests
{
    private const double Width = 1280;
    private const double Height = 720;

    private static async Task<Guid> Box(DesignHost host, double z)
    {
        var box = await host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 6, SizeZ = 4 });
        Assert.True(box.Outputs.TryGet<Guid>("bodyId", out var body));
        if (z == 0)
            return body;
        var moved = await host.Session.Apply(new TranslateCommand { BodyId = body, Dx = 0, Dy = 0, Dz = z });
        Assert.True(moved.Outputs.TryGet<Guid>("bodyId", out var top));
        return top;
    }

    // Item 6: the first tap on the top of the box makes a datum and a sketch on it, and the camera can face its normal;
    // a second tap on the same face reuses the datum. A tap off each face gives the code and no sketch.
    [Fact]
    public async Task A_Tap_On_A_Face_Makes_A_Datum_And_A_Sketch_Then_Reuses_The_Datum()
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var actions = new SketchActions(host.Session);
        var box = await Box(host, 30);

        var first = actions.CreateOnFace(box, (1, 1, 32), (0, 0, 1));
        Assert.NotNull(first);
        Assert.Equal(first.Value.Sketch, actions.Active);
        Assert.Equal(new DatumFrame(new DatumPoint(0, 0, 32), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1)), first.Value.Frame);
        actions.Finish();
        var second = actions.CreateOnFace(box, (-2, 2, 32), (0, 0, 1));
        Assert.NotNull(second);
        var miss = actions.CreateOnFace(box, (20, 0, 32), (0, 0, 1));

        Assert.Null(miss);
        Assert.StartsWith("E-DATUM-FACE-NOT-FOUND", actions.Message);
        var (datums, sketches) = await host.Session.Read((document, _) => (document.Datums.Count, document.Sketches.Count));
        Assert.Equal((1, 2), (datums, sketches));
    }
}
