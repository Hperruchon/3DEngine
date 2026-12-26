using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Tests;

// Row S7.13 (TASK-1688, registry.md 13): « Équilibre » and the floor, with the mouse on the PC and by touch on the phone. The block is the one of GND-46: 20 x 40 x 60 mm.
[Collection(DearImGui.Collection)]
public sealed class FloorToolTests
{
    private const string Main = "Balance main", Back = "Balance back";

    public static TheoryData<uint, uint, bool> Sizes => new() { { 1440, 900, false }, { 384, 823, true }, { 823, 384, true }, { 360, 640, true } };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void A_Block_Gets_Its_Floor_And_The_Line_Of_The_Checks_Says_The_Word(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone, 0, out var body);
        Assert.Null(screen.Ui.Pieces.CheckList.Balance);
        screen.Press(SpaceBar.ToolItem("balance"));
        Settle(screen);
        Assert.Equal(0, screen.Ui.Pieces.FloorMarks.Drawn.Feet);
        Tap(screen, Main);
        Says(screen, Verdict.Depends, 10);
        Tap(screen, Main);
        Says(screen, Verdict.Good, 10);
        Assert.Equal("Équilibre : Bon, 10 mm de marge", screen.Ui.Pieces.CheckList.Balance!.Text);
        Assert.Equal((4, 4, 4, 0, true), screen.Ui.Pieces.FloorMarks.Drawn);
        // The card never hides the part.
        var (part, card) = (screen.Around(body), screen.Ui.Pieces.FloorTool.Column.Box!.Value);
        Assert.True(part.Z <= card.X || part.X >= card.Z || part.W <= card.Y || part.Y >= card.W, $"{part} {card}");

        Tap(screen, FloorTool.FloorItem);
        Tap(screen, FloorTool.HeightItem);
        DriveToolTests.Keys(screen, "3");
        Tap(screen, Back);
        Says(screen, Verdict.NotVerified, null);
        Tap(screen, Main);
        Says(screen, Verdict.Good, 10);
        screen.Do(new UndoAction());
        Says(screen, Verdict.NotVerified, null);

