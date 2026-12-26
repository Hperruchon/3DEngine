---
id: 0235
title: Groups of bodies, rigid by default
status: Amended
topic: Assembly, joints
date: 2026-12-12
supersedes: []
superseded-by: []
amends: ['0193', '0232']
amended-by: ['0237', '0297']
affects:
  - Design.Contracts/Groups/GroupRecord.cs
  - Design.Contracts/Document.cs
  - Design.Contracts/Handlers/ICommandHandler.cs
  - Design.Core/StepHistory.cs
  - Design.Core/CommandBus.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Commands/AddGroupCommand.cs
  - Design.Core/Commands/AddGroupCommandHandler.cs
  - Design.Core/Commands/RemoveGroupCommand.cs
  - Design.Core/Commands/RemoveGroupCommandHandler.cs
  - Design.Core/Commands/GroupResults.cs
  - Design.Core/Commands/JointTree.cs
  - Design.Core/Commands/JointFollow.cs
  - Design.Core/Queries/GetGroupsQuery.cs
  - Design.Core/Queries/GetGroupsQueryHandler.cs
  - Design.Core/Queries/GetJointsQueryHandler.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Tests/Commands/GroupTests.cs
  - Design.Tests/Http/EventPayloadSchemaTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Client.App/SessionJoints.cs
  - Client.App/ConstraintTree.cs
  - Client.App/SessionScreen.cs
  - Client.App/Window/AssemblyMarks.cs
  - Client.App/Window/PartsList.cs
  - Client.App/Ui/WindowUi.Panel.cs
  - Client.App.Tests/GroupRowTests.cs
  - Design.Core/HistoryKinds/GroupKind.cs
enforced-by: Design.Tests/Commands/GroupTests.cs
notes: P18. ADR-0157 item 1 makes a group rigid by default; G9 A of 2026-12-06 (ADR-0213) makes the rigidity a fixed joint as placed from each member to the first member; the owner took the recommended option of four questions on 2026-12-12.
---

# ADR-0235 — Groups of bodies, rigid by default

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 item 1 gives the first stage of the assembly track: the bodies of one part Document with groups, and a group is rigid
by default. Row P18 of the roadmap adds the group to the Document as a named set of parts by identity, which can hold groups.
G9 A of 2026-12-06 (ADR-0213) makes the rigidity of a group a "Fix here" joint of P11c1 (ADR-0228) from each member to its
first member, so the graph of P11d2 sees a group as joints. P18 comes before P11d2.

Before this ADR the Document had no group of bodies. The word "group" named only the group of the commands of a proposal
(`Command.GroupId`, ADR-0188), which is a different thing. A body had one parent joint (ADR-0193 item 6), and each joint had
the identifier of its command `AddJoint` (ADR-0193 item 1).

On 2026-12-12 the owner took the recommended option of four questions:

- **Q1 A:** a new record `GroupRecord` (identifier, name, members) goes in the Document. `AddGroup` also writes one fixed joint,
  as placed, from the first member to each other member. `AddGroup` takes `rigid` false to make no joints.
- **Q2 A:** a member that a joint already holds is refused with the new code `E-GROUP-MEMBER-HELD`, until P11d2 permits
  several parents.
- **Q3 A:** a group of groups joins the first body of each inner group to the first body of the outer group. The structure
  tree shows each group as a row with its members under it. The ring gets no action: a later row of track R adds it.
- **Q4 A:** `RemoveGroup` removes the group record and the joints that its `AddGroup` made. The bodies stay where they are.

## Decision

1. **The record (Q1 A, amends ADR-0193 item 1).** The Document holds groups (`Document.Groups`, the record `GroupRecord` of
   `Design.Contracts/Groups/GroupRecord.cs`): the identifier of the command `AddGroup`, a name, the members in the order of the
   command, `Rigid`, and the identifiers of the joints of the group. A record never changes. The name has the rules of a body
   name (ADR-0028 item 3) and is not empty. A member that is a body is its identity: the identifier of the first body of its
   chain of consumers (`BodyRecord.Origin`, ADR-0227 item 5). So the member stays when a later command consumes its body, as a
   datum names its part (ADR-0157 item 1). A member that is a group is the identifier of that group. A joint of a group has a
   name-based identifier of the command and of its child (`GeometryKeys.Derive`), because one command makes each joint of the
   group. Each other joint keeps the identifier of its command.
2. **The members.** `AddGroup` takes two or more members, separated by commas, as `CheckInterference` takes its bodies. Each
   member is a live body, by its identifier or by its identity, or a group. A member is in the list one time, and a body or a
   group is a member of one group at most. So the groups make a tree.
