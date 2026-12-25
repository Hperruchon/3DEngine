using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0054 item 5: the ordered feature list of the Document.
public sealed record GetFeaturesQuery : Query
{
    public override string Name => "GetFeatures";
    public override int SchemaVersion => 1;
}

// The result of GetFeatures: each feature in effect, in the order of the log.
public sealed record FeaturesInfo(IReadOnlyList<FeatureInfo> Features);

// ADR-0054 items 2 and 3. FeatureId is the identifier of the command, which is also the identifier of the object that it
// creates. Kind is the name of the command. Inputs are the identifiers that the feature reads, in the order of its fields:
// a body, a sketch, a datum (an origin plane too), or the feature of a datum or of a reference of a sketch. ConsumedBy is
// the feature in effect that consumes the body, or null. State is correct, failed, consumed, unresolved or removed (a
// RemoveFeature took the step out, ADR-0609), and Fault is the reason of a failed or an unresolved feature, or null.
public sealed record FeatureInfo(Guid FeatureId, string Kind, IReadOnlyList<Guid> Inputs, Guid? ConsumedBy, string State, FeatureFault? Fault)
{
    // ADR-0245 item 6 (phase P12, TASK-0558): the size in effect of a box (sizeX, sizeY, sizeZ) or a cylinder (radius,
    // height), ADR-0609 item 2: of a chamfer (size) or a round (radius), ADR-0606 item 12: the numbers of a row of ribs,
    // and ADR-0616 item 6: the numbers of a cut for a lid, or null.
    public IReadOnlyDictionary<string, double>? Values { get; init; }

    // ADR-0609 item 2 (row B3.5, TASK-1214): the edges in effect of a chamfer or a round, as SetChamfer and SetRound take them, or null.
    public string? Edges { get; init; }

    // ADR-0606 item 12 (row B6.3, TASK-1219): the shape, the section and the mode in effect of a row, as SetRepeat takes them, or null. A choice
    // that the row does not give is not there. ADR-0616 item 6: the words of a cut for a lid, as SetLid takes them. A mirror gives its mode
    // and its plane, as SetMirror takes it.
    public IReadOnlyDictionary<string, string>? Choices { get; init; }
}

public sealed record FeatureFault(string Code, string Message);
