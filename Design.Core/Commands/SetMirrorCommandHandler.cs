using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0617 item 7 (row B6.6, TASK-1227): the command of another plane for a mirror. The plane obeys the law of the first apply, on the body before the step.
public sealed class SetMirrorCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetMirror";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>(MirrorBodyCommandHandler.PlaneFields)
    {
        ["mirrorId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["mirrorId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(MirrorBodyCommandHandler.EncodePlane((SetMirrorCommand)command), StringComparer.Ordinal) { ["mirrorId"] = ((SetMirrorCommand)command).MirrorId };

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetMirrorCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        MirrorId = (Guid)input.Parameters["mirrorId"]!,
        Plane = input.Parameters.GetValueOrDefault("plane") as string,
        DatumId = input.Parameters.GetValueOrDefault("datumId") as Guid?,
        FeatureId = input.Parameters.GetValueOrDefault("featureId") as Guid?,
        Element = input.Parameters.GetValueOrDefault("element") as string,
        ItemId = input.Parameters.GetValueOrDefault("itemId") as Guid?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetMirrorCommand)command;
        if (MirrorPlane.Fault(set) is { } wrong)
            return Failure(DiagnosticCodes.MirrorPlane, wrong);

        // An identifier that is not a mirror in effect goes to the refusal of Apply.
        if (FeatureList.Of(document).Step(set.MirrorId)?.Mirror(set) is not { } mirror)
            return Task.FromResult(Rebuilt());
        return mirror.Mode == MirrorBodyCommand.Joined ? Joined(mirror) : Moved(mirror);

        // The copy takes the place and the mirror that MirrorBody would give now, and the bodies that a joint holds on it follow, as after a PlaceBody.
        Task<CommandHandlerResult> Moved(MirrorBodyCommand mirror)
        {
            if (document.Bodies.FirstOrDefault(body => body.Handle.Id == set.MirrorId) is not { } copy)
                return Failure(DiagnosticCodes.FeatureNotFound, $"The mirrored copy '{set.MirrorId}' is not in the project now.");
            if (JointTree.HolderOf(document, copy.Handle.Id) is { } joint)
                return Failure(DiagnosticCodes.JointPlaced, $"The body '{copy.Handle.Id}' is the child of the joint '{joint.Id}', and the joint gives its placement.");
            if (KernelProjection.Source(FeatureGraph.Of(document), mirror.BodyId) is not { } source)
                return Failure(DiagnosticCodes.InstanceSourceGone, $"The source '{mirror.BodyId}' of the mirrored copy '{copy.Handle.Id}' is gone.");
            var (made, error) = MirrorBodyCommandHandler.Copy(set, source, copy.Handle.Id, document, backend);
            if (made is null)
                return Task.FromResult(CommandHandlerResult.Failure(error!));
            List<BodyRecord> changed = [copy with { Placement = made.Placement, Mirror = made.Mirror, Geometry = made.Geometry, Fault = made.Fault }];
            changed.AddRange(JointTree.Below(document, document.Joints, copy.Handle.Id, Placements.Of(made)));
            return Task.FromResult(CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["mirrorId"] = set.MirrorId }), changedBodies: changed));
        }

        Task<CommandHandlerResult> Joined(MirrorBodyCommand mirror)
        {
            var walk = KernelWalk.Of(document);
            var (before, reason) = KernelProjection.Solid(walk, mirror.BodyId);
            if (before is null)
                return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body before the mirror '{set.MirrorId}', so repair the earlier step first: {reason}");
            var (half, after, code, message) = JoinedMirror.Made(mirror, before, walk, walk.Graph.Placement(mirror.BodyId, walk.Graph.Order(mirror.CommandId)));
            if (half is null)
                return Failure(code!, message!);

            // A record that names a face that leaves would point at nothing. When the present mirror has no solid, each face of the body or of the mirror counts.
            var made = KernelProjection.Tags(after!);
            var now = KernelProjection.Solid(walk, set.MirrorId).Solid is { } solid ? KernelProjection.Tags(solid) : null;
            var body = KernelProjection.Tags(before);
            if (FaceReaders.Record(document, face => Leaves(new FaceTag(face.FeatureId, face.Element, face.ItemId))) is { } reader)
                return Failure(DiagnosticCodes.FeatureNotRemovable, $"{reader} names a face that the new plane of the mirror '{set.MirrorId}' takes out. Change it or remove it first.");
            return Task.FromResult(Rebuilt());

            bool Leaves(FaceTag tag) => !made.Contains(tag) && (now?.Contains(tag) ?? (tag.Feature == set.MirrorId || body.Contains(tag)));
        }

        CommandHandlerResult Rebuilt() => PrimitiveSize.Apply(set, document, backend, set.MirrorId, "MirrorBody", "mirrorId", PrimitiveSize.Feature);
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
