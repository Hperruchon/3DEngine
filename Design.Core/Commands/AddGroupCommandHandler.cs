using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Groups;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Contracts.Sketch;

namespace Design.Core.Commands;

// ADR-0235 items 1 to 3 (phase P18, TASK-0547): the command that adds a group of bodies. The order of the checks: the identifier,
// the name, the members, then for a rigid group the joints. A rigid group gets a fixed joint as placed from its
// first body to the first body of each other member (G9 A of 2026-12-06), so no body moves. The joints use the + - * / of
// JointTree.AsPlaced only (CLAUDE.md, determinism rules 1 to 4).
public sealed class AddGroupCommandHandler : ICommandHandler, ICommandEncoder
{
    // Item 3: the connector of the parent of each joint of a group is the frame of the first body itself.
    private static readonly DatumFrame BodyFrame = new(new DatumPoint(0, 0, 0), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));

    public string CommandName => "AddGroup";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["name"] = new("string", Required: true),
            ["memberIds"] = new("string", Required: true),
            ["rigid"] = new("boolean", Required: false),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["groupId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddGroupCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = add.GroupName,
            ["memberIds"] = add.MemberIds,
            ["rigid"] = add.Rigid,
        };
    }

    public Command Create(CommandInput input) => new AddGroupCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        GroupName = (string)input.Parameters["name"]!,
        MemberIds = (string)input.Parameters["memberIds"]!,
        Rigid = input.Parameters.GetValueOrDefault("rigid") is not false,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var add = (AddGroupCommand)command;

        // Item 1: a group takes the identifier of its command, as a requirement does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return GroupResults.Refused(DiagnosticCodes.GroupIdInUse, $"The log holds a command with the id '{add.CommandId}', and a group takes the id of its command.");
        if (add.GroupName.Length == 0)
            return GroupResults.Invalid("A group has a name, and the name is empty (ADR-0235 item 1).");
        if (BodyNames.Refusal(add.GroupName) is { } name)
            return GroupResults.Invalid($"{name} A group name has the rules of a body name (ADR-0235 item 1).");

        // Item 2: two or more members, each a live body or a group, each once, and each in no other group.
        var items = add.MemberIds.Split(',');
        if (items.Length < 2)
            return GroupResults.Invalid("A group has two or more members, separated by commas (ADR-0235 item 2).");
        var members = new List<Guid>();
        foreach (var item in items)
        {
            if (!Guid.TryParse(item.Trim(), out var id))
                return GroupResults.Invalid($"The member '{item}' is not an identifier (ADR-0235 item 2).");
            Guid member;
            if (GroupResults.Find(document, id) is not null)
                member = id;
            else if ((document.Bodies.FirstOrDefault(body => body.Handle.Id == id) ?? GroupResults.Body(document, id)) is { } body)
                member = GroupResults.Identity(body);
            else
                return GroupResults.Invalid($"The member '{id}' is not a live body and not a group (ADR-0235 item 2).");
            if (members.Contains(member))
                return GroupResults.Invalid($"The member '{id}' is in the list two times (ADR-0235 item 2).");
            if (GroupResults.Owner(document, member) is { } owner)
                return GroupResults.Invalid($"The member '{id}' is a member of the group '{owner.Id}', and a body or a group is in one group (ADR-0235 item 2).");
            members.Add(member);
        }

        var joints = new List<JointRecord>();
        if (add.Rigid)
        {
            // Item 3: the first body of the group, and a fixed joint as placed from it to the first body of each other member.
            if (GroupResults.Body(document, GroupResults.FirstBody(document, members[0])) is not { } first)
                return GroupResults.Invalid($"The first member '{members[0]}' has no live first body (ADR-0235 item 3).");
            var all = document.Joints.ToList();
            foreach (var member in members.Skip(1))
            {
                if (GroupResults.Body(document, GroupResults.FirstBody(document, member)) is not { } child || child.Handle.Id == first.Handle.Id)
                    return GroupResults.Invalid($"The member '{member}' has no live first body of its own (ADR-0235 item 3).");
                // The answer Q2 A of 2026-12-12: a body has one parent joint until P11d2.
                if (JointTree.ParentOf(all, child.Handle.Id) is { } held)
                    return GroupResults.Refused(DiagnosticCodes.GroupMemberHeld, $"The body '{child.Handle.Id}' of the member '{member}' is the child of the joint '{held.Id}', and a joint of a group is fixed, but a later parent joint of a body must be planar (ADR-0237 item 1).");
                if (JointTree.IsAncestor(all, child.Handle.Id, first.Handle.Id))
                    return GroupResults.Refused(DiagnosticCodes.GroupMemberHeld, $"The body '{child.Handle.Id}' of the member '{member}' is above the first body '{first.Handle.Id}' in the tree of the joints, so its joint closes a loop (ADR-0235 item 3).");

                var frame = JointTree.AsPlaced(Placements.Of(first), BodyFrame, JointRecord.Fixed, JointValue.None, Placements.Of(child));
                var joint = new JointRecord(GeometryKeys.Derive(add.CommandId, child.Handle.Id), JointRecord.Fixed, first.Handle.Id, new JointConnector(null, null, BodyFrame),
                    child.Handle.Id, new JointConnector(null, null, frame), JointValue.None, null, AsPlaced: true);
                all.Add(joint);
                joints.Add(joint);
            }
        }

        var group = new GroupRecord(add.CommandId, add.GroupName, members, add.Rigid, [.. joints.Select(joint => joint.Id)]);
        var outputs = new Outputs(new Dictionary<string, object?> { ["groupId"] = group.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, createdJoints: joints, createdGroups: [group]));
    }
}
