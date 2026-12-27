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

    private static Vector2 Place(StartScreen screen, Guid body)
    {
        var shift = screen.Posed?.TryGetValue(body, out var pose) == true ? pose.Shift : default;
        var at = screen.Placement(body);
        return screen.Place(at.Dx + shift.X, at.Dy + shift.Y, at.Dz + shift.Z);
    }

    private static Vector3 Of(Design.Contracts.Sketch.DatumPoint at) => new((float)at.X, (float)at.Y, (float)at.Z);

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
}
