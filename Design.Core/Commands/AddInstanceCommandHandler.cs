using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.Sketch;

namespace Design.Core.Commands;

// ADR-0262 items 1 and 2 (phase P20a, TASK-0578): the command that makes an instance of a body. The instance takes the identifier
// of its command, the kind "Instance", the geometry key of its source and its own placement. An instance of an instance has the
// source of that instance, so each instance names a body with a shape of its own. The handler changes no solid of the backend,
// so it needs no capability. The order of the checks: the source, then the values, as PlaceBody checks them.
public sealed class AddInstanceCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddInstance";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sourceId"] = new("guid", Required: true),
            ["qw"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
            ["qx"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
            ["qy"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
            ["qz"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
            ["dx"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["dy"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["dz"] = new("number", Required: true, Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
            ["sourceId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (AddInstanceCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sourceId"] = typed.SourceId,
            ["qw"] = typed.Qw,
            ["qx"] = typed.Qx,
            ["qy"] = typed.Qy,
            ["qz"] = typed.Qz,
            ["dx"] = typed.Dx,
            ["dy"] = typed.Dy,
            ["dz"] = typed.Dz,
        };
    }

    public Command Create(CommandInput input) => new AddInstanceCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SourceId = (Guid)input.Parameters["sourceId"]!,
        Qw = (double)input.Parameters["qw"]!,
        Qx = (double)input.Parameters["qx"]!,
        Qy = (double)input.Parameters["qy"]!,
        Qz = (double)input.Parameters["qz"]!,
        Dx = (double)input.Parameters["dx"]!,
        Dy = (double)input.Parameters["dy"]!,
        Dz = (double)input.Parameters["dz"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var add = (AddInstanceCommand)command;

        // Item 2: the source is a live body. A consumed body is not live (ADR-0021 item 4).
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == add.SourceId) is not { } named)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No live body has the id '{add.SourceId}'. AddInstance names a live body as its source (ADR-0262 item 2).");

        // Item 2: an instance of an instance has the source of that instance.
        // E281 (P0.512): a hole or a round on that source gives it a new body, so the search takes the live end of its chain.
        var source = named.Source is { } root
            ? KernelProjection.Source(FeatureGraph.Of(document), root) is { } end ? document.Bodies.FirstOrDefault(body => body.Handle.Id == end) : null
            : named;
        if (source is null)
            return Failure(DiagnosticCodes.InstanceSourceGone, $"The instance '{named.Handle.Id}' has no live source, so it gives no instance (ADR-0262 item 4).");

        // Item 2: the checks of the placement of PlaceBody (ADR-0262 item 2).
        if (Placements.Turn(add.Placement) is null)
            return PlaceBodyCommandHandler.TooSmall(add.Placement)
                ? Failure(
                    DiagnosticCodes.GeomQuaternionTooSmall,
                    "AddInstance requires qw² + qx² + qy² + qz² of at least 2^-969; smaller parts round the turn into a scale (ADR-0262 item 2).")
                : Failure(DiagnosticCodes.GeomInvalidParam, "AddInstance requires qw, qx, qy and qz finite and not all zero, with a finite turn (ADR-0262 item 2).");
        if (!(double.IsFinite(add.Dx) && double.IsFinite(add.Dy) && double.IsFinite(add.Dz)))
            return Failure(DiagnosticCodes.GeomInvalidParam, "AddInstance requires dx, dy and dz finite (ADR-0262 item 2).");

        var instance = new BodyRecord(
            new BodyHandle(add.CommandId),
            BodyRecord.InstanceKind,
            Geometry: named.Mirror is null ? source.GeometryKey : named.GeometryKey,
            Fault: source.Fault,
            Placement: Placements.Stored(add.Placement),
            Source: source.Handle.Id,
            Mirror: named.Mirror);
        var outputs = new Outputs(new Dictionary<string, object?>
        {
            ["bodyId"] = add.CommandId,
            ["sourceId"] = source.Handle.Id,
        });
        return Task.FromResult(CommandHandlerResult.Success(outputs, createdBodies: [instance]));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