3. **The rigidity (G9 A, Q1 A, Q2 A and Q3 A).** The first body of a member is the body itself, or the first body of the first
   member of a group, through each level. A rigid group gets one fixed joint as placed (ADR-0228 items 1 and 2) from the first
   body of its first member to the first body of each other member, in the order of the members. The parent connector is the
   frame of the first body itself, so no face and no datum is necessary. No body moves. A member whose first body is the child
   of a joint, or is above the first body of the group in the tree of the joints, is refused with `E-GROUP-MEMBER-HELD`: its
   joint would give the body a second parent or close a loop (ADR-0193 item 6). A group with `rigid` false makes no joint.
4. **The order of the joints (amends ADR-0193 item 7).** A joint of `AddJoint` has the place of its command in the log. A joint
   of a group has the place of the command of its group, then its place in the joints of the group (`JointTree.LogOrder`).
   `GetJoints`, the follow of the joints (ADR-0227) and the tree under a body (`JointTree.Subtree`) use this order.
5. **The commit.** A handler gives `CreatedGroups` and `RemovedGroups`, with the rule of the requirements (ADR-0226 item 5) and
   no change. The commit emits `group.created`, with the whole record, and `group.removed`, after the requirement events. So
   `AddGroup` emits its `joint.created` events before its `group.created`. An Undo and a Redo move a group as a requirement.
6. **The commands (Q4 A).** `AddGroup` takes `name`, `memberIds` and `rigid` (true by default), and gives `groupId`.
   `RemoveGroup` takes `groupId`. It removes the group and each of its joints that the Document still holds, and no body moves.
   A group that is a member of another group is refused: the outer group goes first. The C# property of the parameter is
   `BodyGroupId`, because `Command.GroupId` is the group of a proposal.
7. **The codes.** `E-GROUP-ID-IN-USE`, `E-GROUP-NOT-FOUND`, `E-GROUP-INVALID` and `E-GROUP-MEMBER-HELD`, in the namespace
   `GROUP` (`docs/diagnostics.md`).
8. **The query.** `GetGroups` gives each group in the order of the log of its `AddGroup`, with its record and `Bodies`: the
   live body of each member, or null for a member that is a group or whose body no live body continues.
9. **The tree of the structure view (Q3 A, amends ADR-0232 item 2).** The window reads the groups with the joints
   (`SessionJoints.Groups`). A group is a row with its name and the words "group", ", rigid" for a rigid group, and the count of
   its members, as "group, rigid · 3 members". Its members come under it with one step of indent, a member group as a row too.
   A group comes at the place of its first body in the order of the bodies. A joint of a group puts no body under another: the
   group shows them. A tap on the row of a group selects nothing.

## Alternatives considered

- **Derived joints (Q1 B).** The group has a flag `Rigid`, and the engine computes the joints when it places the bodies. No
  `RemoveJoint` can break a group, but each code that places a body must learn the groups.
- **Keep or replace the joint of a held member (Q2 B and C).** The group is then rigid only where its joints are fixed, or a
  command removes a joint that the person made. Both hide a change.
- **Engine only (Q3 B).** The person sees no group in the window.
- **Remove the group only (Q4 B).** The joints stay, and the bodies stay fixed with no group to say why.

## Consequences

**Good:** the graph of P11d2 sees a group as joints, so it needs no code of its own for a group. A group moves as one body
through the joints that exist. An Undo of `AddGroup` removes the group and its joints in one step.

**Bad:** `RemoveJoint` can remove a joint of a group, and the group is then not rigid in fact. A body that a joint holds cannot
be a member of a rigid group, except as its first body, until P11d2. A member whose body a boolean consumed into the body of
another member has no live body of its own: the result keeps the origin of the first consumed body. The ring has no action
for a group.

## History

- 2026-12-12 · TASK-0547 · Accepted: the answers Q1 A to Q4 A of the owner of 2026-12-12. Amends ADR-0193 items 1 and 7 and
  ADR-0232 item 2.
- 2026-12-13 · TASK-0550 · Amended by ADR-0237 item 1: a held member is refused because a joint of a group is fixed, and a
  later parent joint of a body must be planar.
- 2026-12-25 · TASK-0657 · ADR-0297 amends item 5: the groups are in the list `CommandHandlerResult.Changes`, in place of two lists. The rule does not change.
- 2026-12-26 · TASK-0681 · No decision changes. The marks and the tree are in `Client.App/Window`, so `affects` names their files.
