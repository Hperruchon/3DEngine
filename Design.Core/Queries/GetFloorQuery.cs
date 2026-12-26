using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

// ADR-0810 item 5 (row S7.5, TASK-1632): the floor of the project, and the friction of each live body on it.
public sealed record GetFloorQuery : Query
{
    public override string Name => "GetFloor";
    public override int SchemaVersion => 1;
}

// Floor is null for a project with no floor, and Contacts is then empty.
public sealed record FloorInfo(FloorRecord? Floor, IReadOnlyList<FloorContactInfo> Contacts);

// Surface is the one of the body, or null when nobody knows it. Pair is the key of the data sheet that gives the numbers, or null with none.
// Start is the friction at the start of the slip. Slide is the friction while the body slides.
// Conditions says for what the numbers of the data sheet are, such as a dry and smooth steel.
public sealed record FloorContactInfo(Guid BodyId, string? Surface, string? Pair, ContactRange Start, ContactRange Slide, ContactRange Bounce, IReadOnlyList<string> Conditions);

public sealed record ContactRange(double Low, double? Value, double High, string State);