        Tap(screen, FloorTool.FloorItem);
        Tap(screen, FloorTool.RemoveItem);
        Settle(screen);
        Assert.Null(screen.Ui.Pieces.CheckList.Balance);
    });

    // K46 and GND-46: the tap writes the friction that this slope needs, and a steeper floor asks again.
    [Fact]
    public void The_Tap_On_My_Floor_Grips_Enough_Is_Only_For_This_Slope() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(384, 823, true, 5.5, out var body);
        Lean(screen, 5.5);
        screen.Press(SpaceBar.ToolItem("balance"));
        Says(screen, Verdict.Depends, null);
        Tap(screen, Main);
        Says(screen, Verdict.Good, null);
        // A tap never lowers a number that the person knows.
        screen.Do(new GripAction(["pla"], "friction", 0.01, null, null));
        screen.Frames(2);
        var written = screen.Query<DataSheetsInfo>(new GetDataSheetsQuery()).Sheets.Single(entry => entry.Sheet.Key == "pla+unknown").Values.Single();
        Assert.Equal(("friction", "typed", "Mon sol accroche assez", null, null), (written.Key, written.State, written.Source, written.Value, written.High));
        Assert.Equal("0.1", written.Low);
        Turn(screen, body, 8.5);
        Lean(screen, 8.5);
        Says(screen, Verdict.Depends, null);
        Assert.Contains(FloorWords.Reasons(screen.Ui.Pieces.FloorTool.Shown.Answer!, _ => string.Empty), reason => reason.Text.StartsWith("Ça dépend du sol : il faut 0,1", StringComparison.Ordinal));
    });

    [VulkanImageFact]
    public void Each_State_Has_Its_Picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var size in Sizes)
        {
            using var screen = Open((uint)size[0], (uint)size[1], (bool)size[2], 5.5, out var body);
            screen.Press(SpaceBar.ToolItem("balance"));
            Settle(screen);
            screen.Picture(device, "s713-1-none");
            Lean(screen, 5.5);
            Settle(screen);
            screen.Picture(device, "s713-2-depends");
            Tap(screen, Main);
            Settle(screen);
            screen.Picture(device, "s713-3-good");
            Tap(screen, FloorTool.FloorItem);
            screen.Picture(device, "s713-4-floor");
            Tap(screen, FloorTool.SurfaceItem);
            screen.Picture(device, "s713-5-surface");
            Tap(screen, FloorTool.SurfaceChoice("steel"));
            Tap(screen, Back);
            Settle(screen);
            Tap(screen, FloorTool.BodyItem(body));
            screen.Picture(device, "s713-6-touch");
            Tap(screen, Back);
            Lean(screen, 5);
            Settle(screen);
            screen.Picture(device, "s713-7-not-verified");
            Turn(screen, body, 30);
            Lean(screen, 30);
            Settle(screen);
            screen.Picture(device, "s713-8-falls");
            Tap(screen, "Balance close");
            screen.Picture(device, "s713-9-checks");
        }
    });

    private static StartScreen Open(uint width, uint height, bool phone, double degrees, out Guid body)
    {
        var screen = new StartScreen(phone);
        screen.Size(width, height);
        body = screen.Sent(new CreateBoxCommand { SizeX = 20, SizeY = 40, SizeZ = 60 }, "bodyId");
        var sheet = screen.Sent(new AddDataSheetCommand { Sheet = screen.Query<LibraryInfo>(new GetLibraryQuery()).Sheets.Single(one => one.Key == "pla-basic").Text }, "sheetId");
        screen.Sent(new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = "full" });
        screen.Sent(new SetBodyMassCommand { BodyId = body, Mass = "58", MassLow = "58", MassHigh = "58", State = "measured", Source = "Written for the test." });
        Turn(screen, body, degrees);
        screen.Press(SpaceBar.SpaceItem(Space.Check));
        screen.Frames(3);
        return screen;
    }

    // The block turns with the floor, about the vertical axis of its lowest face.
    private static void Turn(StartScreen screen, Guid body, double degrees)
    {
        var angle = degrees * Math.PI / 180;
        screen.Sent(new PlaceBodyCommand { BodyId = body, Qw = Math.Cos(angle / 2), Qx = 0, Qy = Math.Sin(angle / 2), Qz = 0, Dx = 30 * Math.Sin(angle), Dy = 0, Dz = 30 * Math.Cos(angle) });
    }

    private static void Lean(StartScreen screen, double degrees)
        => screen.Sent(new SetFloorCommand { Height = 0, NormalX = Math.Sin(degrees * Math.PI / 180), NormalY = 0, NormalZ = Math.Cos(degrees * Math.PI / 180), Surface = FloorRecord.UnknownSurface });

    private static void Tap(StartScreen screen, string item) => DriveToolTests.Press(screen, item, screen.Ui.Pieces.FloorTool.Column);

    private static void Says(StartScreen screen, Verdict word, double? margin)
    {
        Settle(screen);
        var answer = screen.Ui.Pieces.FloorTool.Shown.Answer!;
        Assert.True(word == answer.Lines[0].Verdict, string.Join("\n", answer.Lines.Where(line => line.Verdict != Verdict.Good).Select(line => $"{line.Verdict} {line.Name} | {line.Reason}")));
        if (margin is { } least)
            Assert.Equal(least, FloorWords.Margin(answer)!.Value, 2);
    }

    // The queries run off the thread of the frame.
    private static void Settle(StartScreen screen)
    {
        screen.Frames(2);
        for (var i = 0; i < 4000 && screen.Ui.Pieces.FloorTool.Shown.Running; i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.False(screen.Ui.Pieces.FloorTool.Shown.Running || screen.Ui.Pieces.FloorTool.Shown.Stopped);
        screen.Frames(2);
    }
}
