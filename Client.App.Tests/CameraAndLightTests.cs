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
    // Row B7.14 (TASK-0698, ADR-0852): the carriage of the linear axis plays and keeps its place on the screen, from « Suivre » and again from the kept view.
    [Theory]
    [InlineData(false, 1440, 900)]
    [InlineData(true, 384, 823)]
    [InlineData(true, 360, 640)]
    public void A_View_Follows_The_Carriage_That_Plays(bool phone, uint width, uint height) => TestLanguage.In("fr", () =>
    {
        using var screen = Following(width, height, phone, out var body);
        var bar = screen.Ui.Pieces.PlayBar;
        var rest = Place(screen, body);
        Assert.InRange(Plays(screen, body, rest), 0f, 2f);

        // A view that is kept in the middle of the way is for the part at rest, as the first one, and it does not stop the motion.
        Halfway(screen, body);
        Change(screen, () => screen.Do(new KeepViewAction(null, "Milieu")));
        Assert.InRange(screen.Posed![body].Shift.Length(), 20f, 89f);
        var views = Views(screen);
        Assert.Equal([body, body], views.Select(view => view.FollowsBodyId));
        Assert.InRange(Vector3.Distance(Of(views[0].Target), Of(views[1].Target)), 0f, 0.01f);

        // With no follow the same motion takes the part away. The view that follows, opened in the middle of the way, has the part where it is at rest.
        bar.Go(0);
        screen.Frames(3);
        // The answer that ends now does not come over the buttons of the camera on a phone.
        screen.SettleMotion();
        Assert.True(!phone || screen.Ui.Pieces.AnswerCard.Rectangle is null);
        screen.Press(CameraAndLight.FollowItem);
        Assert.InRange(Plays(screen, body, rest), 20f, 5000f);
        Halfway(screen, body);
        screen.Do(new ShowViewAction(views[0].Id));
        screen.Frames(3);
        var middle = Place(screen, body);
        bar.Go(0);
        screen.Frames(3);
        Assert.InRange(Vector2.Distance(middle, Place(screen, body)), 0f, 2f);

        // The part leaves in the middle of its way: one sentence, and the view stays where it is. The part that an undo brings back is at its place again.
        Halfway(screen, body);
        var target = screen.Camera.Target;
        Change(screen, () => screen.Send(new RemoveBodyCommand { BodyId = body }));
        screen.Frames(3);
        Assert.Equal("La pièce suivie n’est plus dans le projet. La vue reste en place.", screen.Line.Text);
        Assert.Equal(target, screen.Camera.Target);
        screen.Line.Text = "";
        screen.Frames(3);
        Assert.Equal("", screen.Line.Text);
        Change(screen, () => screen.Do(new UndoAction()));
        bar.Go(0);
        screen.Frames(3);
        Assert.InRange(Vector3.Distance(Of(views[0].Target), new Vector3((float)screen.Camera.Target.X, (float)screen.Camera.Target.Y, (float)screen.Camera.Target.Z)), 0f, 0.01f);
        Halfway(screen, body);
        Assert.InRange(Vector2.Distance(middle, Place(screen, body)), 0f, 2f);

        // A view that is replaced after its part left follows no part, and the window says it.
        Change(screen, () => screen.Send(new RemoveBodyCommand { BodyId = body }));
        screen.Frames(3);
        screen.Do(new KeepViewAction(views[0].Id, "Seule"));
        Assert.Null(Views(screen)[0].FollowsBodyId);
        Assert.StartsWith("La vue « Seule » ne suit plus de pièce", screen.Line.Text.Replace('\u00A0', ' '), StringComparison.Ordinal);
    });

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
            using var moves = Following(width, height, phone, out var body);
            Plays(moves, body, default);
            moves.Picture(device, "camera-follow");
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

    private static StartScreen Following(uint width, uint height, bool phone, out Guid body)
    {
        var screen = OrdersToolTests.Open(width, height, phone, out _, out body);
        OrdersToolTests.Type(screen, "Chariot va à 90 mm en 0,3 s");
        Until(screen, () => screen.Ui.Pieces.OrdersTool.Motion?.Rows.Count > 0);
        OrdersToolTests.Press(screen, OrdersTool.CloseItem);
        screen.Actions.Select(body);
        OpenTool(screen, phone);
        screen.Frames(2);
        screen.Press(CameraAndLight.FollowItem);
        Change(screen, () => screen.Press(CameraAndLight.KeepItem));
        return screen;
    }

    // The longest way of the part from its place on the screen while the motion plays.
    private static float Plays(StartScreen screen, Guid body, Vector2 rest)
    {
        var bar = screen.Ui.Pieces.PlayBar;
        var far = 0f;
        bar.Run();
        for (var i = 0; i < 60 && bar.Playing; i++)
        {
            screen.Frame();
            far = MathF.Max(far, Vector2.Distance(rest, Place(screen, body)));
        }

        Assert.InRange(screen.Posed![body].Shift.Length(), 80f, 100f);
        return far;
    }

    // A change of the project reads the motion again beside the window. On a loaded PC that takes more than some frames.
    private static void Change(StartScreen screen, Action change)
    {
        var before = screen.Ui.Pieces.OrdersTool.Motion;
        change();
        Until(screen, () => !ReferenceEquals(before, screen.Ui.Pieces.OrdersTool.Motion));
    }

    private static void Until(StartScreen screen, Func<bool> ready)
    {
        for (var i = 0; i < 2000 && !ready(); i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.True(ready());
    }

    private static void Halfway(StartScreen screen, Guid body)
    {
        screen.Ui.Pieces.PlayBar.Go(0.2);
        screen.Frames(3);
        Assert.InRange(screen.Posed![body].Shift.Length(), 20f, 89f);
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

    private static (double, double, double) Rounded((double X, double Y, double Z) d) => (Math.Round(d.X, 6), Math.Round(d.Y, 6), Math.Round(d.Z, 6));
}
