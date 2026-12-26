using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts.Sketch;
using Design.Contracts.View;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B7.13 (TASK-0695, ADR-0317): the tool « Caméra et lumière », with the mouse and by touch.
[Collection(DearImGui.Collection)]
public sealed class CameraAndLightTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("b713-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // By hand: a lens or no perspective, a light, a name, « Garder ». The project that opens again gives the same picture.
    [Theory]
    [InlineData(false, 1440, 900, false)]
    [InlineData(false, 1440, 900, true)]
    [InlineData(true, 384, 823, false)]
    [InlineData(true, 360, 640, true)]
    public void A_Kept_View_Gives_The_Same_Picture_After_Open(bool phone, uint width, uint height, bool flat) => TestLanguage.In("fr", () =>
    {
        var path = Path.Combine(_folder, "vue.3de");
        (Matrix4x4 View, Matrix4x4 Projection, SunLight Light) Picture(StartScreen of) => (of.Camera.View(), of.Camera.Projection((float)of.Width / of.Height), of.Ui.Pieces.CameraAndLight.Light);
        (Matrix4x4, Matrix4x4, SunLight) kept;
        using (var screen = Shown(phone, width, height, path))
        {
            var first = Picture(screen).Projection;
            screen.Press(flat ? CameraAndLight.FlatItem : CameraAndLight.LensItem);
            Assert.NotEqual(first, Picture(screen).Projection);
            Assert.Equal(flat, screen.Camera.NoPerspective);
            screen.Press(CameraAndLight.LightItem);
            screen.Press(CameraAndLight.ReadyItem(1));
            Pull(screen, new(30, 20));
            Assert.NotEqual(SunLight.Photo.Toward, screen.Ui.Pieces.CameraAndLight.Light.Toward);
            screen.Press(CameraAndLight.CameraItem);
            screen.Press(CameraAndLight.NameItem);
            screen.Frame(new TextSample("De côté", 0));
            screen.Press(CameraAndLight.KeepItem);
            kept = Picture(screen);
            Assert.Equal("De côté", Assert.Single(Views(screen)).Name);
        }

        using var again = new StartScreen(phone, path);
        again.Size(width, height);
        again.Frames(2);
        OpenTool(again, phone);
        Assert.NotEqual(kept, Picture(again));
        again.Press(CameraAndLight.ViewItem(0));
        Assert.Equal(kept, Picture(again));
    });

    // The assistant sends the command, and its view stands in the list. The person taps it, gives it another name, and removes it.
    [Fact]
    public void A_View_Of_The_Assistant_Is_In_The_List() => TestLanguage.In("fr", () =>
    {
        using var screen = Shown(phone: true, 384, 823);
        var view = new SavedViewRecord(Guid.Empty, "Dessus", new(50, 30, 400), new(50, 30, 0), new(0, 1, 0), null, 150, new(0, 0, 1), 1, 0);
        screen.Sent(new AddSavedViewCommand { View = view }, "savedViewId");
        screen.Frames(2);
        screen.Press(CameraAndLight.ViewItem(0));
        Assert.True(screen.Camera.NoPerspective);
        Assert.Equal((0, 0, -1), Rounded(screen.Camera.Axes().Forward));
        Assert.Equal(150, screen.Camera.ShortSide(384f / 823f), 3);
        Assert.Equal(new Vector3(0, 0, 1), screen.Ui.Pieces.CameraAndLight.Light.Toward);
        screen.Press(CameraAndLight.NameItem);
        screen.Frame(new TextSample(" 2", 0));
        screen.Frames(2);
        screen.Press(CameraAndLight.RenameItem);
        Assert.StartsWith("Dessus", Assert.Single(Views(screen)).Name, StringComparison.Ordinal);
        Assert.NotEqual("Dessus", Views(screen)[0].Name);
        screen.Press(CameraAndLight.RemoveItem);
        Assert.Empty(Views(screen));
        screen.Do(new UndoAction());
        Assert.Single(Views(screen));
    });

    // The sun turns with the pull, goes behind the part past the edge of its ball, and never under the floor. No project keeps the light in the hand.
    [VulkanImageFact]
    public void The_Tool_Shows_On_Each_Window() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (phone, width, height) in new[] { (false, 1440u, 900u), (true, 384u, 823u), (true, 360u, 640u) })
        {
            using var screen = Shown(phone, width, height);
            var steps = screen.Log().Count;
            screen.Picture(device, "camera-none");
            screen.Press(CameraAndLight.KeepItem);
            screen.Press(CameraAndLight.FlatItem);
            screen.Picture(device, "camera-views");
            screen.Press(CameraAndLight.LightItem);
            screen.Press(CameraAndLight.ReadyItem(2));
            foreach (var pull in new Vector2[] { new(400, 0), new(-900, 300), new(0, 900) })
            {
                Pull(screen, pull);
                var toward = Vector3.Normalize(screen.Ui.Pieces.CameraAndLight.Light.Toward);
                Assert.InRange(toward.Z, 0.1f, 1f);
            }

            screen.Press(CameraAndLight.ReadyItem(1));
            screen.Picture(device, "camera-light");
            Assert.Equal(steps + 1, screen.Log().Count);
            screen.Press(CameraAndLight.CloseItem);
            Assert.Null(screen.Ui.Pieces.CameraAndLight.Rectangle);
        }
    });

    private static StartScreen Shown(bool phone, uint width, uint height, string? file = null)
    {
        var screen = new StartScreen(phone);
        if (file is not null)
            Design.Core.Persistence.DocumentFile.Create(screen.Session, file);
        screen.Size(width, height);
        screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId");
        screen.Frames(2);
        screen.Do(new FrameAction());
        OpenTool(screen, phone);
        screen.Frames(2);
        return screen;
    }

    private static void OpenTool(StartScreen screen, bool phone)
    {
        screen.Do(new CameraLightAction());
        Assert.NotNull(screen.Ui.Pieces.CameraAndLight.Rectangle);
    }

    private static void Pull(StartScreen screen, Vector2 by)
    {
        var sun = screen.Ui.ItemRectangle(CameraAndLight.SunItem)!.Value;
        var from = new Vector2(sun.X + sun.Z, sun.Y + sun.W) / 2f;
        screen.Finger(PointerPhase.Down, from);
        screen.Finger(PointerPhase.Move, from + (by / 2f));
        screen.Finger(PointerPhase.Move, from + by);
        screen.Finger(PointerPhase.Up, from + by);
        screen.Frames(3);
    }

    private static IReadOnlyList<SavedViewRecord> Views(StartScreen screen) => screen.Query<SavedViewsInfo>(new GetSavedViewsQuery()).Views;

    private static (double, double, double) Rounded((double X, double Y, double Z) d) => (Math.Round(d.X, 6), Math.Round(d.Y, 6), Math.Round(d.Z, 6));
}
