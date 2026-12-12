---
id: 0547
title: Groups of bodies, rigid by default
status: Done
phase: P18
opened: 2026-12-12
depends-on: [0546]
governed-by: [0004, 0006, 0007, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0037, 0045, 0060, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0089, 0092, 0093, 0098, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0112, 0113, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0153, 0155, 0158, 0163, 0166, 0167, 0168, 0169, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0179, 0184, 0187, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0199, 0200, 0201, 0202, 0203, 0204, 0209, 0211, 0212, 0215, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0227, 0228, 0229, 0231, 0232, 0233, 0234, 0235]
writes:
  create:
    - tasks/TASK-0547-groups-of-bodies.md
    - docs/adr/0235-groups-of-bodies.md
    - Engine.Contracts/Groups/GroupRecord.cs
    - Engine.Core/Commands/AddGroupCommand.cs
    - Engine.Core/Commands/AddGroupCommandHandler.cs
    - Engine.Core/Commands/RemoveGroupCommand.cs
    - Engine.Core/Commands/RemoveGroupCommandHandler.cs
    - Engine.Core/Commands/GroupResults.cs
    - Engine.Core/Queries/GetGroupsQuery.cs
    - Engine.Core/Queries/GetGroupsQueryHandler.cs
    - Engine.Tests/Commands/GroupTests.cs
    - 3DEngine.ImageTests/GroupRowTests.cs
  modify:
    - tasks/TASK-0547-groups-of-bodies.md
    - docs/adr/0235-groups-of-bodies.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0232-the-constraints-in-the-view.md
    - docs/adr/README.md
    - Engine.Contracts/Groups/GroupRecord.cs
    - Engine.Contracts/Document.cs
    - Engine.Contracts/Handlers/ICommandHandler.cs
    - Engine.Core/StepHistory.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/Commands/AddGroupCommand.cs
    - Engine.Core/Commands/AddGroupCommandHandler.cs
    - Engine.Core/Commands/RemoveGroupCommand.cs
    - Engine.Core/Commands/RemoveGroupCommandHandler.cs
    - Engine.Core/Commands/GroupResults.cs
    - Engine.Core/Commands/JointTree.cs
    - Engine.Core/Commands/JointFollow.cs
    - Engine.Core/Queries/GetGroupsQuery.cs
    - Engine.Core/Queries/GetGroupsQueryHandler.cs
    - Engine.Core/Queries/GetJointsQueryHandler.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Engine.Tests/Commands/GroupTests.cs
    - Engine.Tests/Http/EventPayloadSchemaTests.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - 3DEngine.App/SessionJoints.cs
    - 3DEngine.App/ConstraintTree.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Constraints.cs
    - 3DEngine.App/Ui/DesktopUi.Panel.cs
    - 3DEngine.ImageTests/GroupRowTests.cs
    - docs/diagnostics.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
---

# TASK-0547 — Groups of bodies, rigid by default

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P18 of `docs/roadmap.md`. ADR-0157 item 1 makes a group rigid by default, and G9 A of 2026-12-06 (ADR-0213) makes its
rigidity a fixed joint as placed from each member to its first member. On 2026-12-12 the owner said "Start P18" and took the
recommended option of its four questions.

## Goal

The Document holds named groups of bodies. A rigid group fixes its members to its first body, so the group moves as one body,
and the structure view shows each group with its members under it.

## Scope (in)

1. The record `GroupRecord` in the Document, with its events and its Undo (ADR-0235 items 1 and 5).
2. `AddGroup` with its members and its joints, `RemoveGroup`, and `GetGroups` (items 2, 3, 6 and 8).
3. The order of the joints of a group in the log (item 4).
4. Four new codes (item 7).
5. The rows of the groups in the structure tree (item 9).
6. ADR-0235, which amends ADR-0193 and ADR-0232.

## Scope (out)

- An action of a group on the ring (Q3 A: a later row of track R).
- Several parents of a body (P11d2).
- A refusal of a `RemoveJoint` of a joint of a group.

## Acceptance criteria

- [x] A rigid group fixes each member to its first body as placed, and no body moves; a move of the first body carries the
      members.
- [x] A member that a joint holds, or that is above the first body, is refused with `E-GROUP-MEMBER-HELD`.
- [x] A group of groups joins the first bodies, and `RemoveGroup` removes the group and its joints; Undo and Redo move both.
- [x] The structure tree shows each group as a row with its members under it, and a tap on the row selects nothing.
- [x] An injection for each rule makes a named test fail (24 of 24).
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49029477903).

## Decisions

The owner took Q1 A to Q4 A on 2026-12-12 (ADR-0235, "Context"). The session chose the identity of a member (the first body of
its chain of consumers), the frame of the first body as the parent connector, the name-based identifiers of the joints, the
place of a group joint in the order of the log, the rule of one group for each member, and the C# name `BodyGroupId`. The owner
can change these choices.

## Method

Mechanical: the lists of the bus and of the step, the schema of the events and of the codes, the registry of the codes, the
            index of the ADRs and the history lines of the amended ADRs.
Judgement:  the identity of a member, the order of the joints of a group, and the tree with the rows of the groups.
Weakest:    no test runs the window host, so the call that gives the groups to the tree (`NativeThreeDEngine`) has no test.
Self-review: I read the whole diff before the commit. The bus gives the groups the same lists as the requirements, so an
             Undo and a Redo need no new code. The joints of a group take a name-based identifier, so `GetJoints`, the
             follow and the tree under a body needed the new order of the log; a test checks it. The tree of the window
             reads the members by the first body of each chain, as the record holds them.

## Progress

- 2026-12-12: opened. The owner took Q1 A to Q4 A on 2026-12-12.
- 2026-12-12: run 49029477903 of `129cb238` passed each of its 7 jobs in attempt 1. Done at v0.531.
