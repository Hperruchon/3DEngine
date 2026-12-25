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

    // Item 1: each part of a screw is two circles of 24 lines and four lines along the axis, so a screw has 104 lines, in the
    // window. A screw with no place has no lines.
    [Theory]
    [InlineData(ScrewRecord.SocketHead)]
    [InlineData(ScrewRecord.Countersunk)]
    public async Task A_Screw_Is_Two_Cylinders_Of_Lines(string head)
    {
        var screws = await Screws(head);
        var lines = ScrewMarks.Layout(Seen(), 1280, 720, screws);
        Assert.Equal(2 * ((2 * ScrewMarks.Sides) + 4), lines.Count);
        Assert.All(lines.SelectMany(line => new[] { line.A, line.B }), point =>
            Assert.True(point.X >= 0 && point.X <= 1280 && point.Y >= 0 && point.Y <= 720, $"The point {point} is outside the window."));

        // The tip is the lowest point of the screw on the screen: z = 5 - 16 = -11 is under each other point of the screw.
        static float Lowest(IReadOnlyList<(Vector2 A, Vector2 B)> lines) => lines.Max(line => Math.Max(line.A.Y, line.B.Y));
        var tip = Lowest(lines);
        var shorter = Lowest(ScrewMarks.Layout(Seen(), 1280, 720, new ScrewsInfo([screws.Screws[0] with { Length = 8 }])));
        Assert.True(tip > shorter + 10f, $"The tip of 16 at {tip} is not under the tip of 8 at {shorter}.");

        Assert.Empty(ScrewMarks.Layout(Seen(), 1280, 720, new ScrewsInfo([screws.Screws[0] with { Frame = null, Fault = "gone" }])));
    }

    // Item 3: a read runs one time for each key.
    [Fact]
    public async Task A_Read_Of_The_Screws_Runs_One_Time_For_Each_Key()
    {
        var screws = await Screws(ScrewRecord.ButtonHead);
        var cache = new ScrewsCache();
        var source = new TaskCompletionSource<ScrewsInfo?>();
        Assert.Null(cache.Read("1:4", () => source.Task));
        Assert.Null(cache.Read("1:4", () => throw new InvalidOperationException("A second read of one key.")));
        source.SetResult(screws);
        Assert.Same(screws, cache.Read("1:4", () => throw new InvalidOperationException("A second read of one key.")));
        Assert.Same(screws, cache.Read("1:5", () => Task.FromResult<ScrewsInfo?>(null)));
        Assert.Equal(2, cache.Computed);
    }
}
