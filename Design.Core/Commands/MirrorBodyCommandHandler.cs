using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0617 (row B6.6, TASK-1227): the command of the mirror. A new copy follows its source as an instance does, and a joined mirror is a step of the body.
public sealed class MirrorBodyCommandHandler : ICommandHandler, ICommandEncoder
{
    // The fields of the plane, which SetMirror has too.
    internal static readonly IReadOnlyDictionary<string, FieldSchema> PlaneFields = new Dictionary<string, FieldSchema>
    {
        ["plane"] = new("string"),
        ["datumId"] = new("guid"),
        ["featureId"] = new("guid"),
        ["element"] = new("string"),
        ["itemId"] = new("guid"),
    };

    public string CommandName => "MirrorBody";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>(PlaneFields)
    {
        ["bodyId"] = new("guid", Required: true),
        ["mode"] = new("string", Required: true),
    };

    // NotTaken is there for a new copy only: the things of the source that the copy does not have (item 8).
    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
            ["notTaken"] = new("array"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (MirrorBodyCommand)command;
        return new Dictionary<string, object?>(EncodePlane(typed), StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["mode"] = typed.Mode,
        };
    }

    internal static Dictionary<string, object?> EncodePlane(IMirrorPlane plane) => new(StringComparer.Ordinal)
    {
        ["plane"] = plane.Plane,
        ["datumId"] = plane.DatumId,
        ["featureId"] = plane.FeatureId,
        ["element"] = plane.Element,
        ["itemId"] = plane.ItemId,
    };

    // Per ADR-0016.
    public Command Create(CommandInput input) => new MirrorBodyCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Mode = (string)input.Parameters["mode"]!,
        Plane = input.Parameters.GetValueOrDefault("plane") as string,
        DatumId = input.Parameters.GetValueOrDefault("datumId") as Guid?,
        FeatureId = input.Parameters.GetValueOrDefault("featureId") as Guid?,
        Element = input.Parameters.GetValueOrDefault("element") as string,
        ItemId = input.Parameters.GetValueOrDefault("itemId") as Guid?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var mirror = (MirrorBodyCommand)command;
        if (mirror.Mode is not (MirrorBodyCommand.NewPart or MirrorBodyCommand.Joined))
            return Failure(DiagnosticCodes.GeomInvalidParam, $"The mode '{mirror.Mode}' is not '{MirrorBodyCommand.NewPart}' or '{MirrorBodyCommand.Joined}'.");
        if (MirrorPlane.Fault(mirror) is { } wrong)
            return Failure(DiagnosticCodes.MirrorPlane, wrong);
        if (mirror.Mode == MirrorBodyCommand.Joined)
            return Joined(mirror, document, backend);

