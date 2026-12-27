using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0874 item 4 (row B18.1, TASK-1734): the look that the picture shows for each live body.
public sealed record GetLooksQuery : Query
{
    public override string Name => "GetLooks";
    public override int SchemaVersion => 1;
}

// From is own, source, material or usual. A colour that is null is the usual colour of the app.
// Source is the body that an instance repeats (row B18.3), or null.
public sealed record LookEntry(Guid BodyId, string? Colour, string? Texture, string From, Guid? Source = null);

public sealed record LooksInfo(IReadOnlyList<LookEntry> Looks);
