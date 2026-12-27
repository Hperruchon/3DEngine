using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0616 (row B5.2, TASK-1225): the command that gives a hollow box the walls, the groove and the opening of a lid that slides, or the knuckles of a hinge (ADR-0620). LidPair gives
// the solids and each refusal of a size.
public sealed class CutForLidCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "CutForLid";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = Fields("bodyId");

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid") };

    // The fields of CutForLid and of SetLid, which differ in the first one only.
    internal static IReadOnlyDictionary<string, FieldSchema> Fields(string id)
    {
        var fields = new Dictionary<string, FieldSchema>
        {
            [id] = new("guid", Required: true),
            ["kind"] = new("string", Required: true),
            ["openFace"] = new("string", Required: true),
            ["gapFunction"] = new("string", Required: true),
        };
        foreach (var axis in (string[])["directionX", "directionY", "directionZ"])
            fields[axis] = new("number", Required: true, Unit: UnitKinds.Direction);
        foreach (var size in (string[])["wallSide", "grooveDepth", "grooveHeight", "lidThickness", "lipThickness"])
            fields[size] = new("number", Required: false, Unit: UnitKinds.Length);
        foreach (var extra in (string[])["lipRise", "lidLengthExtra", "lidWidthExtra"])
            fields[extra] = new("number", Required: false, Unit: UnitKinds.Length);
        fields["catch"] = new("string", Required: false);
        foreach (var size in (string[])["armLength", "armWidth", "slitWidth", "hookLength", "notchLength", "notchDepth", "bumpHeight", "bumpCrest",
            "pinDiameter", "pinLength", "knuckleDiameter", "knuckleWidth", "lidHeight", "wall", "rimDepth", "rimThickness", "gap"])
            fields[size] = new("number", Required: false, Unit: UnitKinds.Length);
        fields["knuckleCount"] = new("integer", Required: false, Unit: UnitKinds.Count);
        return fields;
    }

    // ADR-0015 item 11: the parameters that Create reads. An absent field writes nothing.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (CutForLidCommand)command;
        return Encoded("bodyId", typed.BodyId, typed);
    }

    internal static IReadOnlyDictionary<string, object?> Encoded(string id, Guid value, CutForLidCommand typed)
    {
        var fields = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            [id] = value,
            ["kind"] = typed.Kind,
            ["openFace"] = typed.OpenFace,
            ["directionX"] = typed.DirectionX,
            ["directionY"] = typed.DirectionY,
            ["directionZ"] = typed.DirectionZ,
        };
        Add(LidPair.SlideSizes(typed));
        if (typed.LipRise is { } rise)
            fields["lipRise"] = rise;
        fields["gapFunction"] = typed.GapFunction;
        if (typed.LidLengthExtra is { } length)
            fields["lidLengthExtra"] = length;
        if (typed.LidWidthExtra is { } width)
            fields["lidWidthExtra"] = width;
        if (typed.Catch is { } word)
            fields["catch"] = word;
        Add(LidPair.CatchSizes(typed));
        Add(LidPair.HingeSizes(typed));
        Add(LidPair.RimSizes(typed));
        if (typed.KnuckleCount is { } count)
            fields["knuckleCount"] = count;
        return fields;

        void Add(IEnumerable<(string Name, double? Value)> sizes)
        {
            foreach (var (name, size) in sizes)
            {
                if (size is { } number)
                    fields[name] = number;
            }
        }
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => Read(input, "bodyId");

    internal static CutForLidCommand Read(CommandInput input, string id) => new()
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters[id]!,
        Kind = (string)input.Parameters["kind"]!,
        OpenFace = (string)input.Parameters["openFace"]!,
        DirectionX = (double)input.Parameters["directionX"]!,
        DirectionY = (double)input.Parameters["directionY"]!,
        DirectionZ = (double)input.Parameters["directionZ"]!,
        WallSide = input.Parameters.GetValueOrDefault("wallSide") as double?,
        GrooveDepth = input.Parameters.GetValueOrDefault("grooveDepth") as double?,
        GrooveHeight = input.Parameters.GetValueOrDefault("grooveHeight") as double?,
        LidThickness = input.Parameters.GetValueOrDefault("lidThickness") as double?,
        LipThickness = input.Parameters.GetValueOrDefault("lipThickness") as double?,
        LipRise = input.Parameters.GetValueOrDefault("lipRise") as double?,
        GapFunction = (string)input.Parameters["gapFunction"]!,
        LidLengthExtra = input.Parameters.GetValueOrDefault("lidLengthExtra") as double?,
        LidWidthExtra = input.Parameters.GetValueOrDefault("lidWidthExtra") as double?,
        Catch = input.Parameters.GetValueOrDefault("catch") as string,
        ArmLength = input.Parameters.GetValueOrDefault("armLength") as double?,
        ArmWidth = input.Parameters.GetValueOrDefault("armWidth") as double?,
        SlitWidth = input.Parameters.GetValueOrDefault("slitWidth") as double?,
        HookLength = input.Parameters.GetValueOrDefault("hookLength") as double?,
        NotchLength = input.Parameters.GetValueOrDefault("notchLength") as double?,
        NotchDepth = input.Parameters.GetValueOrDefault("notchDepth") as double?,
        BumpHeight = input.Parameters.GetValueOrDefault("bumpHeight") as double?,
        BumpCrest = input.Parameters.GetValueOrDefault("bumpCrest") as double?,
        PinDiameter = input.Parameters.GetValueOrDefault("pinDiameter") as double?,
        PinLength = input.Parameters.GetValueOrDefault("pinLength") as double?,
        KnuckleDiameter = input.Parameters.GetValueOrDefault("knuckleDiameter") as double?,
        KnuckleWidth = input.Parameters.GetValueOrDefault("knuckleWidth") as double?,
        KnuckleCount = input.Parameters.GetValueOrDefault("knuckleCount") as long?,
        LidHeight = input.Parameters.GetValueOrDefault("lidHeight") as double?,
        Wall = input.Parameters.GetValueOrDefault("wall") as double?,
        RimDepth = input.Parameters.GetValueOrDefault("rimDepth") as double?,
        RimThickness = input.Parameters.GetValueOrDefault("rimThickness") as double?,
        Gap = input.Parameters.GetValueOrDefault("gap") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var cut = (CutForLidCommand)command;
        var operand = document.Bodies.FirstOrDefault(body => body.Handle.Id == cut.BodyId);
        if (operand is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{cut.BodyId}' exists in the Document.");
        if (operand.OwnFault() is { } broken)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{operand.Handle.Id}' has the fault {broken.Code}, so its solid comes from an earlier state and it cannot take a lid.");

        var (shape, code, message) = LidPair.Of(cut, KernelWalk.Of(document).Graph);
        if (shape is null)
            return Failure(code!, message!);
        if (shape.Box(document.DocumentId, cut) is not { } result)
            return Failure(DiagnosticCodes.LidNoRoom, $"The cut for the lid leaves nothing of the body '{operand.Handle.Id}'.");
        var (calls, missing) = shape.Calls(backend);
        if (calls is null)
            return Failure(DiagnosticCodes.GeomCapMissing, $"Cannot cut a body for a lid: {missing}.");

        var handle = new BodyHandle(cut.CommandId);
        try
        {
            calls(handle.Id);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to cut the body for a lid: {ex.Message}");
        }

        // The result takes the name, the visibility, the placement and the role of the body, as a HollowBody does.
        var (datums, warnings) = Sketch.FaceGone.After(document, operand, handle.Id, result);
        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id }),
            diagnostics: warnings,
            createdBodies: [new BodyRecord(handle, "Solid", operand.Name, operand.Visible, Placement: operand.Placement, Role: operand.Role)],
            consumedBodies: [new BodyHandle(cut.BodyId)],
            changedDatums: datums));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
