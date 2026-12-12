using System.Numerics;
using Engine.Contracts;
using Engine.Contracts.Groups;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Geometry.Manifold;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0235 item 9 (phase P18, TASK-0547, the answer Q3 A of 2026-12-12): the groups of bodies in the tree of the structure view.
//
// The scene: a side, two boards and a block, each a box at its own place. "Shelves" groups the two boards, "Bookcase" groups the
// side and "Shelves", both rigid, and a fixed joint as placed holds the block on the lower board.
[Collection(DearImGui.Collection)]
public sealed class GroupRowTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double x)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = 0, Dz = 0 });
        return box;
    }

    private sealed record Scene(LocalSessionHost Host, Guid Side, Guid Lower, Guid Upper, Guid Block, Guid Shelves, Guid Bookcase) : IDisposable
    {
        public void Dispose() => Host.Dispose();

        public IReadOnlyList<LiveBody> Live =>
        [
            new(Side, "Box", "Side", true),
            new(Lower, "Box", "Lower", true),
            new(Upper, "Box", "Upper", true),
            new(Block, "Box", "Block", true),
        ];
    }

    private static async Task<Scene> Built()
    {
        var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var side = await Box(session, 0);
        var lower = await Box(session, 20);
        var upper = await Box(session, 40);
        var block = await Box(session, 60);
        var shelves = Output(await Applied(session, new AddGroupCommand { GroupName = "Shelves", MemberIds = $"{lower},{upper}" }), "groupId");
        var bookcase = Output(await Applied(session, new AddGroupCommand { GroupName = "Bookcase", MemberIds = $"{side},{shelves}" }), "groupId");
        await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = lower, ParentFeatureId = lower, ParentElement = "+x", ChildBodyId = block, AsPlaced = true });
        return new Scene(host, side, lower, upper, block, shelves, bookcase);
    }

    private static Task<(IReadOnlyList<JointRecord> Joints, IReadOnlyList<GroupRecord> Groups)> Records(DocumentSession session)
        => session.Read<(IReadOnlyList<JointRecord>, IReadOnlyList<GroupRecord>)>((document, _) => ([.. document.Joints], [.. document.Groups]));

    // The window reads the groups of the Document at its start and from group.created and group.removed after it.
    [Fact]
    public async Task The_Window_Reads_The_Groups_And_Their_Events()
    {
        using var scene = await Built();
        using var live = new SessionJoints(scene.Host);
        Assert.Equal([scene.Shelves, scene.Bookcase], live.Live.Count == 3 ? live.Groups.Select(group => group.Id) : []);

        var changes = live.Changes;
        await Applied(scene.Host.Session, new RemoveGroupCommand { BodyGroupId = scene.Bookcase });
        live.Apply();
        Assert.Equal([scene.Shelves], live.Groups.Select(group => group.Id));
        Assert.True(live.Changes > changes);

        await Applied(scene.Host.Session, new UndoCommand());
        live.Apply();
        var bookcase = live.Groups.Single(group => group.Id == scene.Bookcase);
        Assert.Equal(("Bookcase", true), (bookcase.Name, bookcase.Rigid));
        Assert.Equal([scene.Side, scene.Shelves], bookcase.Members);
        Assert.Single(bookcase.Joints);
    }

    // Each group is a row at the place of its first body, with its members under it; a joint of a group puts no body under
    // another; a joint that is not of a group still puts its child under its parent.
    [Fact]
    public async Task The_Tree_Shows_Each_Group_With_Its_Members_Under_It()
    {
        using var scene = await Built();
        var (joints, groups) = await Records(scene.Host.Session);
        var rows = ConstraintTree.Of(joints, scene.Live, groups);
        Assert.Equal(
            [
                (scene.Bookcase, 0, "group, rigid · 2 members", "Bookcase"),
                (scene.Side, 1, null, null),
                (scene.Shelves, 1, "group, rigid · 2 members", "Shelves"),
                (scene.Lower, 2, "fixed, as placed · no free motion", null),
                (scene.Block, 3, "fixed, as placed · no free motion", null),
                (scene.Upper, 2, "fixed, as placed · no free motion", null),
            ],
            rows.Select(row => (row.Body, row.Depth, row.Tag, row.Group)));

        // A body of an inner group that comes first in the order of the bodies gives the row of the outermost group.
        var lowerFirst = ConstraintTree.Of(joints, [scene.Live[1], scene.Live[0], scene.Live[2], scene.Live[3]], groups);
        Assert.Equal([(scene.Bookcase, 0), (scene.Side, 1), (scene.Shelves, 1)], lowerFirst.Take(3).Select(row => (row.Body, row.Depth)));

        // A group that is not rigid says so. With no groups, the joints of the groups make the tree: the lower board holds the
        // upper board, the joint of "Shelves", and the block.
        var loose = new GroupRecord(Guid.NewGuid(), "Loose", [scene.Upper, scene.Block], false, []);
        Assert.Equal("group · 2 members", ConstraintTree.GroupTag(loose));
        var none = ConstraintTree.Of(joints, scene.Live);
        Assert.Equal([(scene.Side, 0), (scene.Lower, 1), (scene.Upper, 2), (scene.Block, 2)], none.Select(row => (row.Body, row.Depth)));
    }

    // The structure view draws the row of each group with its name and its words, the members one step to the right, and a tap
    // on the row of a group selects nothing.
    [Fact]
    public async Task The_Structure_View_Draws_The_Group_Rows()
    {
        using var scene = await Built();
        var (joints, groups) = await Records(scene.Host.Session);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        ui.OpenStructure();
        ui.ShowConstraints(ConstraintTree.Of(joints, scene.Live, groups), null);
        for (var i = 0; i < 3; i++)
            ui.Frame(1f / 60f, Display, Vector2.One, scene.Live, null, null);
        Assert.Equal([scene.Bookcase, scene.Side, scene.Shelves, scene.Lower, scene.Block, scene.Upper], ui.StructureRows.Select(row => row.Body));
        Assert.Equal([0, 1, 1, 2, 3, 2], ui.StructureRows.Select(row => row.Depth));
        var lefts = ui.StructureLefts;
        Assert.True(lefts[1] - lefts[0] > 8f && Math.Abs((lefts[3] - lefts[1]) - (lefts[1] - lefts[0])) < 0.5f, $"The names start at {string.Join(", ", lefts)}.");

        var row = ui.ItemRectangle(DesktopUi.GroupRowText("Bookcase")) ?? throw new InvalidOperationException("No row of the group Bookcase.");
        var at = ((row.X + row.Z) / 2, (row.Y + row.W) / 2);
        foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
        {
            ui.Route([new PointerSample(DeviceKind.Mouse, 1, 0UL, at.Item1, at.Item2, 1, PointerButtons.Left, KeyModifiers.None, phase, 0)]);
            ui.Frame(1f / 60f, Display, Vector2.One, scene.Live, null, null);
        }

        Assert.Empty(ui.TakeActions());
        var side = ui.ItemRectangle(DesktopUi.RowText(scene.Live[0]))!.Value;
        at = ((side.X + side.Z) / 2, (side.Y + side.W) / 2);
        foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
        {
            ui.Route([new PointerSample(DeviceKind.Mouse, 1, 0UL, at.Item1, at.Item2, 1, PointerButtons.Left, KeyModifiers.None, phase, 0)]);
            ui.Frame(1f / 60f, Display, Vector2.One, scene.Live, null, null);
        }

        Assert.Equal([new SelectBodyAction(scene.Side)], ui.TakeActions());
    }
}
