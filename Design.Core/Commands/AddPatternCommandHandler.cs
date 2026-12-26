using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.Sketch;

namespace Design.Core.Commands;

// ADR-0263 items 1 to 3 (phase K21, TASK-0579): the command that makes a pattern of a body. Each copy is an instance of the
// source, with the identifier and the placement of PatternSteps, so one Undo removes the pattern. The copies of
// a pattern of an instance are instances of the source of that instance, around the place of the instance. The handler changes
// no solid of the backend, so it needs no capability. The order of the checks: the source, then the values.
public sealed class AddPatternCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddPattern";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sourceId"] = new("guid", Required: true),
            ["kind"] = new("string", Required: true),
            ["count"] = new("integer", Required: true, Unit: UnitKinds.Count),
            ["dx"] = new("number", Unit: UnitKinds.Length),
            ["dy"] = new("number", Unit: UnitKinds.Length),
            ["dz"] = new("number", Unit: UnitKinds.Length),
            ["count2"] = new("integer", Unit: UnitKinds.Count),
            ["ex"] = new("number", Unit: UnitKinds.Length),
            ["ey"] = new("number", Unit: UnitKinds.Length),
            ["ez"] = new("number", Unit: UnitKinds.Length),
            ["qw"] = new("number", Unit: UnitKinds.Quaternion),
            ["qx"] = new("number", Unit: UnitKinds.Quaternion),
            ["qy"] = new("number", Unit: UnitKinds.Quaternion),
            ["qz"] = new("number", Unit: UnitKinds.Quaternion),
            ["cx"] = new("number", Unit: UnitKinds.Length),
            ["cy"] = new("number", Unit: UnitKinds.Length),
            ["cz"] = new("number", Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIds"] = new("array"),
            ["sourceId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (AddPatternCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sourceId"] = typed.SourceId,
            ["kind"] = typed.Kind,
            ["count"] = typed.Count,
            ["dx"] = typed.Dx,
            ["dy"] = typed.Dy,
            ["dz"] = typed.Dz,
            ["count2"] = typed.Count2,
            ["ex"] = typed.Ex,
            ["ey"] = typed.Ey,
            ["ez"] = typed.Ez,
            ["qw"] = typed.Qw,
            ["qx"] = typed.Qx,
            ["qy"] = typed.Qy,
            ["qz"] = typed.Qz,
            ["cx"] = typed.Cx,
            ["cy"] = typed.Cy,
            ["cz"] = typed.Cz,
        };
    }

    public Command Create(CommandInput input) => new AddPatternCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SourceId = (Guid)input.Parameters["sourceId"]!,
        Kind = (string)input.Parameters["kind"]!,
        Count = (long)input.Parameters["count"]!,
        Dx = input.Parameters.GetValueOrDefault("dx") as double?,
        Dy = input.Parameters.GetValueOrDefault("dy") as double?,
        Dz = input.Parameters.GetValueOrDefault("dz") as double?,
        Count2 = input.Parameters.GetValueOrDefault("count2") as long?,
        Ex = input.Parameters.GetValueOrDefault("ex") as double?,
        Ey = input.Parameters.GetValueOrDefault("ey") as double?,
        Ez = input.Parameters.GetValueOrDefault("ez") as double?,
        Qw = input.Parameters.GetValueOrDefault("qw") as double?,
        Qx = input.Parameters.GetValueOrDefault("qx") as double?,
        Qy = input.Parameters.GetValueOrDefault("qy") as double?,
        Qz = input.Parameters.GetValueOrDefault("qz") as double?,
        Cx = input.Parameters.GetValueOrDefault("cx") as double?,
        Cy = input.Parameters.GetValueOrDefault("cy") as double?,
        Cz = input.Parameters.GetValueOrDefault("cz") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var pattern = (AddPatternCommand)command;

        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == pattern.SourceId) is not { } named)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No live body has the id '{pattern.SourceId}'. AddPattern names a live body as its source (ADR-0263 item 1).");

        // Item 1: a copy of an instance has the source of that instance.
        // E281 (P0.512): a hole or a round on that source gives it a new body, so the search takes the live end of its chain.
        var source = named.Source is { } root
            ? KernelProjection.Source(FeatureGraph.Of(document), root) is { } end ? document.Bodies.FirstOrDefault(body => body.Handle.Id == end) : null
            : named;
        if (source is null)
            return Failure(DiagnosticCodes.InstanceSourceGone, $"The instance '{named.Handle.Id}' has no live source, so it gives no pattern (ADR-0263 item 1).");

        if (PatternSteps.Refusal(pattern) is { } reason)
            return Failure(DiagnosticCodes.GeomInvalidParam, reason + " (ADR-0263 item 2)");

        var copies = PatternSteps.Copies(pattern, Placements.Of(named));
        var bodies = copies.Select(copy => new BodyRecord(
            new BodyHandle(copy.Handle),
            BodyRecord.InstanceKind,
            Geometry: named.Mirror is null ? source.GeometryKey : named.GeometryKey,
            Fault: source.Fault,
            Placement: Placements.Stored(copy.Placement),
            Source: source.Handle.Id,
            Mirror: named.Mirror)).ToList();
        var outputs = new Outputs(new Dictionary<string, object?>
        {
            ["bodyIds"] = copies.Select(copy => copy.Handle).ToList(),
            ["sourceId"] = source.Handle.Id,
        });
        return Task.FromResult(CommandHandlerResult.Success(outputs, createdBodies: bodies));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
