using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

// ADR-0810 item 5 (row S7.5, TASK-1632): the contact shape of each live body that has one, of its own or of its source.
public sealed record GetContactShapesQuery : Query
{
    public override string Name => "GetContactShapes";
    public override int SchemaVersion => 1;
}

// Shape is in the frame of the shape of the body. OfSource is true for a copy that uses the record of its source. IsCurrent is false when the numbers were given for another
// shape of the body: a person gives them again, and a check does not say "good" with them.
public sealed record ContactShapeEntry(Guid BodyId, ContactShapeRecord Shape, bool OfSource, bool IsCurrent);

public sealed record ContactShapesInfo(IReadOnlyList<ContactShapeEntry> Shapes);
