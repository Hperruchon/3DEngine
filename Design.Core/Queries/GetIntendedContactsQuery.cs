using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0254 item 5 (row P13b, TASK-0570): the intended contacts of the Document, as GetGroups gives the groups.
public sealed record GetIntendedContactsQuery : Query
{
    public override string Name => "GetIntendedContacts";
    public override int SchemaVersion => 1;
}

// One contact: its record, and BodyIdA and BodyIdB, the live body of each identity, or null when no live body continues it.
public sealed record ContactEntry(Guid Id, Guid BodyA, Guid BodyB, string Note, Guid? BodyIdA, Guid? BodyIdB);

// The result of GetIntendedContacts: each contact in the order of the log of its AddIntendedContact.
public sealed record IntendedContactsInfo(IReadOnlyList<ContactEntry> Contacts);
