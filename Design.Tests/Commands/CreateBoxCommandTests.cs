using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;

namespace Design.Tests.Commands;

public class CreateBoxCommandTests
{
    private static (Document doc, CommandBus bus, InMemoryEventSink sink, InProcessMeshBackend backend) NewBus()
    {
        var doc = new Document();
        var registry = new CommandRegistry();
        registry.Register(new CreateBoxCommandHandler());
        var sink = new InMemoryEventSink();
        var backend = new InProcessMeshBackend();
        var bus = new CommandBus(doc, registry, sink, backend);
        return (doc, bus, sink, backend);
    }

    [Fact]
    public async Task CreateBox_Succeeds_With_Valid_Params_Emits_Body_Created_Event()
    {
        var (_, bus, sink, _) = NewBus();
        var command = new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 };

        var result = await bus.Apply(command);

        Assert.Equal(CommandStatus.Applied, result.Status);
        Assert.Null(result.Error);
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var bodyId));
        Assert.Equal(command.CommandId, bodyId);

        var events = sink.Snapshot();
        Assert.Equal(2, events.Count);
        Assert.Equal("command.applied", events[0].Kind);
        Assert.Equal("body.created", events[1].Kind);
        Assert.Equal(command.CommandId, events[1].CauseCommandId);
    }
}
