using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Features;
using Design.Kernel;
using Design.Mechanics.Bars;
using Design.Mechanics.Solid;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0803 (row S4.1, TASK-1617): the query CheckBending. HeldArm finds the bar in the solid, and HeldBar has the laws and the word. The part in the
// serial section reads the solid, its round faces and the values of its material (ADR-0276).
public sealed class CheckBendingQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckBending";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["heldFeatureId"] = new("guid", Required: true),
            ["heldElement"] = new("string", Required: true),
            ["heldItemId"] = new("guid"),
            ["x"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["y"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["z"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["dx"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["dy"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["dz"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["middle"] = new("boolean"),
            ["forceLow"] = new("number", Required: true, Unit: UnitKinds.Force),
            ["forceHigh"] = new("number", Required: true, Unit: UnitKinds.Force),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
            ["verdict"] = new("string"),
            ["decides"] = new("string"),
            ["reasons"] = new("array"),
            ["bar"] = new("object"),
            ["bendLow"] = new("number", Unit: UnitKinds.Length),
            ["bendHigh"] = new("number", Unit: UnitKinds.Length),
            ["strainLow"] = new("number", Unit: UnitKinds.Ratio),
            ["strainHigh"] = new("number", Unit: UnitKinds.Ratio),
            ["strainLimit"] = new("number", Unit: UnitKinds.Ratio),
            ["goodForce"] = new("number", Unit: UnitKinds.Force),
            ["cornerFrom"] = new("number", Unit: UnitKinds.Length),
            ["cornerTo"] = new("number", Unit: UnitKinds.Length),
            ["condition"] = new("string"),
            ["notCounted"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckBendingQuery
    {
        QueryId = input.QueryId,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        HeldFeatureId = (Guid)input.Parameters["heldFeatureId"]!,
        HeldElement = (string)input.Parameters["heldElement"]!,
        HeldItemId = input.Parameters.GetValueOrDefault("heldItemId") as Guid?,
        X = (double)input.Parameters["x"]!,
        Y = (double)input.Parameters["y"]!,
        Z = (double)input.Parameters["z"]!,
        Dx = (double)input.Parameters["dx"]!,
        Dy = (double)input.Parameters["dy"]!,
        Dz = (double)input.Parameters["dz"]!,
        Middle = input.Parameters.GetValueOrDefault("middle") is true,
        ForceLow = (double)input.Parameters["forceLow"]!,
        ForceHigh = (double)input.Parameters["forceHigh"]!,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    // The values of the material that the calculation uses.
    internal sealed record Matter(LowHigh Density, LowHigh Stiffness, LowHigh SideContraction, LowHigh StretchLimit, bool FillingIsKnown, string? Condition)
    {
        // ADR-0837 item 3: what breaks a print, or null when one of the three numbers is missing or not sure.
        public LayerStrength? Strength { get; init; }
    }

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var check = (CheckBendingQuery)query;
        double[] numbers = [check.X, check.Y, check.Z, check.Dx, check.Dy, check.Dz, check.ForceLow, check.ForceHigh];
        var size = Math.Abs(check.Dx) + Math.Abs(check.Dy) + Math.Abs(check.Dz);
        if (!numbers.All(number => Math.Abs(number) < 1e9) || size < 1e-9 || check.ForceLow < 0 || check.ForceLow > check.ForceHigh || check.ForceHigh == 0)
            return Refused(DiagnosticCodes.CheckForceInvalid, "A force has a point and a direction with finite numbers, and forceLow is 0 or more and not above forceHigh, in newtons.");
        var (solid, error) = MeasureTarget.SolidOf(document, check.BodyId);
        if (solid is null)
            return SplitQuery.Done(QueryHandlerResult.Failure(error!));
        if (solid.Polygons.Count > CheckInterferenceQueryHandler.PieceLimit)
            return Refused(DiagnosticCodes.CheckWorkLimit, $"The body '{check.BodyId}' has {solid.Polygons.Count} pieces, above the limit of {CheckInterferenceQueryHandler.PieceLimit}. Give a body with fewer facets.");
        var held = new FaceTag(check.HeldFeatureId, check.HeldElement, check.HeldItemId);
        if (!solid.Polygons.Any(polygon => polygon.Tag == held))
            return Refused(DiagnosticCodes.MeasureNameNotFound, $"The body '{check.BodyId}' has no face '{held}'.");

        var (matter, reason) = MatterOf(document, document.Bodies.First(body => body.Handle.Id == check.BodyId));
        var curves = KernelProjection.Curves(document, check.BodyId);
        return token => QueryHandlerResult.Success(Answer(check, solid, held, curves, matter, reason, token));
    }

    internal static Func<CancellationToken, QueryHandlerResult> Refused(string code, string message) => SplitQuery.Done(QueryHandlerResult.Failure(new ErrorDetail(code, message)));

    internal static (Matter? Matter, string? Reason) MatterOf(Document document, BodyRecord body)
    {
        var (making, _) = MakingResults.Of(document, body);
        var sheet = making?.MaterialId is { } id ? DataSheetResults.Find(document, id) : null;
        var (condition, missing) = PrintValues.Of(sheet, making?.Filling);
        if (missing is not null)
            return (null, missing switch
            {
                MakingMissing.NoMaterial => BendingWords.NoMaterial,
                MakingMissing.LowFilling => BendingWords.LowFilling,
                _ => BendingWords.MissingValue,
            });

        var values = DataValues.InEffect(sheet!).Where(value => value.Condition is null || value.Condition == condition).ToList();
        LowHigh? Of(string key, string unit) => values.FirstOrDefault(value => value.Key == key) is { } value && ValueStates.Read(value.State) is { } state
            ? Units.Read(Number(value.Low), Number(value.Value), Number(value.High), state, value.Unit, unit)
            : null;
        static DecimalText? Number(string? text) => text is null ? null : DecimalText.Read(text);

        // The direction of the layers is not known, so the weaker direction gives the low stiffness (resistance.md, B5). A full print must have the
        // number across the layers. For the condition "part" no study gives it, and the sheet uses its low side in each direction (registry.md, 12.1).
        // A number that is there with no low side is a missing value.
        var (stiffness, across) = (Of("stiffnessBending", "MPa"), Of("stiffnessAcross", "MPa"));
        if ((condition == MakingRecord.Full || values.Any(value => value.Key == "stiffnessAcross")) && across is not { Low: > 0, State: > ValueState.Unconfirmed })
            return (null, BendingWords.MissingValue);
        if (stiffness is not null && across?.Low < stiffness.Low)
            stiffness = new(across.Low, stiffness.Value < across.Low ? null : stiffness.Value, stiffness.High, stiffness.State < across.State ? stiffness.State : across.State);
        var (many, breaks) = (Of("strainMany", "1"), Of("strainBreak", "1"));
        var density = Of("density", "kg/m3");
        var contraction = Of("sideContraction", "1");

        // A missing side proves nothing, and the low side of a density helps nothing.
        if (stiffness is not { Low: > 0, High: not null, State: > ValueState.Unconfirmed } || many is not { Low: > 0 and var least, State: > ValueState.Unconfirmed }
            || density is not { High: not null, State: > ValueState.Unconfirmed } || contraction is not { Low: >= 0, High: <= 0.5, State: > ValueState.Unconfirmed })
            return (null, BendingWords.MissingValue);
        var limit = new LowHigh(least, null, breaks?.High >= least && breaks.State > ValueState.Supposed ? breaks.High : null, many.State);
        var strengths = new[] { "strengthInPlane", "strengthAcross", "strengthSlip" }.Select(key => Of(key, "MPa")).OfType<LowHigh>()
            .Where(strength => strength is { Low: > 0, State: > ValueState.Unconfirmed }).ToList();
        return (new(density, stiffness, contraction, limit, making!.Filling is not null || condition is null, condition)
        {
            Strength = strengths is [var inPlane, var acrossLayers, var slip] ? new(inPlane, acrossLayers, slip) : null,
        }, null);
    }

    // ADR-0276 item 4: the part after the section. It reads no Document and no backend.
    private static BendingInfo Answer(CheckBendingQuery check, KernelSolid solid, FaceTag held, IReadOnlyDictionary<FaceTag, Drawing.SideCurve> curves, Matter? matter, string? reason, CancellationToken ct)
    {
        var force = Vector3R.FromDoubles(check.X, check.Y, check.Z);
        var (arm, noBar) = HeldArm.Find(solid, curves, held, force, (check.Dx, check.Dy, check.Dz), check.Middle, ct);
        var corners = arm is null ? null : HeldBar.Corners(arm.Sections[^1][0].ThicknessMm);
        BendingInfo NotVerified(IReadOnlyList<string> reasons, BendingBar? bar, double? good = null)
            => new(check.BodyId, Verdicts.Token(Verdict.NotVerified), null, reasons, bar, null, null, null, null, matter?.StretchLimit.Low, good,
                corners?.From, corners?.To, matter?.Condition, BendingWords.NotCounted);

        if (arm is null)
            return NotVerified(reason is null ? [noBar!] : [reason, noBar!], null);
        var all = arm.Sections.SelectMany(group => group).ToList();
        var end = arm.Sections[^1][0];
        var bar = new BendingBar(arm.LengthMm, end.WidthMm, end.ThicknessMm, end.AreaMm2, end.SecondMomentMm4,
            new(arm.Force.X, arm.Force.Y, arm.Force.Z), new(arm.Held.X, arm.Held.Y, arm.Held.Z));
        if (matter is null)
            return NotVerified([reason!], bar);

        var question = new HeldBar
        {
            Sections = arm.Sections,
            LengthMm = arm.LengthMm,
            CornersMm = arm.CornersMm,
            RadiusMm = arm.RadiusMm,
            OneCorner = arm.OneCorner,
            HolderIsDrawn = arm.HolderIsDrawn,
            HolderBend = arm.HolderBend,
            CarriedMm4 = arm.CarriedMm4,
            ForceN = new(check.ForceLow, null, check.ForceHigh, ValueState.Typed),
            DensityKgPerM3 = matter.Density,
            StiffnessMPa = matter.Stiffness,
            SideContraction = matter.SideContraction,
            StretchLimit = matter.StretchLimit,
            FillingIsKnown = matter.FillingIsKnown,
        };
        var (answer, good) = (question.Answer(), question.GoodForceN());
        return answer.Limits.Count > 0
            ? NotVerified(answer.Limits, bar, good)
            : new(check.BodyId, Verdicts.Token(answer.Verdict), answer.Decides, [], bar, answer.BendMm.Low, answer.BendMm.High, answer.Stretch.Low, answer.Stretch.High,
                matter.StretchLimit.Low, good, corners?.From, corners?.To, matter.Condition, BendingWords.NotCounted);
    }
}
