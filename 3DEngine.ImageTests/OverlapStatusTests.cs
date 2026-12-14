using Engine.Api.Http;
using Engine.Contracts;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Queries;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0229 (phase R49, TASK-0541): the status line and the first row of the panel count the pairs of bodies that overlap with
// no joint between them. ADR-0229 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class OverlapStatusTests
{
    private const string Address = "http://127.0.0.1:5180";

    private static async Task<Guid> Applied(EngineHost host, Command command)
    {
        var result = await host.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : Guid.Empty;
    }

    private static async Task<int?> Overlaps(EngineHost host) => OverlapCheck.Count(await host.Session.Query<InterferenceInfo>(OverlapCheck.Query));

    // The acceptance of R49: three boxes at the origin give three overlaps. ADR-0239 item 1 (phase P11e, TASK-0552): the shelf of P11c1
    // now gives its overlap.
    [Fact]
    public async Task Three_Boxes_At_The_Origin_Give_Three_Overlaps()
    {
        using var host = new EngineHost(new InProcessMeshBackend());
        Assert.Equal(0, await Overlaps(host));
        for (var i = 0; i < 3; i++)
            await Applied(host, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });

        Assert.Equal(3, await Overlaps(host));
    }

    // The shelf of P11c1: a side, and a board that a PlaceBody turned a little against it, so the two overlap. Until P11e the joint as
    // placed made the pair intended (ADR-0194 item 3), so the shelf gave none. ADR-0239 item 1 (phase P11e, TASK-0552): a joint no
    // longer hides an overlap of its two bodies, so the shelf keeps its overlap.
    [Fact]
    public async Task The_Joint_Of_The_Shelf_Of_P11c1_Does_Not_Hide_Its_Overlap()
    {
        using var host = new EngineHost(new InProcessMeshBackend());
        var side = await Applied(host, new CreateBoxCommand { SizeX = 18, SizeY = 300, SizeZ = 400 });
        var board = await Applied(host, new CreateBoxCommand { SizeX = 400, SizeY = 300, SizeZ = 18 });
        await Applied(host, new PlaceBodyCommand { BodyId = board, Qw = 0.99965732497555726, Qx = 0, Qy = 0, Qz = 0.026176948307873149, Dx = 209, Dy = 2.5, Dz = 150 });
        Assert.Equal(1, await Overlaps(host));

        await Applied(host, new AddJointCommand { Kind = "fixed", ParentBodyId = side, ParentFeatureId = side, ParentElement = "+x", ChildBodyId = board, AsPlaced = true });
        Assert.Equal(1, await Overlaps(host));
    }

    // Item 3: the check of the window has a tenth of the full limit of work, and a check that does not end gives null.
    [Fact]
    public void The_Check_Has_A_Tenth_Of_The_Work_And_A_Refusal_Gives_No_Count()
    {
        Assert.Equal(CheckInterferenceQuery.FullWork / 10, OverlapCheck.Query.WorkLimit);
        Assert.Equal(15_000, OverlapCheck.Work);
        var refused = new QueryResult<InterferenceInfo>("CheckInterference", 1, null, [], new ErrorDetail("E-CHECK-WORK-LIMIT", "limit"), 0);
        Assert.Null(OverlapCheck.Count(refused));
    }

    // Item 3: one check at a time, for a new session or a new version; the count of the last check that ended stays until the
    // next one ends, and a check that throws keeps it.
    [Fact]
    public void The_Line_Keeps_The_Last_Count_Until_A_Check_Ends()
    {
        var check = new OverlapCheck();
        var (first, second) = (new object(), new object());
        var answer = new TaskCompletionSource<int?>();
        Assert.Equal(0, check.Overlaps(first, 1, () => answer.Task));
        Assert.Equal(0, check.Overlaps(first, 2, () => throw new InvalidOperationException("no second check while one runs")));
        Assert.Equal(1, check.Computed);

        answer.SetResult(3);
        var again = new TaskCompletionSource<int?>();
        Assert.Equal(3, check.Overlaps(first, 2, () => again.Task));
        Assert.Equal(2, check.Computed);
        again.SetException(new ObjectDisposedException("session"));
        Assert.Equal(3, check.Overlaps(first, 2, () => throw new InvalidOperationException("the same version")));
        Assert.Equal(2, check.Computed);

        Assert.Equal(3, check.Overlaps(second, 2, () => Task.FromResult<int?>(null)));
        Assert.Equal(3, check.Computed);
        Assert.Null(check.Overlaps(second, 2, () => throw new InvalidOperationException("the same session and version")));
    }

    // Items 1 and 2: one state in the status line and in the first row of the panel; "all correct" only with no failed feature
    // and no overlap, each count in red, and the text of a check that did not end in the quiet colour.
    [Fact]
    public void The_Status_Line_And_The_Panel_Give_One_State()
    {
        using var ui = new DesktopUi(Address, Document.Millimetre);
        LiveBody[] failed = [new(Guid.NewGuid(), "Box", null, true, new BodyFault("E-TEST", "a fault")), new(Guid.NewGuid(), "Box", null, true)];

        ui.ShowStatus(new SessionStatus(7, false, null, null, 0));
        Assert.Equal($"log 7 · all correct · {Address}", ui.StatusText([]));
        Assert.Equal([("mm · 0 bodies · all correct", false)], ui.DocumentState([]));

        ui.ShowStatus(new SessionStatus(7, false, null, null, 3));
        Assert.Equal($"log 7 · 3 overlaps · {Address}", ui.StatusText([]));
        Assert.Equal([("mm · 2 bodies · ", false), ("1 failed", true), (" · ", false), ("3 overlaps", true)], ui.DocumentState(failed));
        Assert.Equal($"log 7 · 1 failed · 3 overlaps · {Address}", ui.StatusText(failed));
        Assert.Equal(
            new (string, uint?)[] { ("log 7 · ", null), ("1 failed", DesktopUi.FailedColour), (" · ", null), ("3 overlaps", DesktopUi.FailedColour), ($" · {Address}", null) },
            DesktopUi.StatusParts(ui.StatusText(failed)));

        ui.ShowStatus(new SessionStatus(7, false, null, null, 1));
        Assert.Equal("log 7 · 1 overlap", ui.StatusText([], address: false));
        Assert.Equal(new (string, uint?)[] { ("log 7 · ", null), ("1 overlap", DesktopUi.FailedColour), (string.Empty, null) }, DesktopUi.StatusParts("log 7 · 1 overlap"));

        ui.ShowStatus(new SessionStatus(7, false, null, null, null));
        Assert.Equal($"log 7 · overlaps not checked · {Address}", ui.StatusText([]));
        Assert.Equal([("mm · 2 bodies · ", false), ("1 failed", true), (" · ", false), ("overlaps not checked", false)], ui.DocumentState(failed));
        Assert.Equal(
            new (string, uint?)[] { ("log 7 · ", null), ("overlaps not checked", Theme.Quiet), ($" · {Address}", null) },
            DesktopUi.StatusParts(ui.StatusText([])));
    }
}
