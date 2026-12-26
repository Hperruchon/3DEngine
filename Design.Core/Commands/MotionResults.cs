using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0808 item 1 to 3 (row S3.3, TASK-1627): the shared fields, checks and results of the commands of a motion.
internal static class MotionResults
{
    public static IReadOnlyDictionary<string, FieldSchema> Fields { get; } = new Dictionary<string, FieldSchema>
    {
        ["name"] = new("string", Required: true),
        ["orders"] = new("string", Required: true),
        ["heldBodyIds"] = new("string", Required: true),
        ["weightX"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["weightY"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["weightZ"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["acceptedDelay"] = new("number", Unit: UnitKinds.Time),
        ["allowedGap"] = new("number", Unit: UnitKinds.Length),
        ["allowedTurn"] = new("string"),
    };

    public static CommandHandlerResult NotFound(Guid id) => MechanicsResults.Failure(DiagnosticCodes.MotionNotFound, $"The project has no motion with the id '{id}'.");

    public static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.MotionInvalid, message + " (ADR-0808 item 1)");

    public static (MotionRecord? Motion, CommandHandlerResult? Refusal) Motion(
        Document document, Guid id, string name, string orders, string held, (double X, double Y, double Z) weight, double? delay, double? gap, string? turn)
    {
        if (name.Length == 0 || BodyNames.Refusal(name) is not null)
            return (null, Invalid(BodyNames.Refusal(name) ?? "A motion has a name, and this name is empty."));
        // The square of the length is finite and well above the smallest numbers, so each later calculation can divide by the length.
        var square = (weight.X * weight.X) + (weight.Y * weight.Y) + (weight.Z * weight.Z);
        if (!double.IsFinite(square) || square < 1e-200)
            return (null, Invalid("The direction of the weight has a length of 0, or a length that is too small or not finite. For a weight that pulls down, use 0, 0 and -1."));
        if (delay is { } seconds && !(double.IsFinite(seconds) && seconds >= 0))
            return (null, Invalid("The accepted delay is a number of 0 s or more."));
        if (gap is { } millimetres && !(double.IsFinite(millimetres) && millimetres >= 0))
            return (null, Invalid("The allowed gap is a number of 0 mm or more."));
        if (turn is not null && (DecimalText.Read(turn) is not { } degrees || DecimalText.Read("0")!.IsAbove(degrees)))
            return (null, Invalid($"The allowed turn '{turn}' is not a decimal number of 0 degrees or more, such as 0.5."));

        var (bodies, fault) = Held(document, held);
        if (fault is not null)
            return (null, fault);
        var (text, reason) = OrderText.Read(orders, joint => JointResults.Find(document, joint)?.Kind,
            component => document.FindRecord(typeof(ComponentRecord), component) is not null);
        return reason is not null
            ? (null, MechanicsResults.Failure(DiagnosticCodes.MotionOrderInvalid, reason + " (ADR-0808 item 2)"))
            : (new MotionRecord(id, name, text!, bodies!, weight.X, weight.Y, weight.Z, delay, gap, turn), null);
    }

    // Item 3: with no floor, a machine that nothing holds falls, so a motion names one held body or more. ADR-0810 item 6 (row S7.5, TASK-1632): with a floor, the machine can
    // stand on it, so the list can be empty.
    private static (IReadOnlyList<Guid>? Bodies, CommandHandlerResult? Fault) Held(Document document, string held)
    {
        if (string.IsNullOrWhiteSpace(held))
            return FloorResults.Of(document) is not null ? ([], null) : (null, MechanicsResults.Failure(DiagnosticCodes.MotionNoHolder, "No body is held, and the project has no floor, so nothing holds the machine. Give one body or more in heldBodyIds, or a floor with SetFloor (ADR-0808 item 3)."));
        var bodies = new List<Guid>();
        foreach (var item in held.Split(','))
        {
            if (!Guid.TryParse(item.Trim(), out var id) || BodyOf(document, id) is not { } body)
                return (null, MechanicsResults.Failure(DiagnosticCodes.MakingBodyNotFound, $"The held body '{item}' is not a live body (ADR-0808 item 3)."));
            var origin = MakingResults.OriginOf(body);
            if (bodies.Contains(origin))
                return (null, Invalid($"The body '{item}' is in heldBodyIds two times."));
            bodies.Add(origin);
        }

        return (bodies, null);
    }

    // A body has a new identifier after a cut or a move, and its origin stays. The two name it.
    public static BodyRecord? BodyOf(Document document, Guid id)
        => document.Bodies.FirstOrDefault(body => body.Handle.Id == id) ?? document.Bodies.FirstOrDefault(body => MakingResults.OriginOf(body) == id);
}
