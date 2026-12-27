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

// ADR-0616 item 6 (row B5.2, TASK-1225): the new values of a CutForLid. The box is cut again and each lid of the cut is made again, in one command.
public sealed class SetLidCommandHandler : ICommandHandler, ICommandEncoder
{
    private static readonly PrimitiveSize.Codes Codes = new(DiagnosticCodes.FeatureIdInUse, DiagnosticCodes.LidNotFound, DiagnosticCodes.FeatureRebuildFailed);

    public string CommandName => "SetLid";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = CutForLidCommandHandler.Fields("cutId");

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["cutId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetLidCommand)command;
        return CutForLidCommandHandler.Encoded("cutId", typed.CutId, new CutForLidCommand
        {
            CommandId = typed.CommandId,
            BodyId = typed.CutId,
            Kind = typed.Kind,
            OpenFace = typed.OpenFace,
            DirectionX = typed.DirectionX,
            DirectionY = typed.DirectionY,
            DirectionZ = typed.DirectionZ,
            WallSide = typed.WallSide,
            GrooveDepth = typed.GrooveDepth,
            GrooveHeight = typed.GrooveHeight,
            LidThickness = typed.LidThickness,
            LipThickness = typed.LipThickness,
            LipRise = typed.LipRise,
            GapFunction = typed.GapFunction,
            LidLengthExtra = typed.LidLengthExtra,
            LidWidthExtra = typed.LidWidthExtra,
            Catch = typed.Catch,
            ArmLength = typed.ArmLength,
            ArmWidth = typed.ArmWidth,
            SlitWidth = typed.SlitWidth,
            HookLength = typed.HookLength,
            NotchLength = typed.NotchLength,
            NotchDepth = typed.NotchDepth,
            BumpHeight = typed.BumpHeight,
            BumpCrest = typed.BumpCrest,
            PinDiameter = typed.PinDiameter,
            PinLength = typed.PinLength,
            KnuckleDiameter = typed.KnuckleDiameter,
            KnuckleWidth = typed.KnuckleWidth,
            KnuckleCount = typed.KnuckleCount,
            LidHeight = typed.LidHeight,
            Wall = typed.Wall,
            RimDepth = typed.RimDepth,
            RimThickness = typed.RimThickness,
            Gap = typed.Gap,
        });
    }

    // Per ADR-0016.
    public Command Create(CommandInput input)
    {
        var cut = CutForLidCommandHandler.Read(input, "cutId");
        return new SetLidCommand
        {
            CommandId = cut.CommandId,
            ExpectedDocumentVersion = cut.ExpectedDocumentVersion,
            CutId = cut.BodyId,
            Kind = cut.Kind,
            OpenFace = cut.OpenFace,
            DirectionX = cut.DirectionX,
            DirectionY = cut.DirectionY,
            DirectionZ = cut.DirectionZ,
            WallSide = cut.WallSide,
            GrooveDepth = cut.GrooveDepth,
            GrooveHeight = cut.GrooveHeight,
            LidThickness = cut.LidThickness,
            LipThickness = cut.LipThickness,
            LipRise = cut.LipRise,
            GapFunction = cut.GapFunction,
            LidLengthExtra = cut.LidLengthExtra,
            LidWidthExtra = cut.LidWidthExtra,
            Catch = cut.Catch,
            ArmLength = cut.ArmLength,
            ArmWidth = cut.ArmWidth,
            SlitWidth = cut.SlitWidth,
            HookLength = cut.HookLength,
            NotchLength = cut.NotchLength,
            NotchDepth = cut.NotchDepth,
            BumpHeight = cut.BumpHeight,
            BumpCrest = cut.BumpCrest,
            PinDiameter = cut.PinDiameter,
            PinLength = cut.PinLength,
            KnuckleDiameter = cut.KnuckleDiameter,
            KnuckleWidth = cut.KnuckleWidth,
            KnuckleCount = cut.KnuckleCount,
            LidHeight = cut.LidHeight,
            Wall = cut.Wall,
            RimDepth = cut.RimDepth,
            RimThickness = cut.RimThickness,
            Gap = cut.Gap,
        };
    }

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetLidCommand)command;
        var target = set.CutId;

        // An identifier that is not a cut in effect goes to the refusal of Apply.
        if (ShapeStepList.Of(FeatureList.Of(document).Step(target)?.Edited(set))?.LidCut is not { } cut)
            return Task.FromResult(Rebuilt());

        var walk = KernelWalk.Of(document);
        var (shape, code, message) = LidPair.Of(cut, walk.Graph);
        if (shape is null)
            return Failure(code!, message!);
        if (shape.Box(document.DocumentId, cut) is not { } solid)
            return Failure(DiagnosticCodes.LidNoRoom, $"The cut for the lid leaves nothing of the body '{target}'.");
        if (shape.Calls(backend).Missing is { } missing)
            return Failure(DiagnosticCodes.GeomCapMissing, $"Cannot cut a body for a lid: {missing}.");

        // Another direction changes the faces of the groove or of the hinge. A record that names a face that leaves would point at nothing.
        var made = KernelProjection.Tags(solid);
        var now = KernelProjection.Solid(walk, target).Solid is { } present ? KernelProjection.Tags(present) : null;
        bool Gone(DatumReference face)
        {
            var tag = new FaceTag(face.FeatureId, face.Element, face.ItemId);
            return !made.Contains(tag) && (now?.Contains(tag) ?? tag.Feature == target);
        }

        return FaceReaders.Record(document, Gone) is { } reader
            ? Failure(DiagnosticCodes.FeatureNotRemovable, $"{reader} names a face that the new values of the CutForLid '{target}' take out. Change it or remove it first.")
            : Task.FromResult(Rebuilt());

        CommandHandlerResult Rebuilt() => PrimitiveSize.Apply(set, document, backend, target, "CutForLid", "cutId", Codes);
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
