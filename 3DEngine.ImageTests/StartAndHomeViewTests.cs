using System.Numerics;
using Engine.Contracts;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0222 (phase R48, TASK-0532): the control of the home screen is "Start", the net of the views has the home view, the
// view of a new document, and the home screen that "Start" opens goes back to the document. ADR-0222 names this file in its
// enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class StartAndHomeViewTests
{
    private static void Step(DesktopUi ui, Vector2 display, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display, Vector2.One, [], null, null);
    }

    private static void Tap(DesktopUi ui, Vector2 display, string item)
    {
        var rectangle = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
        var (x, y) = ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
        Step(ui, display, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, display, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Up, 0));
        Step(ui, display);
        Step(ui, display);
    }

    // ADR-0222 item 1: a portrait display shows "Start" beside "Frame", and no control or command has the word "Home" for the
    // home screen. The command line holds "Start" and "Home view".
    [Fact]
    public void The_Control_Of_The_Home_Screen_Is_Start()
    {
        var portrait = new Vector2(390, 844);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        Step(ui, portrait);
        Step(ui, portrait);
        Assert.NotNull(ui.ItemRectangle(DesktopUi.StartLabel));
        Assert.Null(ui.ItemRectangle("Home"));

        ui.TakeActions();
        Tap(ui, portrait, DesktopUi.StartLabel);
        Assert.Equal([new HomeAction()], ui.TakeActions());

        var commands = ui.Commands([], null);
        Assert.DoesNotContain(commands, command => command.Name == "Home");
        commands.Single(command => command.Name == DesktopUi.StartLabel).Run();
        commands.Single(command => command.Name == DesktopUi.HomeViewCommand).Run();
        Assert.Equal([new HomeAction(), new HomeViewAction()], ui.TakeActions());
    }

    // ADR-0222 item 3: the home screen that "Start" opens has "Back to the document" first, and a tap gives the way back. The
    // home screen at the start of the program has no document behind it, and no way back.
    [Fact]
    public void The_Home_Screen_Of_Start_Goes_Back_To_The_Document()
    {
        var display = new Vector2(1280, 720);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        ui.ShowHome(["bracket"]);
        Step(ui, display);
        Step(ui, display);
        Assert.Null(ui.ItemRectangle(DesktopUi.BackToDocumentLabel));

        ui.ShowHome(["bracket"], back: true);
        Step(ui, display);
        Step(ui, display);
        var back = ui.ItemRectangle(DesktopUi.BackToDocumentLabel) ?? throw new InvalidOperationException("No way back.");
        var open = ui.ItemRectangle(DesktopUi.OpenProjectLabel) ?? throw new InvalidOperationException("No Open project.");
        Assert.True(back.W <= open.Y, $"The way back {back} is not above Open project {open}.");
        Assert.True(back.W - back.Y >= DesktopUi.MinimumControlHeight, $"The way back is {back.W - back.Y} pixels high.");

        ui.TakeActions();
        Tap(ui, display, DesktopUi.BackToDocumentLabel);
        Assert.Equal([new CloseHomeAction()], ui.TakeActions());

        ui.ShowHome(null);
        ui.ShowHome(["bracket"]);
        Step(ui, display);
        Step(ui, display);
        Assert.Null(ui.ItemRectangle(DesktopUi.BackToDocumentLabel));
    }

    // ADR-0222 item 3 (TASK-0611): a new engine of the same files, as the phone makes after a destroy of its activity, shows
    // the way back when "Start" opened the home screen; the home screen of the first start shows none. Until TASK-0611 the new
    // engine showed the home screen of a start (step 13 of the test sheet of the phone, 2026-12-19).
    [Fact]
    public void The_Home_Screen_Of_Start_Keeps_Its_Way_Back_In_A_New_Engine()
    {
        var display = new Vector2(390, 844);
        var files = new PhoneFiles();
        using (var first = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre))
        {
            NativeThreeDEngine.ShowStartHome(first, files);
            Step(first, display);
            Step(first, display);
            Assert.Null(first.ItemRectangle(DesktopUi.BackToDocumentLabel));
        }

        files.HomeBack = true;
        using var again = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        NativeThreeDEngine.ShowStartHome(again, files);
        Step(again, display);
        Step(again, display);
        Assert.NotNull(again.ItemRectangle(DesktopUi.BackToDocumentLabel));
    }

    // ADR-0222 item 2: the home view leaves a flat view and gives the yaw and the pitch of the camera of a new document.
    [Theory]
    [InlineData(FlatView.Front)]
    [InlineData(FlatView.Top)]
    [InlineData(null)]
    public void The_Home_View_Is_The_View_Of_A_New_Document(FlatView? before)
    {
        var start = SessionScene.Create().Cameras.Single();
        var camera = new Camera { YawDegrees = 20, PitchDegrees = -10, ZUp = true };
        if (before is { } view)
            camera.ShowFlat(view);

        SessionScene.ShowHomeView(camera);

        Assert.Null(camera.Flat);
        Assert.Equal(start.YawDegrees, camera.YawDegrees);
        Assert.Equal(start.PitchDegrees, camera.PitchDegrees);
        Assert.Equal((135.0, 30.0), (camera.YawDegrees, camera.PitchDegrees));
    }
}
