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
}
