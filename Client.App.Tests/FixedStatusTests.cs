using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Queries;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0127 (phase R18g, TASK-0354): the fixed controls and the status as in the render: the step of Undo, the count of the
// log, the state of the agent, "saved" or "not saved", and Frame and Home out of the row of a landscape display. ADR-0127
// names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class FixedStatusTests
{
    private static readonly Vector2 Desktop = new(1280, 720);
    private const string Address = "http://127.0.0.1:5180";

    private static void Step(WindowUi ui, Vector2 display, IReadOnlyList<LiveBody>? bodies = null, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display, Vector2.One, bodies ?? [], null, null);
    }

    // Items 1 and 2: the count of the log and the step of Undo follow the history of the command bus (ADR-0031 item 2), from
    // the log of a read and the later events, as the host subscribes them; a text that the window expected names its step,
    // and a rejected command leaves no expected text behind.
    [Fact]
    public async Task The_Log_And_The_Step_Of_Undo_Follow_The_History()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        var steps = new StepTexts();
        Assert.Null(steps.LogCount);
        using var subscription = await host.Session.Read((document, _) =>
        {
            steps.Seed([.. document.Log.Select(entry => entry.Command.Name)]);
            return host.Subscribe(steps.Take);
        });
        Assert.Equal((1, "Create box"), (steps.LogCount, steps.Undo));

        async Task Apply(Command command, CommandStatus status = CommandStatus.Applied)
            => Assert.Equal(status, (await host.Session.Apply(command)).Status);

        var second = Guid.NewGuid();
        steps.Expect(second, "Box 2");
        await Apply(new CreateBoxCommand { CommandId = second, SizeX = 2, SizeY = 2, SizeZ = 2 });
        Assert.Equal((2, "Box 2"), (steps.LogCount, steps.Undo));

        await Apply(new UndoCommand());
        Assert.Equal((3, "Create box"), (steps.LogCount, steps.Undo));
        await Apply(new RedoCommand());
        Assert.Equal((4, "Box 2"), (steps.LogCount, steps.Undo));
        await Apply(new UndoCommand());
        await Apply(new UndoCommand());
        Assert.Equal((6, (string?)null), (steps.LogCount, steps.Undo));

        // A new step clears the undone steps, so a Redo is rejected and adds no entry.
        await Apply(new NoOpCommand { Echo = "a" });
        Assert.Equal((7, "No change"), (steps.LogCount, steps.Undo));
        await Apply(new RedoCommand(), CommandStatus.Rejected);
        Assert.Equal(7, steps.LogCount);

        var refused = Guid.NewGuid();
        steps.Expect(refused, "never");
        await Apply(new NoOpCommand { CommandId = refused, Echo = "b", ExpectedDocumentVersion = 999 }, CommandStatus.Rejected);
        await Apply(new NoOpCommand { Echo = "c" });
        Assert.Equal((8, "No change"), (steps.LogCount, steps.Undo));

        // A text waits for its own command. Finding V177 of the codebase review of 2026-11-14 (TASK-0356, ADR-0129 item 3): a
        // command of another client with the same name does not take it.
        var third = Guid.NewGuid();
        steps.Expect(third, "Box 3");
        await Apply(new NoOpCommand { Echo = "d" });
        Assert.Equal("No change", steps.Undo);
        await Apply(new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 5 });
        Assert.Equal((10, "Create box"), (steps.LogCount, steps.Undo));
        await Apply(new CreateBoxCommand { CommandId = third, SizeX = 3, SizeY = 3, SizeZ = 3 });
        Assert.Equal((11, "Box 3"), (steps.LogCount, steps.Undo));
        var gone = Guid.NewGuid();
        steps.Expect(gone, "gone");
        steps.Forget();
        await Apply(new CreateBoxCommand { CommandId = gone, SizeX = 4, SizeY = 4, SizeZ = 4 });
        Assert.Equal("Create box", steps.Undo);
    }

    // Item 2: the texts of the steps: a value of a constraint with its label, an angle in degrees, a distance, the named values
    // of a proposal, and the name of a command in words.
    [Fact]
    public void The_Text_Of_A_Step_Names_The_Value()
    {
        var (sketchId, a, b, length, angle) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var sketch = new SketchInfo(sketchId, Guid.NewGuid(), "Plate", [new(sketchId, 0, 0), new(a, 0, 0), new(b, 60, 0)], [], [], [],
            [new(Guid.NewGuid(), "fixed", [a], [], 0), new(Guid.NewGuid(), "horizontal", [a, b], [], 0), new(length, "distance", [a, b], [60], 0), new(angle, "angle", [a, b], [1, 0], 0)],
            true, 0);

        Assert.Equal("C3 = 75", StepTexts.ValueText([sketch], length, [75]));
        Assert.Equal("C4 = 45 °", StepTexts.ValueText([sketch], angle, [Math.Sqrt(0.5), Math.Sqrt(0.5)]));
        Assert.Null(StepTexts.ValueText([sketch], Guid.NewGuid(), [75]));
        Assert.Equal("distance = 30", StepTexts.DistanceText(30));
        Assert.Equal("Set sketch constraint value", StepTexts.Readable("SetSketchConstraintValue"));
        Assert.Equal("No op", StepTexts.Readable("NoOp"));

        Guid[] ids = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        var card = new ProposalCard(Guid.NewGuid(), "Wider plate", ["SetSketchConstraintValue a b 75", "NoOp x", "SetExtrudeDistance e 30"], Values:
        [
            new ProposedValue(sketchId, length, null, 75) { Name = "Plate", Label = "C3" },
            null,
            new ProposedValue(null, null, Guid.NewGuid(), 30) { Name = "Bracket", Label = ProposedValues.DistanceLabel },
        ], CommandIds: ids);
        Assert.Equal([(ids[0], "C3 = 75"), (ids[2], "distance = 30")], StepTexts.ProposalTexts(card).ToList());
        Assert.Empty(StepTexts.ProposalTexts(card with { CommandIds = null }));
    }

    // Item 4: F frames, as the command Frame does; F with Control does not, and a field that takes the keys keeps F.
    [Fact]
    public void The_Key_F_Frames_Unless_A_Field_Takes_The_Keys()
    {
        using var ui = new WindowUi(Address, Document.Millimetre);
        Step(ui, Desktop);
        ui.TakeActions();

        Step(ui, Desktop, null, new KeySample(InputKey.F, true, KeyModifiers.None, 0), new KeySample(InputKey.F, false, KeyModifiers.None, 0));
        Assert.Equal([new FrameAction()], ui.TakeActions());
        Step(ui, Desktop, null, new KeySample(InputKey.F, true, KeyModifiers.Control, 0));
        Assert.Empty(ui.TakeActions());

        // Control and K give the command line the keys, so F is a letter of the field.
        Step(ui, Desktop, null, new KeySample(InputKey.K, true, KeyModifiers.Control, 0));
        Step(ui, Desktop);
        Step(ui, Desktop);
        Step(ui, Desktop, null, new KeySample(InputKey.F, true, KeyModifiers.None, 0), new TextSample("f", 0));
        Step(ui, Desktop);
        Assert.DoesNotContain(ui.TakeActions(), action => action is FrameAction);
    }

    // ADR-0188 item 3 (phase P16, TASK-0463): the commands of a proposal are one step of undo in the status too. The window gives
    // their group and the summary before the accept, so the step of Undo is the summary, and one Undo moves the whole group. A
    // seed reads the groups of the log, so a new window after an open gives the same steps.
    [Fact]
    public async Task The_Step_Of_Undo_Of_A_Proposal_Is_The_Whole_Group()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        var steps = new StepTexts();
        using var subscription = await host.Session.Read((document, _) =>
        {
            steps.Seed([.. document.Log.Select(entry => (entry.Command.Name, entry.Command.GroupId, entry.Command.CommandId))]);
            return host.Subscribe(steps.Take);
        });

        var group = Guid.NewGuid();
        Command[] commands = [new NoOpCommand { Echo = "a", GroupId = group }, new NoOpCommand { Echo = "b", GroupId = group }, new NoOpCommand { Echo = "c", GroupId = group }];
        steps.ExpectGroup(commands.Select(command => command.CommandId), group, "Three steps of an agent");
        Assert.Null((await host.Session.ApplyGroup(commands, version: 1)).FailedIndex);
        Assert.Equal((4, "Three steps of an agent"), (steps.LogCount, steps.Undo));

        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new UndoCommand())).Status);
        Assert.Equal((5, "Create box"), (steps.LogCount, steps.Undo));
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new RedoCommand())).Status);
        Assert.Equal((6, "Three steps of an agent"), (steps.LogCount, steps.Undo));

        // A new window seeds from the log: the group has no summary there, so its step has the text of its last command.
        var seeded = new StepTexts();
        await host.Session.Read((document, _) =>
        {
            seeded.Seed([.. document.Log.Select(entry => (entry.Command.Name, entry.Command.GroupId, entry.Command.CommandId))]);
            return 0;
        });
        Assert.Equal((6, "No change"), (seeded.LogCount, seeded.Undo));
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new UndoCommand())).Status);
        await host.Session.Read((document, _) =>
        {
            seeded.Seed([.. document.Log.Select(entry => (entry.Command.Name, entry.Command.GroupId, entry.Command.CommandId))]);
            return 0;
        });
        Assert.Equal((7, "Create box"), (seeded.LogCount, seeded.Undo));
    }

    // Finding V182 of the codebase review of 2026-11-14 (c) (TASK-0367): the count after the last command of a proposal is the
    // count right after its applied event, so a command of another client that commits later does not move it; a command that
    // did not apply gives no count.
    [Fact]
    public async Task The_Count_After_A_Proposal_Is_The_Count_At_Its_Last_Command()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        var steps = new StepTexts();
        using var subscription = await host.Session.Read((document, _) =>
        {
            steps.Seed([.. document.Log.Select(entry => entry.Command.Name)]);
            return host.Subscribe(steps.Take);
        });

        var (first, last, other) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new NoOpCommand { CommandId = first, Echo = "a" })).Status);
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new NoOpCommand { CommandId = last, Echo = "b" })).Status);
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new NoOpCommand { CommandId = other, Echo = "c" })).Status);

        Assert.Equal(3, steps.LogCount);
        Assert.Equal(2, steps.CountAfter([first, last]));
        Assert.Equal(1, steps.CountAfter([first]));
        Assert.Null(steps.CountAfter([Guid.NewGuid()]));
    }
}