        var (copy, error) = Copy(mirror, mirror.BodyId, mirror.CommandId, document, backend);
        return Task.FromResult(copy is null
            ? CommandHandlerResult.Failure(error!)
            : CommandHandlerResult.Success(
                new Outputs(new Dictionary<string, object?> { ["bodyId"] = mirror.CommandId, ["notTaken"] = NotTaken(document, mirror.BodyId) }),
                createdBodies: [copy]));
    }

    // Item 3: the record of the copy of a live body, or the refusal. SetMirror takes its place and its mirror from the same function.
    internal static (BodyRecord? Copy, ErrorDetail? Error) Copy(IMirrorPlane mirror, Guid bodyId, Guid copyId, Document document, IGeometryBackend backend)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == bodyId) is not { } named)
            return Refused(DiagnosticCodes.GeomBodyNotFound, $"No live body has the id '{bodyId}'.");
        // The copy of an instance has the source of that instance.
        var source = named.Source is { } root
            ? KernelProjection.Source(FeatureGraph.Of(document), root) is { } end ? document.Bodies.FirstOrDefault(body => body.Handle.Id == end) : null
            : named;
        if (source is null)
            return Refused(DiagnosticCodes.InstanceSourceGone, $"The instance '{bodyId}' has no live source, so it gives no copy.");
        if (!source.HasExactSolid())
            return Refused(DiagnosticCodes.MeshUnsupported, $"The body '{bodyId}' is a mesh body of an STL file, and a mirror needs a solid with faces.");
        if ((named.OwnFault() ?? source.OwnFault()) is { } broken)
            return Refused(DiagnosticCodes.GeomBodyFaulted, $"The body '{bodyId}' has the fault {broken.Code}, so its solid comes from an earlier state and it gives no copy.");
        if (mirror.DatumId is { } datum && document.Datums.FirstOrDefault(item => item.Id == datum) is { Fault: { } fault })
            return Refused(DiagnosticCodes.MirrorPlane, $"The datum '{datum}' has the fault {fault.Code}, so its plane comes from an earlier state.");

        var walk = KernelWalk.Of(document);
        var (plane, reason) = MirrorPlane.Of(mirror, walk, Placements.Of(named),
            () => KernelProjection.Solid(walk, bodyId), () => KernelProjection.CurvesOf(walk, bodyId));
        if (plane is not { } about)
            return Refused(DiagnosticCodes.MirrorPlane, reason!);
        var (placement, normal) = Mirrors.Copy(named, about);
        if (Placements.Turn(placement) is null || !(double.IsFinite(placement.Dx) && double.IsFinite(placement.Dy) && double.IsFinite(placement.Dz)))
            return Refused(DiagnosticCodes.GeomInvalidParam, "The place of the copy has a number that is too large.");

        var key = source.GeometryKey;
        if (normal is not null)
        {
            (key, var failure) = Mirrors.Held(backend, source.GeometryKey, normal);
            if (failure is not null)
                return Refused(DiagnosticCodes.GeomNativeOp, $"The mirror of the body '{bodyId}' fails: {failure}");
        }

        return (new BodyRecord(new BodyHandle(copyId), BodyRecord.InstanceKind, Geometry: key, Fault: source.Fault,
            Placement: Placements.Stored(placement), Source: source.Handle.Id, Role: named.Role, Mirror: normal), null);
    }

    private static Task<CommandHandlerResult> Joined(MirrorBodyCommand mirror, Document document, IGeometryBackend backend)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == mirror.BodyId) is not { } operand)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No live body has the id '{mirror.BodyId}'.");
        if (!operand.HasExactSolid())
            return Failure(DiagnosticCodes.MeshUnsupported, $"The body '{mirror.BodyId}' is a mesh body of an STL file, and a mirror needs a solid with faces.");
        if (operand.OwnFault() is { } broken)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{mirror.BodyId}' has the fault {broken.Code}, so its solid comes from an earlier state and it takes no mirror.");
        var (local, reason) = KernelProjection.OfRecord(document, operand, local: true);
        if (local is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body '{mirror.BodyId}': {reason}");
        var (half, result, code, message) = JoinedMirror.Made(mirror, local, KernelWalk.Of(document), Placements.Of(operand));
        if (half is null)
            return Failure(code!, message!);
        if (backend.TryGet<ISolidMeshOps>() is not { } mesh || backend.TryGet<ITessellationOps>() is not { } triangles || backend.TryGet<IBooleanOps>() is not { } boolean)
            return Failure(DiagnosticCodes.GeomCapMissing, "Active backend does not implement ISolidMeshOps, ITessellationOps and IBooleanOps; cannot join a mirror.");

        var handle = new BodyHandle(mirror.CommandId);
        try
        {
            half.Run(mesh, triangles, boolean, operand.GeometryKey, handle.Id);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to join the mirror: {ex.Message}");
        }

        // The result takes the name, the visibility, the placement and the role of the body, as a Hole does.
        var (datums, warnings) = FaceGone.After(document, operand, handle.Id, result!);
        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id }),
            diagnostics: warnings,
            createdBodies: [new BodyRecord(handle, "Solid", operand.Name, operand.Visible, Placement: operand.Placement, Role: operand.Role)],
            consumedBodies: [new BodyHandle(mirror.BodyId)],
            changedDatums: datums));
    }

    // Item 8: what the source has and the copy does not take. A joint, a fit and a screw name one body, and a typed mass is a measure of one body.
    private static List<string> NotTaken(Document document, Guid bodyId)
    {
        var words = new List<string>();
        if (document.Joints.Any(joint => joint.ParentBodyId == bodyId || joint.ChildBodyId == bodyId))
            words.Add("joints");
        var fits = ((IDocumentView)document).Records<FitRecord>().SelectMany(fit => new[] { fit.FaceA, fit.FaceB }).Select(face => new FaceTag(face.FeatureId, face.Element, face.ItemId)).ToList();
        if (fits.Count > 0 && KernelProjection.Solid(KernelWalk.Of(document), bodyId).Solid is { } solid && KernelProjection.Tags(solid).Overlaps(fits))
            words.Add("fits");
        var body = document.Bodies.First(item => item.Handle.Id == bodyId);
        if (((IDocumentView)document).Records<Contracts.Fasteners.ScrewRecord>().Any(screw => screw.BodyId == GroupResults.Identity(body)))
            words.Add("screws");
        if (((IDocumentView)document).Records<Contracts.Fasteners.HardwareRecord>().Any(hardware => hardware.BodyId == GroupResults.Identity(body)))
            words.Add("hardware");
        if (MakingResults.Of(document, body).Making?.Mass is not null)
            words.Add("mass");
        return words;
    }

    private static (BodyRecord? Copy, ErrorDetail? Error) Refused(string code, string message) => (null, new ErrorDetail(code, message));

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
