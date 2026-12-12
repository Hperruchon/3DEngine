using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Persistence;

namespace Engine.Core.Commands;

// ADR-0235 item 6 (phase P18, TASK-0547, the answer Q4 A of 2026-12-12): the removal of a group and of each of its joints that the
// Document still holds, in the form of RemoveJointCommandHandler. The bodies keep their placements. A group that is a member of
// another group is refused: the outer group goes first.
public sealed class RemoveGroupCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveGroup";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["groupId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["groupId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["groupId"] = ((RemoveGroupCommand)command).BodyGroupId };

    public Command Create(CommandInput input) => new RemoveGroupCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyGroupId = (Guid)input.Parameters["groupId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var remove = (RemoveGroupCommand)command;
        if (GroupResults.Find(document, remove.BodyGroupId) is not { } group)
            return GroupResults.NotFound(remove.BodyGroupId);
        if (GroupResults.Owner(document, group.Id) is { } outer)
            return GroupResults.Invalid($"The group '{group.Id}' is a member of the group '{outer.Id}', so the group '{outer.Id}' goes first (ADR-0235 item 6).");

        var joints = group.Joints.Where(id => document.Joints.Any(joint => joint.Id == id)).ToList();
        var outputs = new Outputs(new Dictionary<string, object?> { ["groupId"] = group.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, removedJoints: joints, removedGroups: [group.Id]));
    }
}
