namespace Design.Contracts.Requirements;

// ADR-0254 items 2 and 3 (row P13b, TASK-0570, Q2 A of 2026-12-18): one pair of bodies whose contact or overlap is intended and
// that no joint declares. A record never changes. Id is the identifier of the command AddIntendedContact.
// BodyA and BodyB are the identities of the two bodies, in the order of the command: the identifier of the first body of the
// chain of consumers of each (BodyRecord.Origin), so the pair stays after a later command consumes a body, as a member of a group
// does. Note says why the contact is intended, or is empty.
public sealed record IntendedContactRecord(Guid Id, Guid BodyA, Guid BodyB, string Note) : IDesignRecord
{
    // Item 2: the longest note.
    public const int MaxNote = 200;
}
