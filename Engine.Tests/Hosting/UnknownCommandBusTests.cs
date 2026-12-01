using Engine.Contracts;
using Engine.Contracts.Handlers;
using Engine.Core;
using Engine.Core.Geometry;
using Engine.Core.Hosting;

namespace Engine.Tests.Hosting;

// ADR-0204 item 5 (phase P0.206, TASK-0507, finding E6 (c) of the codebase review of 2026-09-23): a command name that no handler
// holds goes through the bus, so its refusal takes the next Seq and gives the event command.rejected, as each other refusal does.
// Until TASK-0507 the command line and POST /commands made the refusal outside the bus, with no event and no Seq.
public class UnknownCommandBusTests
{
    [Fact]
    public async Task An_Unknown_Name_Takes_The_Next_Seq_And_Gives_The_Event_Command_Rejected()
    {
        var kit = EngineHosting.CreateDefault(new InProcessMeshBackend());
        var session = new DocumentSession(kit);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var one = await session.RefuseUnknown("CreateBx", 1, first);
        var two = await session.RefuseUnknown("CreateBx", 2, second);

        Assert.Equal(CommandStatus.Rejected, one.Status);
        Assert.Equal(DiagnosticCodes.CommandUnknown, one.Error!.Code);
        Assert.Equal("No handler registered for 'CreateBx'@1.", one.Error.Message);
        Assert.Equal(first, one.CommandId);
        Assert.Equal(0, one.DocumentVersion);
        Assert.Null(one.AppliedAtSeq);
        var events = ((InMemoryEventSink)kit.Events).Snapshot();
        Assert.Equal([1L, 2L], events.Select(record => record.Seq));
        Assert.All(events, record => Assert.Equal("command.rejected", record.Kind));
        Assert.Equal([first, second], events.Select(record => record.CauseCommandId));
        var payload = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(events[1].Payload);
        Assert.Equal(DiagnosticCodes.CommandUnknown, payload["errorCode"]);
        Assert.Equal(2, payload["schemaVersion"]);
        Assert.Equal(CommandStatus.Rejected, two.Status);
        Assert.Empty(kit.Document.Log);
    }

    // The refusal does not go into the idempotency cache, so a later command with the same identifier runs.
    [Fact]
    public async Task A_Command_With_The_Identifier_Of_A_Refused_Name_Still_Applies()
    {
        var kit = EngineHosting.CreateDefault(new InProcessMeshBackend());
        var session = new DocumentSession(kit);
        var id = Guid.NewGuid();
        await session.RefuseUnknown("CreateBx", 1, id);
        Assert.True(session.CommandRegistry.TryFind("CreateBox", 1, out var handler));
        var command = handler.Create(new CommandInput(
            new Dictionary<string, object?> { ["sizeX"] = 1.0, ["sizeY"] = 1.0, ["sizeZ"] = 1.0 }, id, ExpectedDocumentVersion: null));

        var result = await session.Apply(command);

        Assert.Equal(CommandStatus.Applied, result.Status);
        Assert.Equal(1, result.DocumentVersion);
    }

    [Fact]
    public async Task A_Name_That_A_Handler_Holds_Is_An_Error_Of_The_Caller()
    {
        var kit = EngineHosting.CreateDefault(new InProcessMeshBackend());
        var session = new DocumentSession(kit);

        await Assert.ThrowsAsync<ArgumentException>(() => session.RefuseUnknown("CreateBox", 1, Guid.NewGuid()));
        Assert.Empty(((InMemoryEventSink)kit.Events).Snapshot());
    }
}
