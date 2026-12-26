using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Tests;

// Row S6.4 (TASK-1694, case ELE-38): two clamps at 20 mm from the axis, a travel from 90 to 270 degrees and a wire of 30 mm. The view shows the travel, and the project does not change.
[Collection(DearImGui.Collection)]
public sealed class WireTravelTests
{
    public static TheoryData<uint, uint, bool> Sizes => WiringToolTests.Sizes;

    [Theory]
    [MemberData(nameof(Sizes))]
    public void The_Window_Says_Where_The_Wire_Is_Too_Short_And_Shows_It(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone);
        var (tool, path) = (screen.Ui.Pieces.WiringTool, Path(screen));
        Assert.DoesNotContain(WiringToolTests.Shown(screen).Wires[0].Reasons, reason => reason.Text.Contains("il manque", StringComparison.Ordinal));
        Type(screen, "30");
        var wire = WiringToolTests.Shown(screen).Wires[0];
        Assert.Equal(Verdict.Refused, wire.Word);
        var index = wire.Reasons.Where(reason => reason.OnPath).ToList().FindIndex(reason => reason.Text == "À 180°, il manque 10 mm de fil." && reason.Word == Verdict.Refused);
        Assert.True(index >= 0, string.Join(" / ", wire.Reasons));

        // A touch on the sentence shows the machine at 180 degrees, with the refused part of the wire.
        WiringToolTests.Press(screen, $"{WiringTool.FaultItem} {index}");
        screen.Frames(2);
        Assert.Equal((180d, false), (Math.Round(tool.Travel!.Angle, 6), tool.Travel.Runs));
        Assert.NotEmpty(tool.FaultLine);
        Assert.All(screen.Posed!.Values, pose => Assert.InRange(pose.Shift.Length(), 0, 0.01));

        // The travel goes on from there. The end of the wire turns with the part, and the refused part is at 180 degrees only.
        WiringToolTests.Press(screen, $"{WiringTool.TravelItem} 1");
        screen.Frames(10);
        WiringToolTests.Press(screen, $"{WiringTool.TravelItem} 1");
        screen.Frames(2);
        var angle = tool.Travel!.Angle;
        Assert.True(angle is > 180.1 and <= 270, $"{angle}");
        Assert.Empty(tool.FaultLine);
        Assert.InRange(Math.Abs(screen.Posed!.Single().Value.Turn.W), 0, Math.Cos(0.1 * Math.PI / 360));
        var (sin, cos) = Math.SinCos(angle * Math.PI / 180);
        Assert.InRange((tool.Lines[path.WirePathId][^1].B - screen.Place((float)(30 * cos), (float)(30 * sin), 0)).Length(), 0, 1.5);

        WiringToolTests.Press(screen, WiringTool.RestItem);
        screen.Frames(2);
        Assert.Null(tool.Travel);
        Assert.Equal(path.Points, Path(screen).Points);
    });

    [VulkanImageFact]
    public void The_Travel_Is_Clear_On_The_Pc_And_On_The_Phone() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in new[] { (1440u, 900u, false), (384u, 823u, true), (360u, 640u, true) })
        {
            using var screen = Open(width, height, phone);
            Type(screen, "30");
            WiringToolTests.Press(screen, $"{WiringTool.FaultItem} 0");
            screen.Picture(device, $"wire-travel-{width}x{height}-short");
            WiringToolTests.Press(screen, $"{WiringTool.TravelItem} 1");
            screen.Frames(60);
            screen.Picture(device, $"wire-travel-{width}x{height}-runs");
        }
    });

    private static void Type(StartScreen screen, string millimetres)
    {
        WiringToolTests.Press(screen, WiringTool.FreeLengthItem);
        WiringToolTests.Keys(screen, millimetres);
        WiringToolTests.Settle(screen);
    }

    private static WirePathInfo Path(StartScreen screen) => Assert.Single(screen.Query<WirePathsInfo>(new GetWirePathsQuery()).Paths);

    private static StartScreen Open(uint width, uint height, bool phone)
    {
        var screen = WiringToolTests.Open(width, height, phone);
        var bodies = new List<Guid>();
        foreach (var (name, kind, values, x) in new[] { ("Alimentation", "supply", "voltsLow 5.9 V, voltsHigh 6 V, ampsRated 1 A, ampsLimitMax 1.2 A", 10), ("Carte", "card", "amps 0.5 A", -40) })
        {
            bodies.Add(screen.Sent(new TranslateCommand { BodyId = screen.Sent(new CreateBoxCommand { SizeX = 30, SizeY = 12, SizeZ = 4 }, "bodyId"), Dx = x, Dy = -6, Dz = -8 }, "bodyId"));
            var sheet = screen.Sent(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet(kind, "p plus voltsMin=4 voltsMax=7, m minus", values) }, "sheetId");
            screen.Send(new SetComponentBodyCommand { ComponentId = screen.Sent(new AddComponentCommand { ComponentName = name, SheetId = sheet }, "componentId"), BodyId = bodies[^1] });
        }

        // The second part turns around the vertical axis, and it is now at 180 degrees.
        screen.Send(new AddJointCommand
        {
            Kind = "pivot", ParentBodyId = bodies[0], ParentMesh = "frame", ParentX1 = 0, ParentY1 = 0, ParentZ1 = 0, ParentX2 = 0, ParentY2 = 0, ParentZ2 = 1, ParentX3 = 1, ParentY3 = 0, ParentZ3 = 0,
            ChildBodyId = bodies[1], ChildMesh = "frame", ChildX1 = 0, ChildY1 = 0, ChildZ1 = 0, ChildX2 = 0, ChildY2 = 0, ChildZ2 = 1, ChildX3 = -1, ChildY3 = 0, ChildZ3 = 0,
            Cos = -1, Sin = 0, LowerCos = 0, LowerSin = 1, UpperCos = 0, UpperSin = -1,
        });
        screen.Send(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet("wire", "", "ohmPerMetre20 0.05315 ohm/m, coreMm2 0.324 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm, bendRadius 5 mm, insulationCelsius 200 C") });
        WiringToolTests.Settle(screen);
        screen.Do(new FrameAction());
        WiringToolTests.Connect(screen, "Alimentation", "p", "Carte", "p");
        WiringToolTests.Settle(screen);
        var wire = WiringToolTests.Shown(screen).Wires[0];
        screen.Send(new SetWirePathCommand { ConnectionIds = $"{wire.Id}", Points = $"{bodies[0]}:30:0:0:false|{bodies[0]}:20:0:0:true|{bodies[1]}:-20:0:0:true|{bodies[1]}:-30:0:0:false" });
        WiringToolTests.Press(screen, WiringTool.DrawItem);
        WiringToolTests.Settle(screen);
        return screen;
    }
}
