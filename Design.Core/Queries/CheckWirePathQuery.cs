using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0834 items 5 to 7 (row S5.14, TASK-1670): does the wire of a path pass between the bodies of the project.
public sealed record CheckWirePathQuery : Query
{
    public override string Name => "CheckWirePath";
    public override int SchemaVersion => 1;

    public required Guid WirePathId { get; init; }
}

// One reason of the word, with its bodies. "blocked": the wire is in a body. "near": the round face or the arc can be in the way. "own-shape": the rough shape of its part is in the way.
// "sharp-edge": an edge or a tip is nearer than one diameter. "bend-tight": the typed radius is below the radius of the sheet. "end-unknown": nobody knows the place of the plug.
// "cable-short": a ready-made cable is shorter than the line, or nobody typed its length.
// "not-at-plug": the line does not start in its plug and go straight out of it. "plug-near": no plug is sure to go along the wire. "wire-then-plug": the same, and a person can mount the plug after.
// "body-unread", "too-much-work", "diameter-unknown", and the states of GetWirePaths: the check could not run.
public sealed record WireFinding(string Verdict, string Reason, IReadOnlyList<Guid> BodyIds);

// FreeDistance is between the side of the wire and the nearest body, in mm, with no body of its two parts. It is negative when the wire is in the body. Findings is empty for a free wire.
// Inputs holds the numbers that limit the word.
public sealed record WirePathCheckInfo(string Verdict, IReadOnlyList<WireFinding> Findings, double? FreeDistance, Guid? NearestBodyId, IReadOnlyList<ElectricInput> Inputs);
