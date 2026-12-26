using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Wiring;
using Design.Electric;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0828 items 1 to 5 (row S5.12, TASK-1661).
public sealed class CheckPlugAccessQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckPlugAccess";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentId"] = new("guid", Required: true),
        ["connectorId"] = new("string", Required: true),
        ["holeDiameter"] = new("number", Unit: UnitKinds.Length),
        ["awayBodyIds"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"), ["way"] = new("object"), ["hole"] = new("object"), ["inputs"] = new("array"), ["place"] = new("object"),
    };

    public Query Create(QueryInput input) => new CheckPlugAccessQuery
    {
        QueryId = input.QueryId,
        ComponentId = (Guid)input.Parameters["componentId"]!,
        ConnectorId = (string)input.Parameters["connectorId"]!,
        HoleDiameter = input.Parameters.GetValueOrDefault("holeDiameter") as double?,
        AwayBodyIds = input.Parameters.GetValueOrDefault("awayBodyIds") as string,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var asked = (CheckPlugAccessQuery)query;
        if (ComponentResults.Find(document, asked.ComponentId) is null)
            return SplitQuery.Done(QueryHandlerResult.Failure(ComponentResults.NotFound(asked.ComponentId).Error!));
        var nets = ElectricNets.Of(document);
        var part = nets.Parts.Single(part => part.Id == asked.ComponentId);
        if (part.Sheet.Parts.Connectors.FirstOrDefault(connector => connector.Id == asked.ConnectorId) is not { } connector)
            return Refused($"The sheet of the component '{asked.ComponentId}' has no plug '{asked.ConnectorId}'. Its plugs are: {string.Join(", ", part.Sheet.Parts.Connectors.Select(one => one.Id))}.");
        if (asked.HoleDiameter is { } hole && !(double.IsFinite(hole) && hole > 0))
            return Refused("The diameter of the hole must be above 0 mm.");
        var (away, unknown) = CheckBoxHeatQueryHandler.Bodies(document, asked.AwayBodyIds ?? string.Empty);
        if (unknown is not null)
            return SplitQuery.Done(QueryHandlerResult.Failure(unknown));

        var body = part.Component.BodyId is { } origin ? MotionResults.BodyOf(document, origin) : null;
        if (body is not null && away.Contains(body))
            return Refused("'awayBodyIds' has the body of the component itself.");
        var place = PlugPlace.Of(document, part.Sheet, connector, body);
        PlugTravel travel = new(document, backend, place, part.Sheet.OfConnector(connector, connector.Plug?.Length), body, away.Select(one => one.Handle.Id).ToHashSet());
        HashSet<ElectricInput> inputs = [.. Missing(part.Sheet, connector, body)];
        var passage = asked.HoleDiameter is { } diameter ? Hole(document, nets, part, connector, diameter, inputs) : null;
        inputs.UnionWith(part.Sheet.Supposed);
        inputs.UnionWith(RoughShapes(document, nets.Parts, away));
        var isSupposed = inputs.Count > 0;
        PlugSpot? spot = place is null ? null : new(Spot(place.Point(0)), Spot(place.Point(place.Length)));
        return token =>
        {
            // A number that a person supposed is not enough for "good".
            var way = Capped(travel.Way(token), isSupposed);
            Verdict[] words = [Verdicts.Of(way.Verdict), .. passage is null ? [] : new[] { Verdicts.Of(passage.Verdict) }];
            var word = Verdicts.Worst(words);
            return QueryHandlerResult.Success(new PlugAccessInfo(Verdicts.Token(word == Verdict.Good && isSupposed ? Verdict.Depends : word), way, passage, [.. inputs], spot));
        };
    }

    private static DatumPoint Spot((double X, double Y, double Z) at) => new(at.X, at.Y, at.Z);

    private static PlugWay Capped(PlugWay way, bool isSupposed) => isSupposed && way.Verdict == Verdicts.Token(Verdict.Good) ? way with { Verdict = Verdicts.Token(Verdict.Depends) } : way;

    // The size of each drawn part decides if a way is free: the shapes with a number that is missing or supposed.
    internal static IEnumerable<ElectricInput> RoughShapes(Document document, IReadOnlyList<ElectricPart> parts, IReadOnlyCollection<BodyRecord> away)
    {
        foreach (var sheet in parts.Where(one => one.Component.BodyId is { } id && MotionResults.BodyOf(document, id) is { } drawn && !away.Contains(drawn)).Select(one => one.Sheet))
        {
            if (sheet.Parts.Shape.Any(form => !sheet.HasForm(form)))
                yield return sheet.Input("shape");
            foreach (var input in sheet.Supposed.Where(input => input.Key == "shape"))
                yield return input;
        }
    }

    // Each number of the place that nobody gave. The body is missing when the part has none, or when it is not the shape of the sheet.
    internal static IEnumerable<ElectricInput> Missing(ElectricSheet sheet, SheetConnector connector, BodyRecord? body)
    {
        var plug = connector.Plug;
        (string Name, string? Text)[] members =
        [
            ("plugX", plug?.X), ("plugY", plug?.Y), ("plugZ", plug?.Z), ("plugOut", plug?.Out), ("plugUp", plug?.Up), ("plugLength", plug?.Length), ("plugWidth", plug?.Width), ("plugHeight", plug?.Height),
        ];
        foreach (var (name, _) in members.Where(member => member.Text is null))
            yield return sheet.Input($"connector {connector.Id} {name}");
        if (sheet.Parts.Shape.Count == 0)
            yield return sheet.Input("shape");
        if (body is null)
            yield return sheet.Input("body");
    }

    // The plug and the wires that end in it, in a round hole.
    private static PlugHole Hole(Document document, ElectricNets nets, ElectricPart part, SheetConnector connector, double hole, HashSet<ElectricInput> inputs)
    {
        double? diagonal = part.Sheet.OfConnector(connector, connector.Plug?.Width) is { } width && part.Sheet.OfConnector(connector, connector.Plug?.Height) is { } height
            ? RoundHole.PlugDiagonal(width, height) : null;
        var plug = diagonal is { } across ? RoundHole.Plug(across, hole) : Verdict.NotVerified;

        // A pin that the sheet does not name now can be a pin of this plug, so its wire counts.
        var pins = connector.PinIds.Concat(part.Sheet.Parts.Pins.Where(pin => pin.ConnectorId == connector.Id).Select(pin => pin.Id)).ToHashSet();
        bool Ends(Guid component, string pin) => component == part.Id && (pins.Contains(pin) || nets.Find(component, pin) is null);
        var wires = nets.Records.Where(record => record.Carrier != ConnectionRecord.Plug && (Ends(record.ComponentA, record.PinA) || Ends(record.ComponentB, record.PinB))).ToList();
        List<SheetNumber> sizes = [];
        foreach (var wire in wires)
        {
            var sheet = wire.WireSheetId is { } id && DataSheetResults.Find(document, id) is { } record
                ? new ElectricSheet(wire.CableId ?? wire.Id, DataSheetText.Read(record.Text).Sheet!, DataValues.InEffect(record)) : null;
            var size = sheet?.Number("outerDiameter") ?? default;
            sizes.Add(size);
            if (size is not { Low: not null, High: not null })
                inputs.Add(new("outerDiameter", wire.CableId ?? wire.Id));
            inputs.UnionWith(sheet?.Supposed ?? []);
        }

        var isKnown = sizes.Count > 0 && sizes.All(size => size is { Low: not null, High: not null });
        var (thin, thick) = isKnown ? (sizes.Min(size => size.Low!.Value), sizes.Max(size => size.High!.Value)) : (0, 0);
        var through = isKnown ? RoundHole.Wires(wires.Count, thin, thick, hole) : Verdict.NotVerified;
        // A plug with fewer connections than pins can have a wire that the project does not show.
        if (through == Verdict.Good && wires.Count < pins.Count && RoundHole.Wires(pins.Count, thin, thick, hole) != Verdict.Good)
            through = Verdict.Depends;

        var word = Verdicts.Worst([plug, through]);
        return new(Verdicts.Token(word == Verdict.Good && (inputs.Count > 0 || part.Sheet.Supposed.Count > 0) ? Verdict.Depends : word),
            plug == Verdict.Refused && through == Verdict.Good && connector.Removable == true ? "wire-then-plug" : null,
            Verdicts.Token(plug), diagonal, Verdicts.Token(through), wires.Count, isKnown ? RoundHole.WiresDiameter(wires.Count, thick) : null);
    }

    private static Func<CancellationToken, QueryHandlerResult> Refused(string message) => SplitQuery.Done(QueryHandlerResult.Failure(ComponentResults.Invalid(message).Error!));
}
