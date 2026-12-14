using System.Numerics;
using System.Text.Json;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0232 (phase R38a, TASK-0544): the constraints in the view. The record says "as placed"; the structure view is a tree of the
// joints with the words of each constraint; the marks of the kinds, the outline of each parent face and the arrows of the free
// motions of a selected body; and the switch "Constraints". ADR-0232 names this file in its enforced-by field.
//
// The scene: a side of 40 x 30 x 10 at the origin; a board of 20 x 10 x 6 on the face "+x" of the side by a planar joint; and a
// block of 4 x 4 x 4 fixed as placed to the face "+z" of the board.
[Collection(DearImGui.Collection)]
public sealed class ConstraintViewTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x = 0, double y = 0, double z = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        if (x != 0 || y != 0 || z != 0)
            await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = z });
        return box;
    }

    private sealed record Scene(LocalSessionHost Host, Guid Side, Guid Board, Guid Block, Guid Planar, Guid Fixed) : IDisposable
    {
        public void Dispose() => Host.Dispose();
    }

    private static async Task<Scene> Built()
    {
        var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var side = await Box(session, 40, 30, 10);
        var board = await Box(session, 20, 10, 6, 60, 0, 0);
        var block = await Box(session, 4, 4, 4, 60, 0, 30);
        await Applied(session, new PlaceBodyCommand { BodyId = board, Qw = Math.Sqrt(0.5), Qx = 0, Qy = Math.Sqrt(0.5), Qz = 0, Dx = 60, Dy = 2, Dz = 1 });
        var planar = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Planar, ParentBodyId = side, ParentFeatureId = side, ParentElement = "+x",
            ChildBodyId = board, ChildFeatureId = board, ChildElement = "-z",
        }), "jointId");
        var held = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = board, ParentFeatureId = board, ParentElement = "+z", ChildBodyId = block, AsPlaced = true,
        }), "jointId");
        return new Scene(host, side, board, block, planar, held);
    }

    private static Task<IReadOnlyList<JointRecord>> Joints(DocumentSession session)
        => session.Read<IReadOnlyList<JointRecord>>((document, _) => [.. document.Joints]);

    private static Task<Dictionary<Guid, BodyPlacement>> Placed(DocumentSession session)
        => session.Read((document, _) => document.Bodies.ToDictionary(body => body.Handle.Id, Placements.Of));

    private static IReadOnlyList<LiveBody> Live(Scene scene, bool blockVisible = true) =>
    [
        new(scene.Side, "Box", "Side", true),
        new(scene.Board, "Box", "Board", true),
        new(scene.Block, "Box", "Block", blockVisible),
    ];

    private static Camera Seen()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, FarPlane = 5000f };
        camera.Frame((-20, -15, -5), (40, 15, 15), 1280f / 720f);
        return camera;
    }

    // Item 1: a joint as placed says so in its record and in its events, and the window reads it; another joint does not, and its
    // record keeps the bytes of a record of before R38a.
    [Fact]
    public async Task A_Joint_As_Placed_Says_So_In_Its_Record()
    {
        using var scene = await Built();
        var joints = await Joints(scene.Host.Session);
        Assert.False(joints.Single(joint => joint.Id == scene.Planar).AsPlaced);
        Assert.True(joints.Single(joint => joint.Id == scene.Fixed).AsPlaced);
        Assert.DoesNotContain("AsPlaced", JsonSerializer.Serialize(joints.Single(joint => joint.Id == scene.Planar)), StringComparison.Ordinal);
        Assert.Contains("\"AsPlaced\":true", JsonSerializer.Serialize(joints.Single(joint => joint.Id == scene.Fixed)), StringComparison.Ordinal);

        using var live = new SessionJoints(scene.Host);
        Assert.True(live.Live.Single(joint => joint.Id == scene.Fixed).AsPlaced);
        var block = await Box(scene.Host.Session, 2, 2, 2, 90, 0, 0);
        var later = Output(await Applied(scene.Host.Session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = scene.Side, ParentFeatureId = scene.Side, ParentElement = "+z", ChildBodyId = block, AsPlaced = true,
        }), "jointId");
        live.Apply();
        Assert.True(live.Live.Single(joint => joint.Id == later).AsPlaced);
        Assert.True(live.Changes > 0);
    }

    // Items 2 and 3: each body comes under the body that holds it, with the kind, "as placed" and its free motions; a body that no
    // joint holds has no words, and a joint whose parent is not live holds nothing.
    [Fact]
    public async Task The_Tree_Puts_Each_Body_Under_Its_Holder_With_Its_Words()
    {
        using var scene = await Built();
        var joints = await Joints(scene.Host.Session);
        // The block was created before the board was held, so the order of the bodies puts it second.
        var rows = ConstraintTree.Of(joints, [Live(scene)[0], Live(scene)[2], Live(scene)[1]]);
        Assert.Equal([(scene.Side, 0), (scene.Board, 1), (scene.Block, 2)], rows.Select(row => (row.Body, row.Depth)));
        Assert.Null(rows[0].Tag);
        Assert.Equal("planar · 2 moves, 1 turn", rows[1].Tag);
        Assert.Equal("fixed, as placed · 2 moves, 1 turn", rows[2].Tag);

        var noSide = ConstraintTree.Of(joints, Live(scene).Skip(1).ToList());
        Assert.Equal([(scene.Board, 0, (string?)null), (scene.Block, 1, "fixed, as placed · no free motion")], noSide.Select(row => (row.Body, row.Depth, row.Tag)));
        Assert.Equal("1 move", ConstraintTree.Motions(1, 0));
        Assert.Equal("2 turns", ConstraintTree.Motions(0, 2));
    }

    // ADR-0237 item 4 (phase P11d2, TASK-0550, the answer Q3 B of 2026-12-13): a body with several parent joints shows their count,
    // and, with the free motions of the query, the count of the joints that fail. A face of a box at x = 89 cannot hold the face
    // "+z" of the board, which is parallel to the face of the side at x = 26.
    [Fact]
    public async Task The_Tree_Shows_The_Constraints_That_Fail()
    {
        using var scene = await Built();
        var right = await Box(scene.Host.Session, 2, 2, 2, 90, 0, 0);
        var check = Output(await Applied(scene.Host.Session, new AddJointCommand
        {
            Kind = JointRecord.Planar, ParentBodyId = right, ParentFeatureId = right, ParentElement = "-x", ChildBodyId = scene.Board, ChildFeatureId = scene.Board, ChildElement = "+z",
        }), "jointId");
        var joints = await Joints(scene.Host.Session);
        var motions = (await scene.Host.Session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!;
        // ADR-0240 item 5 (phase R38b1, TASK-0553): a planar constraint that fails also gives how far its face is.
        var failed = motions.Bodies.Single(body => body.BodyId == scene.Board).Constraints[^1];
        Assert.Equal((check, ConstraintStates.Fails), (failed.JointId, failed.State));
        Assert.NotNull(failed.Miss);
        var live = Live(scene).Append(new LiveBody(right, "box", null, true)).ToList();

        Assert.Equal("planar, 2 constraints · 2 moves, 1 turn", ConstraintTree.Of(joints, live).Single(row => row.Body == scene.Board).Tag);
        Assert.Equal("planar, 2 constraints, 1 fails · 2 moves, 1 turn", ConstraintTree.Of(joints, live, null, motions).Single(row => row.Body == scene.Board).Tag);
    }

    // Item 2: the structure view draws the rows of the tree, with the indent and the words.
    [Fact]
    public async Task The_Structure_View_Draws_The_Tree()
    {
        using var scene = await Built();
        var bodies = Live(scene);
        var display = new Vector2(1280, 720);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        ui.OpenStructure();
        ui.ShowConstraints(ConstraintTree.Of(await Joints(scene.Host.Session), bodies), null);
        for (var i = 0; i < 3; i++)
            ui.Frame(1f / 60f, display, Vector2.One, bodies, null, null);
        Assert.Equal([(scene.Side, 0, (string?)null), (scene.Board, 1, "planar · 2 moves, 1 turn"), (scene.Block, 2, "fixed, as placed · 2 moves, 1 turn")], ui.StructureRows);
        // One step of indent for each level.
        var lefts = ui.StructureLefts;
        Assert.True(lefts[1] - lefts[0] > 8f && Math.Abs((lefts[2] - lefts[1]) - (lefts[1] - lefts[0])) < 0.5f, $"The names start at {string.Join(", ", lefts)}.");
    }

    // Item 4: each held body gets the symbol of its kind at its child connector, hollow for a joint as placed; each parent face
    // gets its outline; the root gets no mark; a hidden body gets no mark.
    [Fact]
    public async Task Each_Held_Body_Gets_The_Mark_Of_Its_Kind()
    {
        using var scene = await Built();
        var joints = await Joints(scene.Host.Session);
        var placed = await Placed(scene.Host.Session);
        var read = await ConstraintMarks.Read(scene.Host.Session, joints);
        Assert.Equal(2, read.ParentFaces.Count);
        Assert.NotNull(read.Motions);

        var picture = ConstraintMarks.Layout(Seen(), 1280, 720, joints, Live(scene), id => placed[id], read, null);
        Assert.Equal([(scene.Planar, ConstraintMarks.Symbol.Flat, false), (scene.Fixed, ConstraintMarks.Symbol.Square, true)],
            picture.Marks.Select(mark => (mark.Joint, mark.Symbol, mark.Hollow)));
        Assert.NotEmpty(picture.Outlines);
        Assert.Empty(picture.Axes);
        Assert.Empty(picture.Arrows);

        var hidden = ConstraintMarks.Layout(Seen(), 1280, 720, joints, Live(scene, blockVisible: false), id => placed[id], read, null);
        Assert.Equal([scene.Planar], hidden.Marks.Select(mark => mark.Joint));
        Assert.Equal(ConstraintMarks.Symbol.Circle, ConstraintMarks.SymbolOf(JointRecord.Pivot));
        Assert.Equal(ConstraintMarks.Symbol.DoubleArrow, ConstraintMarks.SymbolOf(JointRecord.Slider));
    }

    // Item 4: the mark of the planar board lies at the connector of its face "-z", on the face "+x" of the side (x = 20).
    [Fact]
    public async Task The_Mark_Is_At_The_Child_Connector()
    {
        using var scene = await Built();
        var joints = await Joints(scene.Host.Session);
        var placed = await Placed(scene.Host.Session);
        var picture = ConstraintMarks.Layout(Seen(), 1280, 720, joints, Live(scene), id => placed[id], null, null);
        var mark = picture.Marks.Single(item => item.Joint == scene.Planar);
        var (x, y, z) = Placements.Apply(placed[scene.Board], 0, 0, -3);
        Assert.Equal(20, x, 9);
        var expected = SketchOverlay.Segment(Seen(), 1280, 720, (x, y, z), (x, y, z))!.Value.A;
        Assert.True(Vector2.Distance(expected, mark.At) < 0.5f, $"The mark is at {mark.At}, not at {expected}.");
    }

    // Item 4: a selected body shows an arrow for each of its free motions: two moves with two heads and one turn.
    [Fact]
    public async Task A_Selected_Body_Shows_Its_Free_Motions()
    {
        using var scene = await Built();
        var joints = await Joints(scene.Host.Session);
        var placed = await Placed(scene.Host.Session);
        var read = await ConstraintMarks.Read(scene.Host.Session, joints);
        var picture = ConstraintMarks.Layout(Seen(), 1280, 720, joints, Live(scene), id => placed[id], read, scene.Board);
        Assert.Equal([false, false, true], picture.Arrows.Select(arrow => arrow.Turn));
        Assert.All(picture.Arrows, arrow => Assert.Equal(scene.Planar, arrow.Joint));
        Assert.All(picture.Arrows.Where(arrow => !arrow.Turn), arrow => Assert.Equal(2 * ConstraintMarks.MoveHalf, Vector2.Distance(arrow.Path[0], arrow.Path[^1]), 0.01f));
        Assert.True(picture.Arrows[2].Path.Count >= 10);
        Assert.Empty(ConstraintMarks.Layout(Seen(), 1280, 720, joints, Live(scene), id => placed[id], read, scene.Side).Arrows);
    }

    // Item 4: a frame connector, from a datum or from numbers, gets three short axes in place of the outline of a face.
    [Fact]
    public async Task A_Frame_Connector_Gets_Three_Axes()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var side = await Box(session, 40, 30, 10);
        var block = await Box(session, 4, 4, 4, 0, 0, 20);
        await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = side, ParentMesh = "frame",
            ParentX1 = 0, ParentY1 = 0, ParentZ1 = 5, ParentX2 = 0, ParentY2 = 0, ParentZ2 = 1, ParentX3 = 1, ParentY3 = 0, ParentZ3 = 5,
            ChildBodyId = block, AsPlaced = true,
        });
        var joints = await Joints(session);
        var placed = await Placed(session);
        IReadOnlyList<LiveBody> live = [new(side, "Box", "Side", true), new(block, "Box", "Block", true)];
        var picture = ConstraintMarks.Layout(Seen(), 1280, 720, joints, live, id => placed[id], await ConstraintMarks.Read(session, joints), null);
        Assert.Equal(3, picture.Axes.Count);
        Assert.All(picture.Axes, axis => Assert.Equal(ConstraintMarks.AxisLength, Vector2.Distance(axis.A, axis.B), 0.01f));
        Assert.Empty(picture.Outlines);
    }

    // Item 5: the switch "Constraints" is in the fifth row of a portrait net and at the right of "Lines" in a landscape net, fits
    // its cell, starts on, and a tap turns the marks off and closes the net.
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(360, 640)]
    [InlineData(640, 360)]
    public async Task The_Switch_Hides_The_Marks(int width, int height)
    {
        using var scene = await Built();
        var joints = await Joints(scene.Host.Session);
        var placed = await Placed(scene.Host.Session);
        var display = new Vector2(width, height);
        var bodies = Live(scene);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        void Step(params InputSample[] frame)
        {
            ui.Route(frame);
            ui.ShowConstraints(ConstraintTree.Of(joints, bodies), ConstraintMarks.Layout(Seen(), width, height, joints, bodies, id => placed[id], null, null));
            ui.Frame(1f / 60f, display, Vector2.One, bodies, null, null);
        }

        for (var i = 0; i < 3; i++)
            Step();
        Assert.True(ui.ConstraintMarksOn);
        Assert.True(ui.ConstraintMarksDrawn);
        ui.OpenViews();
        Step();
        Step();
        var cell = ui.ItemRectangle(DesktopUi.ConstraintsItem) ?? throw new InvalidOperationException("No switch Constraints.");
        var lines = ui.ItemRectangle(DesktopUi.LinesItem) ?? throw new InvalidOperationException("No switch Lines.");
        if (width < height)
            Assert.True(cell.Y > lines.W, $"The switch at {cell} is not under the row of Lines at {lines}.");
        else
            Assert.True(cell.X > lines.Z && Math.Abs(cell.Y - lines.Y) < 0.5f, $"The switch at {cell} is not at the right of Lines at {lines}.");
        Assert.True(cell.X >= 0f && cell.Z <= display.X && cell.Y >= 0f && cell.W <= display.Y, $"The switch at {cell} is outside the display {display}.");
        Assert.True(ui.ViewCellNeed(DesktopUi.ConstraintsLabel) <= cell.Z - cell.X, $"Constraints needs {ui.ViewCellNeed(DesktopUi.ConstraintsLabel)} in a cell of {cell.Z - cell.X}.");

        var at = new Vector2((cell.X + cell.Z) / 2f, (cell.Y + cell.W) / 2f);
        Step(new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Step(new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Step();
        Assert.False(ui.ConstraintMarksOn);
        Assert.False(ui.ConstraintMarksDrawn);
        Assert.False(ui.ViewsOpen);
    }

    // Item 4: the scene is read one time for each key, and the last scene stays while a new read runs.
    [Fact]
    public async Task The_Scene_Is_Read_One_Time_For_Each_Key()
    {
        var cache = new ConstraintSceneCache();
        var gate = new TaskCompletionSource<ConstraintScene>();
        Assert.Null(cache.Read("1:0", () => gate.Task));
        Assert.Null(cache.Read("1:0", () => throw new InvalidOperationException("A second read of one key.")));
        gate.SetResult(ConstraintScene.Empty);
        await gate.Task;
        Assert.Same(ConstraintScene.Empty, cache.Read("1:0", () => throw new InvalidOperationException("A second read of one key.")));
        var next = new TaskCompletionSource<ConstraintScene>();
        Assert.Same(ConstraintScene.Empty, cache.Read("2:0", () => next.Task));
        Assert.Equal(2, cache.Computed);
    }
}
