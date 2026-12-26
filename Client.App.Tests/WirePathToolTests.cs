using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Tests;

// Row S5.15 (TASK-1690, sheet « electronique », EL-16): a path through two holes by touch only. Two cards look at each other through two walls, and the second hole is 12 mm higher.
[Collection(DearImGui.Collection)]
public sealed class WirePathToolTests
{
    private const string Plug = "j p m plugX=0 plugY=0 plugZ=0 plugOut=+x plugUp=+z plugLength=10 plugWidth=9.8 plugHeight=5.7";

    public static TheoryData<uint, uint, bool> Sizes => WiringToolTests.Sizes;

    [Theory]
    [MemberData(nameof(Sizes))]
    public void A_Finger_Draws_A_Wire_Through_Two_Holes(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone);
        Draw(screen);
        WiringToolTests.Settle(screen);
        var path = Path(screen);
        Assert.Equal((8, "known"), (path.Points.Count, path.State));
        Assert.Equal([0, 0, 0, 0, 12, 12, 0, 0], path.Points.Select(point => Math.Round(point.Z!.Value, 6)));
        Assert.All(path.Points, point => Assert.Equal(500, point.Y!.Value, 6));

        // The drawn length counts in the electric check, and the check of the way gives its word.
        var wire = WiringToolTests.Shown(screen).Wires[0];
        Assert.InRange(path.Length!.Value, 200, 210);
        Assert.DoesNotContain(wire.Reasons, reason => reason.Text.Contains("longueur", StringComparison.Ordinal));
        Assert.Contains(wire.Reasons, reason => reason.Text == "Le chemin du fil est libre." && reason.Word == Verdict.Good);

        // A drag moves a point in the view. The next touches do not wait for the check.
        var (point, from) = (Tool(screen).Point!.Value, Tool(screen).Points[^1].At);
        foreach (var (phase, up) in new[] { (PointerPhase.Down, 0f), (PointerPhase.Move, 10f), (PointerPhase.Move, 20f), (PointerPhase.Up, 20f) })
            screen.Finger(phase, from - new Vector2(0f, up));
        screen.Frames(2);
        Assert.NotEqual(path.Points[point].Z, Path(screen).Points[point].Z);
        screen.Do(new UndoAction());
        Assert.Equal(path.Points, Path(screen).Points);

        // The ring of a long press clips the point, and « Supprimer » takes it away.
        screen.Finger(PointerPhase.Down, Tool(screen).Points[^1].At);
        screen.Frames(60);
        screen.Finger(PointerPhase.Up, Tool(screen).Points[^1].At);
        screen.Frames(2);
        screen.Press(ToolRing.ToolItem("wire-clamp"));
        Assert.True(Path(screen).Points[point].Clamp);
        WiringToolTests.Press(screen, WiringTool.DeletePointItem);
        Assert.Equal(7, Path(screen).Points.Count);

        // « Bouger » gives the place with the next touch, and « Retirer le chemin » gives the typed length back.
        screen.Tap(Tool(screen).Points[0].At);
        WiringToolTests.Press(screen, WiringTool.MovePointItem);
        var before = Path(screen).Points[2];
        screen.Tap(Tool(screen).Points[0].At + new Vector2(0f, -3f));
        Assert.NotEqual(before, Path(screen).Points[2]);
        WiringToolTests.Press(screen, WiringTool.RemovePathItem);
        Assert.Empty(screen.Query<WirePathsInfo>(new GetWirePathsQuery()).Paths);
    });

    [VulkanImageFact]
    public void The_Drawing_Is_Clear_On_The_Pc_And_On_The_Phone() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in new[] { (1440u, 900u, false), (384u, 823u, true), (360u, 640u, true) })
        {
            using var screen = Open(width, height, phone);
            Draw(screen);
            WiringToolTests.Settle(screen);
            screen.Picture(device, $"wire-path-{width}x{height}");
        }
    });

    private static void Draw(StartScreen screen)
    {
        WiringToolTests.Press(screen, WiringTool.DrawItem);
        foreach (var (x, z) in new[] { (60, 0), (140, 12) })
        {
            screen.Tap(screen.Place(x, 500, z));
            Assert.Null(screen.Line.Text);
        }
    }

    private static WiringTool Tool(StartScreen screen) => screen.Ui.Pieces.WiringTool;

    private static WirePathInfo Path(StartScreen screen) => Assert.Single(screen.Query<WirePathsInfo>(new GetWirePathsQuery()).Paths);

    private static StartScreen Open(uint width, uint height, bool phone)
    {
        var screen = WiringToolTests.Open(width, height, phone);
        foreach (var (name, kind, values, x) in new[] { ("Alimentation", "supply", "voltsLow 5.9 V, voltsHigh 6 V, ampsRated 1 A, ampsLimitMax 1.2 A", 0), ("Carte", "card", "amps 0.5 A", 200) })
        {
            var sheet = WiringToolTests.Sheet(kind, "p plus voltsMin=4 voltsMax=7, m minus", values, Plug)
                .Replace("\"values\":", "\"shape\":[{\"form\":\"box\",\"x\":\"-5\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"10\",\"sizeY\":\"20\",\"sizeZ\":\"10\",\"state\":\"published\",\"source\":\"test\"}],\"values\":", StringComparison.Ordinal);
            var body = Moved(screen, screen.Sent(new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 10 }, "bodyId"), -5, 0, 0);
            if (x > 0)
                body = screen.Sent(new RotateCommand { BodyId = body, Qw = 0, Qx = 0, Qy = 0, Qz = 1 }, "bodyId");
            var part = screen.Sent(new AddComponentCommand { ComponentName = name, SheetId = screen.Sent(new AddDataSheetCommand { Sheet = sheet }, "sheetId") }, "componentId");
            screen.Send(new SetComponentBodyCommand { ComponentId = part, BodyId = Moved(screen, body, x, 500, 0) });
        }

        foreach (var (x, z) in new[] { (60, 0), (140, 12) })
        {
            var pin = screen.Sent(new RotateCommand { BodyId = screen.Sent(new CreateCylinderCommand { Radius = 8, Height = 40 }, "bodyId"), Qw = Math.Sqrt(0.5), Qx = 0, Qy = Math.Sqrt(0.5), Qz = 0 }, "bodyId");
            screen.Send(new SubtractCommand
            {
                MinuendBodyId = Moved(screen, screen.Sent(new CreateBoxCommand { SizeX = 4, SizeY = 50, SizeZ = 50 }, "bodyId"), x, 500, 0), SubtrahendBodyId = Moved(screen, pin, x, 500, z),
            });
        }

        screen.Send(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet("wire", "", "ohmPerMetre20 0.05315 ohm/m, coreMm2 0.324 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm, insulationCelsius 200 C") });
        WiringToolTests.Settle(screen);
        screen.Do(new FrameAction());
        WiringToolTests.Connect(screen, "Alimentation", "p", "Carte", "p");
        WiringToolTests.Settle(screen);
        return screen;
    }

    private static Guid Moved(StartScreen screen, Guid body, double x, double y, double z) => screen.Sent(new TranslateCommand { BodyId = body, Dx = x, Dy = y, Dz = z }, "bodyId");
}
