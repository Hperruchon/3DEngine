using System.Reflection;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0277 (P0.249, TASK-0617; finding E21 of the codebase review of 2026-10-04, answer Q3 A of the owner of 2026-12-20): a
// command that does not commit leaves no solid in the backend. Until TASK-0617 a handler that made a solid and then failed left
// it in the backend, and the same command was then refused with E-GEOM-NATIVE-OP.
public sealed class ReleaseOnFailureTests
{
    // Item 2: each interface of the backend with an operation that makes a solid (a first parameter of BodyHandle and no value)
    // is an interface that the view of the bus records. A new such interface fails this test until the view records it.
    [Fact]
    public void The_View_Of_The_Bus_Records_Each_Operation_That_Makes_A_Solid()
    {
        var makers = typeof(IGeometryBackend).Assembly.GetTypes()
            .Where(type => type.IsInterface && type.Namespace == typeof(IGeometryBackend).Namespace && type != typeof(IGeometryBackend))
            .Where(type => type.GetMethods().Any(method => method.ReturnType == typeof(void)
                && method.GetParameters() is [{ ParameterType: var first }, ..] && first == typeof(BodyHandle)))
            .ToList();

        Assert.Equal(6, makers.Count);
        Assert.Equal(makers.OrderBy(type => type.Name), RecordingBackend.Recorded.OrderBy(type => type.Name));
        Assert.All(makers, type => Assert.True(type.IsAssignableFrom(typeof(RecordingBackend)), $"The view does not implement {type.Name}."));
    }

    // Item 3: a handler that makes a box and then rejects its command leaves no box in the backend.
    [Fact]
    public async Task A_Rejected_Command_Leaves_No_Solid_In_The_Backend()
    {
        var (bus, backend) = Bus(new MakeThenFailHandler(fail: true));
        var before = backend.BodyCount;
        var command = new MakeThenFailCommand();

        var result = await bus.Apply(command);

        Assert.Equal(CommandStatus.Rejected, result.Status);
        Assert.False(backend.Contains(new BodyHandle(command.CommandId)));
        Assert.Equal(before, backend.BodyCount);
    }

    // Item 3: a handler that makes a box and then throws leaves no box in the backend. The exception still leaves the bus
    // (ADR-0006 section 1).
    [Fact]
    public async Task A_Handler_That_Throws_Leaves_No_Solid_In_The_Backend()
    {
        var (bus, backend) = Bus(new MakeThenFailHandler(fail: false));
        var command = new MakeThenFailCommand();

        await Assert.ThrowsAsync<InvalidOperationException>(() => bus.Apply(command));

        Assert.False(backend.Contains(new BodyHandle(command.CommandId)));
        Assert.Equal(0, backend.BodyCount);
    }

    // Item 3: a command that commits keeps its solid.
    [Fact]
    public async Task A_Command_That_Commits_Keeps_Its_Solid()
    {
        var (bus, backend) = Bus(new MakeThenFailHandler(fail: true));
        var command = new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 };

        var result = await bus.Apply(command);

        Assert.Equal(CommandStatus.Applied, result.Status);
        Assert.True(backend.Contains(new BodyHandle(command.CommandId)));
    }

    // Item 1: the native backend frees the solid under a handle, and the handle can take a new solid.
    [NativeManifoldFact]
    public void The_Native_Backend_Frees_A_Solid_And_Takes_Its_Handle_Again()
    {
        using var backend = new ManifoldGeometryBackend();
        var handle = new BodyHandle(Guid.NewGuid());
        backend.CreateBox(handle, new BoxParameters(1, 2, 3));

        backend.Release(handle);
        backend.Release(handle);

        Assert.Throws<KeyNotFoundException>(() => backend.GetBoundingBox(handle));
        backend.CreateBox(handle, new BoxParameters(4, 5, 6));
        Assert.Equal(new Aabb(-2, -2.5, -3, 2, 2.5, 3), backend.GetBoundingBox(handle));
    }

    private static (CommandBus Bus, InProcessMeshBackend Backend) Bus(ICommandHandler handler)
    {
        var backend = new InProcessMeshBackend();
        var registry = new CommandRegistry();
        registry.Register(new CreateBoxCommandHandler());
        registry.Register(handler);
        return (new CommandBus(new Document(), registry, new InMemoryEventSink(), backend), backend);
    }

    private sealed record MakeThenFailCommand : Command
    {
        public override string Name => "TestMakeThenFail";

        public override int SchemaVersion => 1;
    }

    // Makes a box under the identifier of its command, then rejects the command (fail) or throws.
    private sealed class MakeThenFailHandler(bool fail) : ICommandHandler
    {
        public string CommandName => "TestMakeThenFail";

        public int SchemaVersion => 1;

        public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

        public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>();

        public Command Create(CommandInput input) => new MakeThenFailCommand { CommandId = input.CommandId };

        public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        {
            backend.TryGet<IMeshOps>()!.CreateBox(new BodyHandle(command.CommandId), new BoxParameters(1, 1, 1));
            if (!fail)
                throw new InvalidOperationException("The handler fails after it made a box.");
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.GeomNativeOp, "The handler rejects its command after it made a box.")));
        }
    }
}
