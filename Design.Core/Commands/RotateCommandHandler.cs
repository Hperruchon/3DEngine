using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0112 (TASK-0335): the command that turns a body, in the form of TranslateCommandHandler.
public sealed class RotateCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "Rotate";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["qw"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
            ["qx"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
            ["qy"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
            ["qz"] = new("number", Required: true, Unit: UnitKinds.Quaternion),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (RotateCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["qw"] = typed.Qw,
            ["qx"] = typed.Qx,
            ["qy"] = typed.Qy,
            ["qz"] = typed.Qz,
        };
    }

    public Command Create(CommandInput input) => new RotateCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Qw = (double)input.Parameters["qw"]!,
        Qx = (double)input.Parameters["qx"]!,
        Qy = (double)input.Parameters["qy"]!,
        Qz = (double)input.Parameters["qz"]!,
    };

    // ADR-0112 item 2: the turn of the command, or null for a quaternion that gives no turn. Each reader of a Rotate
    // (this handler, the regeneration, the owned kernel and the frame of a datum) takes the turn from here.
    public static Rotation? Turn(RotateCommand rotate) => Rotation.FromQuaternion(rotate.Qw, rotate.Qx, rotate.Qy, rotate.Qz);

    // ADR-0114 item 1 (finding E201, TASK-0339): a quaternion that gives no turn, with four finite parts, one of them not
    // zero, and a finite sum of squares. With such parts FromQuaternion refuses only a sum below its limit, so the code tells
    // that case. The sum can round to zero: the square of 1e-162 is below the smallest double.
    private static bool TooSmall(RotateCommand rotate)
    {
        double[] parts = [rotate.Qw, rotate.Qx, rotate.Qy, rotate.Qz];
        var s = (rotate.Qw * rotate.Qw) + (rotate.Qx * rotate.Qx) + (rotate.Qy * rotate.Qy) + (rotate.Qz * rotate.Qz);
        return parts.All(double.IsFinite) && parts.Any(part => part != 0) && double.IsFinite(s);
    }

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var rotate = (RotateCommand)command;

        // The order of the checks of Translate: the operand, the kind of the body, the values, the capability.
        var source = document.Bodies.FirstOrDefault(b => b.Handle.Id == rotate.BodyId);
        if (source is null)
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.GeomBodyNotFound, $"No body with id '{rotate.BodyId}' exists in the Document.")));

        // ADR-0112 item 1: a mesh body of an STL file does not move, so it does not turn.
        if (!source.HasExactSolid())
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.MeshUnsupported, $"The body '{rotate.BodyId}' is a mesh body of an STL file, which does not turn (ADR-0112 item 1).")));

        // ADR-0227 item 6 (phase K32, TASK-0539, the answer Q2 A): the joint gives the place of its tight child, so a Rotate of the
        // child is refused, as a PlaceBody of the child is.
        if (JointTree.HolderOf(document, source.Handle.Id) is { } holder)
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.JointPlaced,
                $"The body '{source.Handle.Id}' is the child of the joint '{holder.Id}', and the joint gives its placement: make the joint loose, or turn its parent (ADR-0227 item 6).")));

        if (Turn(rotate) is not { } turn)
            return Task.FromResult(CommandHandlerResult.Failure(TooSmall(rotate)
                ? new ErrorDetail(
                    DiagnosticCodes.GeomQuaternionTooSmall,
                    "Rotate requires qw² + qx² + qy² + qz² of at least 2^-969; smaller parts round the turn into a scale (ADR-0114 item 1).")
                : new ErrorDetail(
                    DiagnosticCodes.GeomInvalidParam,
                    "Rotate requires qw, qx, qy and qz finite and not all zero, with a finite turn (ADR-0112 item 2).")));

        if (backend.TryGet<ITransformOps>() is not { } transform)
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.GeomCapMissing, "Active backend does not implement ITransformOps; cannot turn a body.")));

        var handle = new BodyHandle(rotate.CommandId);
        try
        {
            // ADR-0037 item 2: the solid of the body, under its geometry key. ADR-0191 item 6 (TASK-0474): the shape in its place,
            // so the new body has the identity.
            transform.Rotate(handle, new BodyHandle(Placements.Operand(transform, handle.Id, source)), turn);
        }
        catch (Exception ex)
        {
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to turn the body: {ex.Message}")));
        }

        var outputs = new Outputs(new Dictionary<string, object?>
        {
            ["bodyId"] = handle.Id,
        });

        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            createdBodies: new[] { new BodyRecord(handle, "Solid", source.Name, source.Visible, Role: source.Role) /* ADR-0197 item 2 */ },
            consumedBodies: new[] { new BodyHandle(rotate.BodyId) },
            changes: HardwareResults.InNewFrame(document, source, turn)));
    }
}
