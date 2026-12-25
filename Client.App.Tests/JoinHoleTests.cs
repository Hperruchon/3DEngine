using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;

namespace Client.App.Tests;

// Row B2.5 (TASK-0674): « Réunir » (union, cut, common part) and « Trou » in the window. The window sends the commands that
// the agent sends, by touch and by mouse.
[Collection(DearImGui.Collection)]
public sealed class JoinHoleTests
{
    [Theory]
    [InlineData(0, typeof(UnionCommand))]
    [InlineData(1, typeof(SubtractCommand))]
    [InlineData(2, typeof(IntersectCommand))]
    public async Task Each_Way_Of_A_Join_Is_Its_Command_And_Selects_The_Result(int way, Type command)
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var first = await Box(host, 10, 10, 2);
        var second = await Box(host, 4, 4, 4);
        var actions = new BodyActions(host.Session);
        actions.Select(first);

        Assert.Null(actions.Join(first, second, (JoinMode)way));

        var (live, last) = await host.Session.Read((document, _) => (document.Bodies.Select(body => body.Handle.Id).ToList(), document.Log[^1].Command));
        Assert.IsType(command, last);
        Assert.Equal(actions.Selection, Assert.Single(live));
    }

    // The tap gives a point of the tessellation, so the window puts it on the plane of the face, also on a part that moved.
    [Fact]
    public async Task A_Hole_Takes_The_Point_Of_The_Face_Of_A_Moved_Part()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var plate = await Box(host, 20, 20, 4);
        var moved = await host.Session.Apply(new TranslateCommand { BodyId = plate, Dx = 100, Dy = 50, Dz = 10 });
        Assert.True(moved.Outputs.TryGet<Guid>("bodyId", out var there));
        plate = there;
        var actions = new BodyActions(host.Session);
        actions.Select(plate);
        var query = await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = plate });
        Assert.True(query.Result is not null, query.Error?.Message);
        var face = query.Result.Faces.Single(one => one.Normal is { Z: > 0.5 });

        Assert.Null(actions.Hole(plate, face.Reference, (face.Point.X + 1, face.Point.Y + 1, face.Point.Z + 0.0004), 5, 0));

        var last = Assert.IsType<HoleCommand>(await host.Session.Read((document, _) => document.Log[^1].Command));
        Assert.Equal((face.Point.Z, 5d, (double?)null), (last.Z, last.Diameter, last.Depth));
    }

    // Touch on the phone and the mouse on the PC give the command of the agent: the same type and the same values.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public async Task A_Join_Is_A_Choice_And_One_Touch(int width, int height, bool phone)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
        await screen.Wait();
        screen.Select(screen.Lid);
        screen.Do(new JoinAction(screen.Lid));
        for (var i = 0; i < 3; i++)
            screen.Frame();
        // Row B2.6: the card is low, and its three ways are side by side.
        var card = screen.Ui.Pieces.FunctionTool.Rectangle!.Value;
        var ways = Enumerable.Range(0, 3).Select(index => screen.Ui.ItemRectangle(FunctionTool.Item(index))!.Value).ToList();
        Assert.True(card.W - card.Y <= 130f && card.X >= 0f && card.Z <= width, card.ToString());
        Assert.All(ways, way => Assert.True(way.Y == ways[0].Y && way.W - way.Y >= screen.Ui.LeastControlHeight - 1 && way.Z <= card.Z));
        screen.Press(FunctionTool.CrossItem);
        Assert.Null(screen.Ui.ItemRectangle(FunctionTool.Item(0)));
        screen.Do(new JoinAction(screen.Lid));
        screen.Press(FunctionTool.Item(1));
        screen.Press(FunctionTool.Item(0));

        Assert.True(screen.Tap(30, -5, 22));

        var last = Assert.IsType<UnionCommand>(screen.Log()[^1]);
        Assert.Equal(new UnionCommand { CommandId = last.CommandId, FirstBodyId = screen.Lid, SecondBodyId = screen.Button }, last);
    }

    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public async Task A_Hole_Is_One_Touch_And_Two_Values(int width, int height, bool phone)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
        await screen.Wait();
        screen.Select(screen.Button);
        screen.Do(new HoleAction(screen.Button));

        Assert.True(screen.Tap(30, -5, 22));
        screen.Press(WindowUi.PadItem("Apply"));

        var last = Assert.IsType<HoleCommand>(screen.Log()[^1]);
        Assert.Equal((screen.Button, 5d, (double?)null, 22d), (last.BodyId, last.Diameter, last.Depth, Math.Round(last.Z, 6)));
    }

    // The face and the point are those of the tap, so a part that moves under the pad takes no hole.
    [Fact]
    public async Task A_Part_That_Moves_Under_The_Pad_Takes_No_Hole()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        screen.Select(screen.Button);
        screen.Do(new HoleAction(screen.Button));
        Assert.True(screen.Tap(30, -5, 22));
        var count = screen.Log().Count;

        screen.Move(BodyPlacement.Identity with { Dx = 1 });
        screen.Press(WindowUi.PadItem("Apply"));

        Assert.Equal(count, screen.Log().Count);
    }

    // A choice in the list of the parts gives the other part too: a part inside another part takes no touch.
    [Fact]
    public async Task A_Choice_In_A_List_Gives_The_Other_Part()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        screen.Select(screen.Lid);
        screen.Do(new JoinAction(screen.Lid));

        screen.Do(new SelectBodyAction(screen.Button));

        var last = Assert.IsType<UnionCommand>(screen.Log()[^1]);
        Assert.Equal((screen.Lid, screen.Button), (last.FirstBodyId, last.SecondBodyId));
    }

    // The arm of a tool does not wait behind another part or behind a sketch.
    [Fact]
    public async Task A_Hole_That_Waits_Ends_With_Its_Part_And_At_A_Sketch()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        var count = screen.Log().Count;
        screen.Select(screen.Button);
        screen.Do(new HoleAction(screen.Button));
        screen.Select(screen.Lid);
        screen.Frame();
        Assert.Null(screen.Line.Text);
        screen.Select(screen.Button);
        Assert.False(screen.Tap(30, -5, 22));
        Assert.Null(screen.Ui.ItemRectangle(WindowUi.PadItem("Apply")));

        var arm = new FaceArm();
        arm.Panel(new SketchOnFaceAction(), false);
        arm.Panel(new HoleAction(screen.Button), false);
        Assert.False(arm.Armed);
        Assert.Equal(count, screen.Log().Count);
    }

    // Row B2.6: one touch of a face and three values give the ribs. The direction is in the frame of a part that turned.
    [Theory]
    [InlineData(1440, 900, false, false)]
    [InlineData(384, 823, true, false)]
    [InlineData(1440, 900, false, true)]
    public async Task Ribs_Are_One_Touch_And_Three_Values(int width, int height, bool phone, bool turned)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
        await screen.Wait();
        if (turned)
        {
            // A quarter turn as a quaternion that is not of length one, which PlaceBody keeps.
            await screen.Send(new PlaceBodyCommand { BodyId = screen.Lid, Qw = 1, Qx = 0, Qy = 0, Qz = 1, Dx = 6.6, Dy = -56.6, Dz = 0 });
            screen.Move(new BodyPlacement(1, 0, 0, 1, 6.6, -56.6, 0));
        }

        screen.Select(screen.Lid);
        screen.Do(new HoleAction(screen.Lid, true));
        // The turn keeps the centre of the lid, because the scene of this test takes a touch with no placement.
        Assert.True(screen.Tap(45, -25, 14));
        Assert.True(screen.Line.Text is null, screen.Line.Text);
        screen.Press(WindowUi.PadItem("Apply"));

        var last = Assert.IsType<RepeatShapeCommand>(screen.Log()[^1]);
        Assert.Equal((screen.Lid, 2d, 2d, (double?)10d), (last.BodyId, last.Width, last.Height, last.Pitch));
        Assert.Equal((1d, 0d), (Math.Round(Math.Abs(last.DirectionX) / Math.Abs(last.DirectionX + last.DirectionY + last.DirectionZ), 9), Math.Round(last.DirectionY, 9)));
        Assert.StartsWith("Ribs made", screen.Line.Text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Sketch_Closes_The_Pad_Of_The_Ribs(bool byTap)
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        screen.Select(screen.Lid);
        screen.Do(new HoleAction(screen.Lid, true));
        Assert.True(screen.Tap(45, -25, 14));
        if (byTap)
        {
            screen.Ui.FaceArm.Panel(new SketchOnFaceAction(), false);
            Assert.True(screen.Tap(45, -25, 14));
            Assert.True(screen.Line.Text is null, screen.Line.Text);
        }
        else
        {
            screen.Do(new NewSketchAction(Guid.NewGuid()));
        }

        Assert.Null(screen.Ui.ItemRectangle(WindowUi.PadItem("Apply")));
    }

    [VulkanImageFact]
    public async Task The_Join_And_The_Hole_Have_Their_Pictures()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in new[] { (1440u, 900u, false), (384u, 823u, true) })
        {
            using var screen = await FitScreen.Open(width, height, phone);
            await screen.Wait();
            screen.Ui.Pieces.SpaceBar.Go(Space.Draw);
            screen.Select(screen.Button);
            screen.Do(new JoinAction(screen.Button));
            screen.Picture(device, "join");
            screen.Do(new HoleAction(screen.Button));
            Assert.True(screen.Tap(30, -5, 22));
            screen.Picture(device, "hole");
            screen.Escape();
            screen.Do(new HoleAction(screen.Button, true));
            screen.Picture(device, "ribs-face");
            screen.Do(new CloseHomeAction());
            Assert.True(screen.Tap(30, -1, 22));
            screen.Picture(device, "ribs");
        }
    }

    private static async Task<Guid> Box(LocalSessionHost host, double x, double y, double z)
    {
        var result = await host.Session.Apply(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var id));
        return id;
    }
}
