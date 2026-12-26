using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0606 (row B6.2, TASK-1209): the command of a row of ribs. It reads the face in the owned kernel, it adds one prism for each piece of a rib,
// in the backend and in the kernel (RaisedRibs), and it accepts the step only when each rib is whole on the body.
public sealed class RepeatShapeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RepeatShape";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["featureId"] = new("guid", Required: true),
            ["element"] = new("string", Required: true),
            ["itemId"] = new("guid"),
            ["shape"] = new("string", Required: true),
            ["section"] = new("string"),
            ["width"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["height"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["directionX"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["directionY"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["directionZ"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["mode"] = new("string"),
            ["pitch"] = new("number", Unit: UnitKinds.Length),
            ["count"] = new("integer", Unit: UnitKinds.Count),
            ["margin"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["marginLow"] = new("number", Unit: UnitKinds.Length),
            ["marginHigh"] = new("number", Unit: UnitKinds.Length),
            ["clearance"] = new("number", Unit: UnitKinds.Length),
            ["pitch2"] = new("number", Unit: UnitKinds.Length),
            ["count2"] = new("integer", Unit: UnitKinds.Count),
            ["skip"] = new("string"),
        };

    // Item 2: the row that the engine made: the count of the ribs, the real pitch and the real space between two ribs. One rib has no pitch.
    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
            ["copies"] = new("integer", Unit: UnitKinds.Count),
            ["pitch"] = new("number", Unit: UnitKinds.Length),
            ["space"] = new("number", Unit: UnitKinds.Length),
            ["along"] = new("integer", Unit: UnitKinds.Count),
            ["across"] = new("integer", Unit: UnitKinds.Count),
            ["pitch2"] = new("number", Unit: UnitKinds.Length),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (RepeatShapeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["featureId"] = typed.FeatureId,
            ["element"] = typed.Element,
            ["itemId"] = typed.ItemId,
            ["shape"] = typed.Shape,
            ["section"] = typed.Section,
            ["width"] = typed.Width,
            ["height"] = typed.Height,
            ["directionX"] = typed.DirectionX,
            ["directionY"] = typed.DirectionY,
            ["directionZ"] = typed.DirectionZ,
            ["mode"] = typed.Mode,
            ["pitch"] = typed.Pitch,
            ["count"] = typed.Count,
            ["margin"] = typed.Margin,
            ["marginLow"] = typed.MarginLow,
            ["marginHigh"] = typed.MarginHigh,
            ["clearance"] = typed.Clearance,
            ["pitch2"] = typed.Pitch2,
            ["count2"] = typed.Count2,
            ["skip"] = typed.Skip,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new RepeatShapeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        FeatureId = (Guid)input.Parameters["featureId"]!,
        Element = (string)input.Parameters["element"]!,
        ItemId = input.Parameters.GetValueOrDefault("itemId") as Guid?,
        Shape = (string)input.Parameters["shape"]!,
        Section = input.Parameters.GetValueOrDefault("section") as string,
        Width = (double)input.Parameters["width"]!,
        Height = (double)input.Parameters["height"]!,
        DirectionX = (double)input.Parameters["directionX"]!,
        DirectionY = (double)input.Parameters["directionY"]!,
        DirectionZ = (double)input.Parameters["directionZ"]!,
        Mode = input.Parameters.GetValueOrDefault("mode") as string,
        Pitch = input.Parameters.GetValueOrDefault("pitch") as double?,
        Count = input.Parameters.GetValueOrDefault("count") as long?,
        Margin = (double)input.Parameters["margin"]!,
        MarginLow = input.Parameters.GetValueOrDefault("marginLow") as double?,
        MarginHigh = input.Parameters.GetValueOrDefault("marginHigh") as double?,
        Clearance = input.Parameters.GetValueOrDefault("clearance") as double?,
        Pitch2 = input.Parameters.GetValueOrDefault("pitch2") as double?,
        Count2 = input.Parameters.GetValueOrDefault("count2") as long?,
        Skip = input.Parameters.GetValueOrDefault("skip") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var repeat = (RepeatShapeCommand)command;
        if (RaisedRibs.ValueFault(repeat) is { } wrong)
            return Failure(DiagnosticCodes.RepeatValueInvalid, wrong);

        var operand = document.Bodies.FirstOrDefault(body => body.Handle.Id == repeat.BodyId);
        if (operand is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{repeat.BodyId}' exists in the Document.");
        if (!operand.HasExactSolid())
            return Failure(DiagnosticCodes.MeshUnsupported, $"The body '{operand.Handle.Id}' is a mesh body of an STL file: it has triangles, and no face with a name.");
        if (operand.OwnFault() is { } broken)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{operand.Handle.Id}' has the fault {broken.Code}, so its solid comes from an earlier state and it takes no ribs.");
        var (local, reason) = KernelProjection.OfRecord(document, operand, local: true);
        if (local is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body '{operand.Handle.Id}': {reason}");

        var (ribs, result, code, message) = RaisedRibs.Made(repeat, local, KernelWalk.Of(document));
        if (ribs is null)
            return Failure(code!, message!);

        if (backend.TryGet<ISolidMeshOps>() is not { } mesh || backend.TryGet<IBooleanOps>() is not { } boolean)
            return Failure(DiagnosticCodes.GeomCapMissing, "Active backend does not implement ISolidMeshOps and IBooleanOps; cannot repeat a shape.");

        var handle = new BodyHandle(repeat.CommandId);
        try
        {
            ribs.Run(mesh, boolean, local, operand.GeometryKey, handle.Id);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to repeat the shape: {ex.Message}");
        }

        // The result takes the name, the visibility, the placement and the role of the body, as a Hole does.
        var (datums, warnings) = Sketch.FaceGone.After(document, operand, handle.Id, result!);
        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?>
            {
                ["bodyId"] = handle.Id,
                ["copies"] = (long)ribs.Copies.Count,
                ["pitch"] = ribs.Row.Pitch?.ToDouble(),
                ["space"] = ribs.Row.Space?.ToDouble(),
                ["along"] = ribs.Second is null ? null : (long)ribs.Row.Copies,
                ["across"] = (long?)ribs.Second?.Copies,
                ["pitch2"] = ribs.Second?.Pitch?.ToDouble(),
            }),
            diagnostics: ribs.CutWarning(handle.Id) is { } cut ? [cut, .. warnings] : warnings,
            createdBodies: [new BodyRecord(handle, "Solid", operand.Name, operand.Visible, Placement: operand.Placement, Role: operand.Role)],
            consumedBodies: [new BodyHandle(repeat.BodyId)],
            changedDatums: datums));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
