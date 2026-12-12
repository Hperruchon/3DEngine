using Engine.Contracts;
using Engine.Contracts.Groups;
using Engine.Contracts.Handlers;

namespace Engine.Core.Commands;

// ADR-0235 items 1 to 3 and 7 (phase P18, TASK-0547): the shared checks and results of the commands of a group of bodies.
internal static class GroupResults
{
    public static Task<CommandHandlerResult> Refused(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));

    public static Task<CommandHandlerResult> Invalid(string message) => Refused(DiagnosticCodes.GroupInvalid, message);

    public static GroupRecord? Find(Document document, Guid id) => document.Groups.FirstOrDefault(group => group.Id == id);

    public static Task<CommandHandlerResult> NotFound(Guid id)
        => Refused(DiagnosticCodes.GroupNotFound, $"No group with id '{id}' exists in the document.");

    // Item 1: the identity of a body: the identifier of the first body of its chain of consumers.
    public static Guid Identity(BodyRecord body) => body.Origin?.Id ?? body.Handle.Id;

    // Item 1: the live body of an identity, or null when no live body has it.
    public static BodyRecord? Body(Document document, Guid identity)
        => document.Bodies.FirstOrDefault(body => Identity(body) == identity);

    // Item 2: the group that holds the member, or null. A body or a group is a member of one group at most.
    public static GroupRecord? Owner(Document document, Guid member)
        => document.Groups.FirstOrDefault(group => group.Members.Contains(member));

    // Item 3: the identity of the first body of a member: the member itself for a body, and the first body of the first member
    // of a group, through each level. The walk stops at a group that it has seen.
    public static Guid FirstBody(Document document, Guid member)
    {
        var seen = new HashSet<Guid>();
        while (Find(document, member) is { } group && seen.Add(group.Id) && group.Members.Count > 0)
            member = group.Members[0];
        return member;
    }
}
