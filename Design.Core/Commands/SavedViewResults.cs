using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Contracts.View;

namespace Design.Core.Commands;

// ADR-0317 items 2 and 3 (row B7.13, TASK-0695): the fields and the rules of the three commands of a saved view.
internal static class SavedViewResults
{
    // The distances that a view takes, in millimetres: the numbers of a picture still hold a tenth of a millimetre at the far end.
    private const double Farthest = 1_000_000, Nearest = 1;
    // The shortest direction. The window draws with floats, and a shorter one becomes 0 there.
    private const double ShortestDirection = 1e-3;
    private const double ShortestLens = 10, LongestLens = 500;
    // The part of a length that counts as nothing: a view that leans less than this shows no lean.
    private const double Flat = 1e-3;
    // The lowest sun: its height is a tenth of its length, so its shadow has an end.
    private const double LowestSun = 0.1;

    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["savedViewId"] = new("guid") };

    public static IReadOnlyDictionary<string, FieldSchema> Fields { get; } = new Dictionary<string, FieldSchema>
    {
        ["name"] = new("string", Required: true),
        ["eyeX"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["eyeY"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["eyeZ"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["targetX"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["targetY"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["targetZ"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["upX"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["upY"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["upZ"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["lens"] = new("number", Unit: UnitKinds.Length),
        ["height"] = new("number", Unit: UnitKinds.Length),
        ["lightX"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["lightY"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["lightZ"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["lightForce"] = new("number", Required: true, Unit: UnitKinds.Ratio),
        ["shadow"] = new("number", Required: true, Unit: UnitKinds.Ratio),
        ["followsBodyId"] = new("guid", Required: false),
    };

    public static Dictionary<string, object?> Encode(SavedViewRecord view)
    {
        var fields = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = view.Name,
            ["eyeX"] = view.Eye.X, ["eyeY"] = view.Eye.Y, ["eyeZ"] = view.Eye.Z,
            ["targetX"] = view.Target.X, ["targetY"] = view.Target.Y, ["targetZ"] = view.Target.Z,
            ["upX"] = view.Up.X, ["upY"] = view.Up.Y, ["upZ"] = view.Up.Z,
            ["lightX"] = view.LightDirection.X, ["lightY"] = view.LightDirection.Y, ["lightZ"] = view.LightDirection.Z,
            ["lightForce"] = view.LightForce,
            ["shadow"] = view.Shadow,
        };
        if (view.Lens is { } lens) fields["lens"] = lens;
        if (view.Height is { } height) fields["height"] = height;
        if (view.FollowsBodyId is { } body) fields["followsBodyId"] = body;
        return fields;
    }

    public static SavedViewRecord Read(IReadOnlyDictionary<string, object?> fields, Guid id)
    {
        double Number(string name) => (double)fields[name]!;
        return new(id, (string)fields["name"]!,
            new(Number("eyeX"), Number("eyeY"), Number("eyeZ")), new(Number("targetX"), Number("targetY"), Number("targetZ")), new(Number("upX"), Number("upY"), Number("upZ")),
            fields.GetValueOrDefault("lens") as double?, fields.GetValueOrDefault("height") as double?,
            new(Number("lightX"), Number("lightY"), Number("lightZ")), Number("lightForce"), Number("shadow"), fields.GetValueOrDefault("followsBodyId") as Guid?);
    }

    public static CommandHandlerResult Add(AddSavedViewCommand add, Document document)
    {
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.SavedViewIdInUse, $"The log holds a command with the id '{add.CommandId}', and a saved view takes the id of its command.");
        var view = add.View with { Id = add.CommandId };
        if (Fault(view) is { } fault) return Invalid(fault);
        return Following(document, view, null) is { } followed ? MechanicsResults.Success("savedViewId", RecordChange.Created(followed)) : NoPart(view);
    }

    public static CommandHandlerResult Set(SetSavedViewCommand set, Document document)
    {
        if (Find(document, set.View.Id) is not { } before) return NotFound(set.View.Id);
        if (Fault(set.View) is { } fault) return Invalid(fault);
        if (Following(document, set.View, before.FollowsBodyId) is not { } view) return NoPart(set.View);
        return view == before
            ? Invalid("The view already has these values, so the command changes nothing")
            : MechanicsResults.Success("savedViewId", RecordChange.Changed(view));
    }

    // ADR-0852 item 2: the first body of the chain, so a later cut or hole keeps it. A part that left stays the followed part of its view, so a rename is possible.
    private static SavedViewRecord? Following(Document document, SavedViewRecord view, Guid? before) =>
        view.FollowsBodyId is not { } id || id == before ? view
        : MotionResults.BodyOf(document, id) is { } body ? view with { FollowsBodyId = MakingResults.OriginOf(body) }
        : null;

    private static CommandHandlerResult NoPart(SavedViewRecord view) => Invalid($"The project has no body with the id '{view.FollowsBodyId}' to follow");

    public static CommandHandlerResult Remove(RemoveSavedViewCommand remove, Document document) =>
        Find(document, remove.SavedViewId) is null
            ? NotFound(remove.SavedViewId)
            : MechanicsResults.Success("savedViewId", RecordChange.Removed<SavedViewRecord>(remove.SavedViewId));

    private static SavedViewRecord? Find(Document document, Guid id) => document.FindRecord(typeof(SavedViewRecord), id) as SavedViewRecord;

    private static string? Fault(SavedViewRecord view)
    {
        if (view.Name.Trim().Length == 0) return "A saved view needs a name";
        if (BodyNames.Refusal(view.Name) is { } name) return name;
        double[] places = [view.Eye.X, view.Eye.Y, view.Eye.Z, view.Target.X, view.Target.Y, view.Target.Z];
        if (!places.All(place => Math.Abs(place) <= Farthest)) return $"The eye and the target of a view are at most {Farthest} mm from the origin on each axis";
        double[] directions = [view.Up.X, view.Up.Y, view.Up.Z, view.LightDirection.X, view.LightDirection.Y, view.LightDirection.Z];
        if (!directions.All(part => Math.Abs(part) <= Farthest)) return $"Each number of a direction is from -{Farthest} to {Farthest}";

        double x = view.Target.X - view.Eye.X, y = view.Target.Y - view.Eye.Y, z = view.Target.Z - view.Eye.Z;
        var length = Length(x, y, z);
        if (length < Nearest) return $"The eye is at least {Nearest} mm from the target";
        if (Lean(x / length, y / length, z / length, view.Up)) return "The top of the picture is up: \"up\" is 0, 0, 1, or a level direction for a view from exactly above or below";

        if (view.Lens is null == view.Height is null) return "A view has a lens, or a height for no perspective, and never the two";
        if (view.Lens is { } lens && !(lens >= ShortestLens && lens <= LongestLens)) return $"A lens is from {ShortestLens} to {LongestLens} mm";
        if (view.Height is { } height && !(height >= Nearest && height <= Farthest)) return $"The height of a picture is from {Nearest} to {Farthest} mm";

        var sun = Length(view.LightDirection.X, view.LightDirection.Y, view.LightDirection.Z);
        if (sun < ShortestDirection || view.LightDirection.Z < LowestSun * sun) return $"The light comes from above: its height is at least {LowestSun} of its length, and its length is at least {ShortestDirection}";
        if (!(view.LightForce is >= 0 and <= 1 && view.Shadow is >= 0 and <= 1)) return "The force of the light and the softness of the shadow are from 0 to 1";
        return null;
    }

    // The camera of the window never leans, so a view that leans would show another picture. The sight is a unit vector.
    private static bool Lean(double x, double y, double z, DatumAxis up)
    {
        var length = Length(up.X, up.Y, up.Z);
        if (length < ShortestDirection) return true;
        double upX = up.X / length, upY = up.Y / length, upZ = up.Z / length;
        if (Math.Sqrt(x * x + y * y) <= Flat) return Math.Abs(upZ) > Flat;
        var along = x * upX + y * upY + z * upZ;
        return Math.Abs(x * upY - y * upX) > Flat || upZ - along * z <= 0;
    }

    private static double Length(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);

    private static CommandHandlerResult NotFound(Guid id) => MechanicsResults.Failure(DiagnosticCodes.SavedViewNotFound, $"The project has no saved view with the id '{id}'.");

    private static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.SavedViewInvalid, message.TrimEnd('.') + " (ADR-0317 item 3).");
}
