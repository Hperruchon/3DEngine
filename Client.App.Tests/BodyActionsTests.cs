using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.App;

namespace Client.App.Tests;

// The selection and the commands of the desktop (ADR-0029 items 1, 5, 6 and 8, TASK-0086), with
// no GPU. A pick function stands in for the pick of the picture, which PickingTests holds. The
// central test is the comparison of logs of anti-objective 7: a touch script and a mouse script
// give the same commands.
public class BodyActionsTests
{
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000000");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000000");
    private const ulong Ms = 1_000_000;

    // Body A is under (100, 100) and body B under (300, 100). Each box has the size 1, so the hit at (100, 100) is on the
    // face +z of A, and the hit at (120, 100) on its face +x (ADR-0075 item 2).
    private static PickHit? Pick(double x, double y) => (x, y) switch
    {
        (100, 100) => new PickHit(A, 1) { Point = (0, 0, 0.5), Normal = (0, 0, 1) },
        (120, 100) => new PickHit(A, 1) { Point = (0.5, 0, 0), Normal = (1, 0, 0) },
        (300, 100) => new PickHit(B, 1) { Point = (0, 0, 0.5), Normal = (0, 0, 1) },
        _ => null,
    };

    private static async Task<DesignHost> TwoBoxes()
    {
        var host = new DesignHost(new InProcessMeshBackend());
        foreach (var id in new[] { A, B })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { CommandId = id, SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        return host;
    }

    private static async Task<IReadOnlyList<LiveBody>> Live(DesignHost host)
        => await host.Session.Read((document, _) => document.Bodies.Select(body => new LiveBody(body.Handle.Id, body.Kind, body.Name, body.Visible)).ToArray());

    // Runs a script through the state machine and the actions, and gives the commands after the
    // two boxes, with their body and their value.
    private static async Task<List<string>> Log(InputSample[][] script)
    {
        using var host = await TwoBoxes();
        var actions = new BodyActions(host.Session);
        var machine = new IntentMachine();
        foreach (var frame in script)
        {
            foreach (var intent in machine.Step(frame))
                actions.Apply(intent, Pick, await Live(host));
        }

        return await host.Session.Read((document, _) => document.Log.Skip(2).Select(entry => entry.Command).Select(command => command switch
        {
            SetBodyVisibilityCommand visibility => $"SetBodyVisibility {visibility.BodyId} {visibility.Visible}",
            RenameBodyCommand rename => $"RenameBody {rename.BodyId} {rename.NewName}",
            _ => command.Name,
        }).ToList());
    }

    private static PointerSample Touch(ulong finger, double x, double y, PointerPhase phase, ulong ms)
        => new(DeviceKind.Touch, 1, finger, x, y, 1, PointerButtons.None, KeyModifiers.None, phase, ms * Ms);

    // ADR-0075 item 2 (phase R12a, TASK-0236): a second tap on the selected body selects the face under the point, a tap
    // on another face of the body moves the face, Escape and the row of the body give the body, and a tap on another
    // body selects that body with no face.
    [Fact]
    public async Task A_Second_Tap_On_The_Selected_Body_Selects_The_Face_Under_The_Point()
    {
        using var host = await TwoBoxes();
        var actions = new BodyActions(host.Session);
        var live = await Live(host);

        actions.Apply(new SelectIntent(100, 100), Pick, live);
        Assert.Equal((A, (DatumReference?)null), (actions.Selection, actions.Face));
        actions.Apply(new SelectIntent(100, 100), Pick, live);
        Assert.Equal(new DatumReference(A, "+z", null), actions.Face);
        actions.Apply(new SelectIntent(120, 100), Pick, live);
        Assert.Equal(new DatumReference(A, "+x", null), actions.Face);

        // Finding 1 of the review of Codex of v0.221 (TASK-0237): the intent comes from the key, through the intent layer.
        var escape = Assert.Single(new IntentMachine().Step([new KeySample(InputKey.Escape, true, KeyModifiers.None, 0)]));
        Assert.True(actions.Apply(escape, Pick, live));
        Assert.Equal((A, (DatumReference?)null), (actions.Selection, actions.Face));
        // ADR-0100 item 3 (phase R17a, TASK-0314): Escape on the body goes up to the document; with nothing selected it gives
        // nothing. Until TASK-0314 Escape stopped at the body.
        Assert.True(actions.Apply(escape, Pick, live));
        Assert.Null(actions.Selection);
        Assert.False(actions.Apply(escape, Pick, live));

        actions.Apply(new SelectIntent(100, 100), Pick, live);
        actions.Apply(new SelectIntent(300, 100), Pick, live);
        Assert.Equal((B, (DatumReference?)null), (actions.Selection, actions.Face));
        actions.Apply(new SelectIntent(300, 100), Pick, live);
        actions.Select(B);
        Assert.Null(actions.Face);
    }

    // ADR-0032 item 4 (TASK-0094): the numbers of the pad become a CreateBox and a Translate, and the
    // new body of a move is the selection (Q3 A). The native backend runs Translate.
    [Fact]
    public async Task The_Pad_Creates_A_Box_And_Moves_The_Selected_Body()
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var actions = new BodyActions(host.Session);

        Assert.Null(actions.CreateBox(40, 30, 2 * Math.PI));
        var box = Assert.Single(await Live(host)).Id;
        actions.Select(box);
        Assert.Null(actions.Move(box, 5, 0, -2));

        var moved = Assert.Single(await Live(host)).Id;
        Assert.NotEqual(box, moved);
        Assert.Equal(moved, actions.Selection);
        var (create, translate) = await host.Session.Read((document, _) => ((CreateBoxCommand)document.Log[0].Command, (TranslateCommand)document.Log[1].Command));
        Assert.Equal((40.0, 30.0, 2 * Math.PI), (create.SizeX, create.SizeY, create.SizeZ));
        Assert.Equal((box, 5.0, 0.0, -2.0), (translate.BodyId, translate.Dx, translate.Dy, translate.Dz));
    }

    // ADR-0031 item 11 (TASK-0093): an undo and a redo are commands of the session; an applied
    // move gives no line, and a rejection gives its code for the line of the panel.
    [Fact]
    public async Task An_Undo_And_A_Redo_Are_Commands_Of_The_Session_And_A_Rejection_Gives_Its_Code()
    {
        using var host = await TwoBoxes();
        var actions = new BodyActions(host.Session);
        actions.Select(B);

        Assert.Null(actions.Undo());
        Assert.Equal([A], (await Live(host)).Select(body => body.Id));
        actions.Forget(await Live(host));
        Assert.Null(actions.Selection);

        Assert.Null(actions.Redo());
        Assert.Equal([A, B], (await Live(host)).Select(body => body.Id).Order());
        Assert.StartsWith("E-CMD-NOTHING-TO-REDO: ", actions.Redo(), StringComparison.Ordinal);
        Assert.Equal(["Undo", "Redo"], await host.Session.Read((document, _) => document.Log.Skip(2).Select(entry => entry.Command.Name).ToArray()));
    }
}
