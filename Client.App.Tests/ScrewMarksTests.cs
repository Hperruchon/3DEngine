using System.Numerics;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Models;
using Client.App;

namespace Client.App.Tests;

// ADR-0257 (row R51, TASK-0573): the lines of each screw of GetScrews; AssemblyMarksTests draws them. ADR-0257 names this file in its enforced-by
// field. The scene: a plate of 40 x 40 x 10 about the origin with a hole of 5.5 on the z axis and a screw M5 x 16 on its face +z.
public sealed class ScrewMarksTests
{
    private static async Task<CommandResult> Applied(Design.Core.DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    internal static async Task<ScrewsInfo> Screws(string head)
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        var holed = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 5.5 }));
        await Applied(session, new AddScrewCommand { BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = 16, Head = head });
        return await ScrewMarks.Read(session) ?? throw new InvalidOperationException("No screws.");
    }

    internal static Camera Seen()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, FarPlane = 5000f };
        camera.Frame((-20, -20, -12), (20, 20, 12), 1280f / 720f);
        return camera;
    }
}
