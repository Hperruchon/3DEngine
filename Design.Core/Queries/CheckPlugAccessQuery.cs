using Design.Contracts;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0828 (row S5.12, TASK-1661): can the plug of a mounted part leave, and does it pass in a round hole. HoleDiameter is in mm. AwayBodyIds is a list of ids with commas:
// the bodies that a person takes away first, such as the lid.
public sealed record CheckPlugAccessQuery : Query
{
    public override string Name => "CheckPlugAccess";
    public override int SchemaVersion => 1;

    public required Guid ComponentId { get; init; }

    public required string ConnectorId { get; init; }

    public double? HoleDiameter { get; init; }

    public string? AwayBodyIds { get; init; }
}

// The straight way of the plug. Reason is "free", "blocked", "near" (a body touches the way, or its round face can be in it), "own-shape" (the rough shape of the part is in it),
// "place-unknown" (the sheet or the body does not give the place), "body-unread" or "too-much-work". Travel is the way before the first body, Needed is the length of the plug, in mm.
public sealed record PlugWay(string Verdict, string Reason, double? Travel, double? Needed, IReadOnlyList<Guid> BodyIds);

// The round hole. WayOut is "wire-then-plug" when the wires pass, the plug does not, and a person can mount the plug after. WiresDiameter is the circle around the wires together.
public sealed record PlugHole(string Verdict, string? WayOut, string PlugVerdict, double? PlugDiagonal, string WiresVerdict, int Wires, double? WiresDiameter);

// The verdict is the worst one of the way and of the hole. The space for the hand and for the wires behind the plug is not in it. Inputs holds the numbers that limit the word.
public sealed record PlugAccessInfo(string Verdict, PlugWay Way, PlugHole? Hole, IReadOnlyList<ElectricInput> Inputs, PlugSpot? Place = null);

// Row S5.15 (TASK-1690): where a wire starts in the plug and where it leaves it, in the project. It is null when the sheet or the body does not give the place.
public sealed record PlugSpot(DatumPoint Start, DatumPoint Tip);
