using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Mechanics;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0805 items 3 to 6 (row S3.1, TASK-1622): the query GetInertia. The part in the serial section copies the shape, its volume and the values of
// the making. The exact sums of ShapeMoments run after it.
public sealed class GetInertiaQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "GetInertia";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
            ["massFrom"] = new("string"),
            ["massLow"] = new("number", Unit: UnitKinds.Mass),
            ["mass"] = new("number", Unit: UnitKinds.Mass),
            ["massHigh"] = new("number", Unit: UnitKinds.Mass),
            ["state"] = new("string"),
            ["source"] = new("string"),
            ["centre"] = new("object"),
            ["inertiaLow"] = new("object"),
            ["inertia"] = new("object"),
            ["inertiaHigh"] = new("object"),
            ["reasons"] = new("array"),
            ["shapeError"] = new("object"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetInertiaQuery { QueryId = input.QueryId, BodyId = (Guid)input.Parameters["bodyId"]! };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    // One number of the making, in the unit of the answer or in kg/m3, with the sheet or the person that gives it. A mass and a density are never
    // below 0, so 0 is a true low side when no other one is known.
    internal sealed record Known(LowHigh Range, bool HasLow, string State, string Source);

    // The values that the calculation uses. Volume is the one of GetMassProperties when the design has a closed form, or null.
    internal sealed record Matter(Known? Typed, bool HasChanged, bool HasMaterial, Known? Density, string? Filling, double? Volume);

    // All that the part after the section reads for one body. GeometryKey names the shape of Part (ADR-0059).
    internal sealed record Inputs(Guid GeometryKey, CheckInterferenceQueryHandler.Part? Part, ErrorDetail? Error, Matter Matter, BodyPlacement Placement);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((GetInertiaQuery)query).BodyId;
        if (document.Bodies.FirstOrDefault(item => item.Handle.Id == id) is not { } body)
            return SplitQuery.Done(QueryHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{id}' exists in the Document.")));

        var read = Read(document, backend, body);
        return token => Rest(id, read, token);
    }

    // The mass that a person typed, in g. It needs no volume, thus it is there at once.
    internal static Known? TypedMass(Document document, BodyRecord body) => MakingResults.Of(document, body).Making?.Mass is { } mass ? Read(mass, "g") : null;

    internal static Inputs Read(Document document, IGeometryBackend backend, BodyRecord body)
    {
        var (part, error) = ShapeMoments.Prepare(document, backend, body);
        var making = MakingResults.Of(document, body).Making;
        var sheet = making?.MaterialId is { } material ? DataSheetResults.Find(document, material) : null;
        var matter = new Matter(
            TypedMass(document, body),
            making?.MassGeometry != body.GeometryKey || body.OwnFault() is not null,
            sheet is not null,
            DensityOf(sheet),
            making?.Filling,
            part?.Solid is null ? null : MeasureCurve.DesignMass(document, body.Handle.Id)?.Volume);
        return new(body.GeometryKey, part, error, matter, Placements.Of(body));
    }

    // The density of the full material. A value with no condition is one too. The value with the condition "part" has no low side of its own: the
    // filling gives it (docs/design/sheets/pieces-reliees.md, section 3.4).
    private static Known? DensityOf(DataSheetRecord? sheet)
        => sheet is null ? null : DataValues.InEffect(sheet)
            .Where(value => value is { Key: "density", Condition: null or MakingRecord.Full } && (value.Low ?? value.Value ?? value.High) is not null)
            .OrderBy(value => value.Condition is null).Select(value => Read(value, "kg/m3")).FirstOrDefault();

    private static Known Read(DataValue value, string unit)
    {
        var range = Units.Read(Number(value.Low), Number(value.Value), Number(value.High), ValueStates.Read(value.State)!.Value, value.Unit, unit);
        return new(new(range.Low ?? 0, range.Value, range.High, range.State), range.Low is not null, value.State, value.Source);

        static DecimalText? Number(string? text) => text is null ? null : DecimalText.Read(text);
    }

    // The part after the section of the Document. It reads no Document and no backend.
    internal static QueryHandlerResult Rest(Guid id, Inputs read, CancellationToken ct)
    {
        var (_, part, error, matter, placement) = read;
        var turn = TurnOf(placement);
        ShapeMoments? shape = null;
        if (part is not null)
            (shape, error) = ShapeMoments.Of(part, ct);

        // The products of a body of 1e90 mm or 1e-110 mm leave the range of a number. A number that is not finite is no answer.
        if (shape is { } sums && !IsFinite(sums.WithMass(1).Inertia, turn * sums.Centre))
            shape = null;

        var reasons = new List<string>();
        var (from, mass) = MassOf(matter, matter.Volume ?? shape?.Volume, reasons);
        if (mass is { HasLow: false })
            reasons.Add(InertiaWords.NoLow);
        if (mass is { Range.High: null })
            reasons.Add(InertiaWords.NoHigh);
        if (mass is { Range.State: <= ValueState.Supposed } && !reasons.Contains(InertiaWords.Changed))
            reasons.Add(InertiaWords.OnlySupposed);
        if (matter.Filling != MakingRecord.Full)
            reasons.Add(matter.Filling is null ? InertiaWords.FillingUnknown : InertiaWords.FillingPart);
        if (shape is null && !reasons.Contains(InertiaWords.NoShape))
            reasons.Add(InertiaWords.NoShape);
        if (part?.Solid is { } solid && MeasureTarget.HasCurve(solid))
            reasons.Add(InertiaWords.Facets);

        InertiaMatrix? Matrix(double? grams)
        {
            if (shape is null || grams is not { } known)
                return null;
            var inertia = shape.WithMass(known / 1000).MovedBy(turn, default).Inertia;
            return new(inertia.XX, inertia.YY, inertia.ZZ, inertia.XY, inertia.XZ, inertia.YZ);
        }

        var low = mass?.Range.Low;
        var centre = shape is null ? default : turn * shape.Centre + new Vector3D(placement.Dx, placement.Dy, placement.Dz);
        return QueryHandlerResult.Success(new InertiaInfo(id, from, low, mass?.Range.Value, mass?.Range.High, mass?.State, mass?.Source,
            shape is null ? null : new(centre.X, centre.Y, centre.Z), Matrix(low), Matrix(mass?.Range.Value), Matrix(mass?.Range.High), reasons, error));
    }

    // Item 4: a typed mass wins. After a change of the body it is only supposed, and the calculated one does not take its place in silence.
    private static (string From, Known? Mass) MassOf(Matter matter, double? volume, List<string> reasons)
    {
        if (matter.Typed is { } typed)
        {
            if (!matter.HasChanged)
                return (InertiaWords.Typed, typed);
            reasons.Add(InertiaWords.Changed);
            return (InertiaWords.Typed, typed with { State = ValueStates.Words[Math.Min((int)typed.Range.State, (int)ValueState.Supposed)] });
        }

        if ((!matter.HasMaterial ? InertiaWords.NoMaterial
            : matter.Density is null ? InertiaWords.NoDensity
            : volume is not (> 0 and < double.PositiveInfinity) ? InertiaWords.NoShape : null) is { } reason)
        {
            reasons.Add(reason);
            return (InertiaWords.NotVerified, null);
        }

        // 1 kg/m3 is 1e-6 g/mm3. A print has holes, so the full mass is the high side, and no typical number is known. Its walls are full, so the
        // filling times the full mass is the low side.
        var density = matter.Density!;
        var full = density.Range.Times(LowHigh.Exact(volume!.Value)).DividedBy(LowHigh.Exact(1e6));
        if (matter.Filling == MakingRecord.Full)
            return (InertiaWords.Calculated, density with { Range = full });
        var least = matter.Filling is null ? 0 : full.Times(Units.Read(DecimalText.Read(matter.Filling), null, null, full.State, "%", "1")).Low;
        return (InertiaWords.Calculated, density with { Range = new(least, null, full.High, full.State) });
    }

    private static bool IsFinite(SymmetricMatrix inertia, Vector3D centre)
        => double.IsFinite(inertia.XX + inertia.YY + inertia.ZZ + inertia.XY + inertia.XZ + inertia.YZ + centre.X + centre.Y + centre.Z);

    // The turn of a placement with the length 1. The largest part goes to 1 first, so no square is too large or too small.
    private static UnitQuaternion TurnOf(BodyPlacement placement)
    {
        var most = Math.Max(Math.Max(Math.Abs(placement.Qw), Math.Abs(placement.Qx)), Math.Max(Math.Abs(placement.Qy), Math.Abs(placement.Qz)));
        var (w, x, y, z) = (placement.Qw / most, placement.Qx / most, placement.Qy / most, placement.Qz / most);
        var length = Math.Sqrt(w * w + x * x + y * y + z * z);
        return new(w / length, x / length, y / length, z / length);
    }
}
