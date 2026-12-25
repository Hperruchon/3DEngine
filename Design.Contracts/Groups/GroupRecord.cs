namespace Design.Contracts.Groups;

// ADR-0235 items 1 to 3 (phase P18, TASK-0547): one group of bodies of the Document. It is not the group of the commands of a
// proposal (Command.GroupId). A record never changes. Id is the identifier of the command AddGroup, and Name is its
// name. Members holds each member in the order of the command: for a body, the identifier of the first body of its chain of
// consumers (BodyRecord.Origin), so the member stays after a later command consumes the body; for a group, the
// identifier of that group. Rigid is true for a group whose AddGroup made a fixed joint as placed from its first body to the
// first body of each other member (G9 A of 2026-12-06). Joints holds the identifier of each such joint, in the order of the
// members, and is empty for a group that is not rigid.
public sealed record GroupRecord(Guid Id, string Name, IReadOnlyList<Guid> Members, bool Rigid, IReadOnlyList<Guid> Joints) : IDesignRecord;
