using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Tests.Geometry;
using Design.Tests.Lids;
using Design.Tests.Queries.PlantedFaults;
using Design.Kernel;

namespace Design.Tests.Features;

// R-0106 (TASK-1653): each walk over the steps of a body continues on a new stack, so a long history of one body stops no program. Without that,
// this class ends the test program with a stack overflow. An even number of moves by 1 and by -1 leaves the body at its place.
public sealed class LongChainTests
{
    private const int Moves = 3000;

    private static async Task<Guid> Moved(PlantedObjects objects, Guid body)
    {
        for (var i = 0; i < Moves; i++)
            body = await objects.Made(new TranslateCommand { BodyId = body, Dx = i % 2 == 0 ? 1 : -1, Dy = 0, Dz = 0 });
        return body;
    }

    // The faces, the mass and a new size: the exact solid and the rebuild of each step.
    [NativeManifoldFact]
    public async Task A_Box_Takes_A_New_Size()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 });
        var body = await Moved(objects, box);

        Assert.Equal(6, (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces.Count);
        await objects.Made(new SetBoxSizeCommand { BoxId = box, SizeX = 50, SizeY = 30, SizeZ = 10 }, "boxId");

        Assert.Equal(15000, await LidTests.Volume(objects.Session, body), 1e-9);
    }

    // The mass of a cut body has a walk of its own, and so has the search of a catch.
    [NativeManifoldFact]
    public async Task A_Hole_After_The_Moves_Has_Its_Mass()
    {
        using var objects = new PlantedObjects();
        var block = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 20 });
        var moved = await Moved(objects, block);
        Assert.Empty(await objects.Session.Read((document, _) => LidCatch.Of(SectionView.Live(document), document.Bodies)));

        var hole = await objects.Made(new HoleCommand { BodyId = moved, FeatureId = block, Element = "+z", X = 0, Y = 0, Z = 10, Diameter = 30 });

        Assert.Equal((40 * 40 * 20) - (Math.PI * 15 * 15 * 20), (await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = hole })).Volume, 1e-6);
    }

    // The walks that read the log only, with a longer chain, because one step of them takes less of the stack.
    [Fact]
    public void The_Walks_Of_The_Log_Reach_The_First_Step()
    {
        var box = new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 };
        var (boxes, last) = Log(box);
        var graph = FeatureGraph.Of(boxes);
        Assert.Equal(box.CommandId, KernelProjection.PlacedOf(graph, last)!.Creator.CommandId);
        Assert.Equal(box.CommandId, HollowShape.WholeBox(graph, last)!.Creator.CommandId);

        var walk = new KernelWalk(Guid.NewGuid(), graph, _ => new DatumResolver.ExtrudeState(null, 1), _ => null);
        Assert.Empty(KernelProjection.CurvesOf(walk, last));
        Assert.Empty(new HiddenParts(walk).Of(last, new FaceTag(box.CommandId, "+x")));

        var hollow = LidTests.Hollow(box.CommandId);
        var (hollows, end) = Log(box, hollow);
        Assert.Equal(hollow.CommandId, LidShape.Hollow(FeatureGraph.Of(hollows), end)!.Value.Hollow.CommandId);
    }

    private static (List<LogEntry> Log, Guid Last) Log(params Command[] first)
    {
        var log = first.Select(command => new LogEntry(command, new BackendIdentity("None", "1"))).ToList();
        for (var i = 0; i < 12_000; i++)
            log.Add(new(new TranslateCommand { BodyId = log[^1].Command.CommandId, Dx = i % 2 == 0 ? 1 : -1, Dy = 0, Dz = 0 }, log[0].Backend));
        return (log, log[^1].Command.CommandId);
    }
}
