---
id: 0550
title: Several parent joints of a body
status: Done
phase: P11d2
opened: 2026-12-13
depends-on: [0549]
governed-by: [0004, 0007, 0012, 0013, 0016, 0018, 0019, 0021, 0025, 0028, 0029, 0031, 0033, 0037, 0048, 0060, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0153, 0155, 0158, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0179, 0184, 0187, 0188, 0193, 0194, 0195, 0196, 0197, 0198, 0199, 0200, 0201, 0202, 0206, 0209, 0211, 0212, 0215, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0227, 0228, 0229, 0230, 0231, 0232, 0233, 0234, 0235, 0236, 0237]
writes:
  create:
    - tasks/TASK-0550-several-parent-joints-of-a-body.md
    - docs/adr/0237-several-parent-joints-of-a-body.md
    - Engine.Core/Commands/ParentPass.cs
    - Engine.Tests/Commands/SeveralParentsTests.cs
  modify:
    - tasks/TASK-0550-several-parent-joints-of-a-body.md
    - docs/adr/0237-several-parent-joints-of-a-body.md
    - docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0235-groups-of-bodies.md
    - docs/adr/0236-a-boolean-that-breaks-the-tree-of-the-joints-is-refused.md
    - docs/adr/README.md
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Commands/ParentPass.cs
    - Engine.Core/Commands/PlanarForms.cs
    - Engine.Core/Commands/JointTree.cs
    - Engine.Core/Commands/JointResults.cs
    - Engine.Core/Commands/JointFollow.cs
    - Engine.Core/Commands/AddJointCommandHandler.cs
    - Engine.Core/Commands/AddGroupCommandHandler.cs
    - Engine.Core/Commands/SetJointValueCommandHandler.cs
    - Engine.Core/Queries/GetFreeMotionsQuery.cs
    - Engine.Core/Queries/GetFreeMotionsQueryHandler.cs
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Engine.Core/Queries/CheckPosesQueryHandler.cs
    - Engine.Core/Export/UrdfExport.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - 3DEngine.App/ConstraintTree.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - Engine.Tests/Commands/SeveralParentsTests.cs
    - 3DEngine.ImageTests/ConstraintViewTests.cs
    - docs/diagnostics.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0550 — Several parent joints of a body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P11d2 of the roadmap: a shelf board sits on a side, on the back and at a distance from the floor. ADR-0193 item 6 gave
each body one parent joint. ADR-0230 (P11d1) proves the closed forms of several planar faces, and ADR-0231 (P11c2) adds the
planar joint. P0.220 (ADR-0236) refused each boolean that gave a body two parent joints, before this task. On 2026-12-13 the
owner said "Start P11d2" and answered its four questions: Q1 B, Q2 A, Q3 B and Q4 A (ADR-0237, "Context").

## Goal

A body takes several parent joints, the first of any kind and each later one planar. One pass places each body after each of
its parents, and the query and the tree give the state of each body and of each joint.

## Scope (in)

1. The one rule of `AddJoint`, a rigid `AddGroup` and the check of a boolean (ADR-0237 item 1).
2. The pass of the tree and the place from several parents (items 2 and 3).
3. The state in `GetFreeMotions` and the words of the structure tree (item 4).
4. The refusal of a value of a later joint, and the refusal of the consumers of one parent (items 5 and 6), with two new codes.
5. Finding E273 of the codebase review of 2026-12-13, because this task changes `CheckTravelQueryHandler.cs`.
6. A new row P0.221 for finding V246 (the answer of the owner of 2026-12-13, "Own task").

## Scope (out)

- The move of the dispatch of the actions of the window into a class that a test drives (V246): row P0.221.
- `TurnHandle.cs`, whose finding V242 is open (ADR-0237, "Consequences").
- A drag along the free motions in the window (R38b).
- The travel checks and the URDF export of a body with several parent joints.

## Acceptance criteria

- [x] A shelf board on the left side, on the back and at a distance of 25 from the floor is fixed, and a move of the back,
      of the side and of the floor moves it.
- [x] A move of the floor places the board after each of its parents under the floor.
- [x] With two faces, the board is partly fixed with one move along z; the walk of the motions stops at the board.
- [x] A face that cannot hold fails and refuses no edit; a later face on a slider is a check that holds, then fails.
- [x] A later parent joint that is not planar, a value of a later joint, a `PlaceBody` of the board and a loop through a
      later joint are refused. A loose joint leaves the board.
- [x] The travel checks, `CheckPoses` and the URDF export refuse a body with several parent joints.
- [x] A rigid group takes the one rule, and a union whose result gets a later planar parent applies.
- [x] An open of the file gives the same places.
- [x] The structure tree shows the count of the parent joints and the count of the joints that fail.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49138543344).

## Decisions

The owner took Q1 B, Q2 A, Q3 B and Q4 A on 2026-12-13 (ADR-0237, "Context"), and "Own task" for V246. The session chose:
a value of a later joint is refused with a new code, not ignored; a loose joint leaves its child where it is, also with other
parents; the walk of the free motions stops at a body with several parents; the window keeps `TurnHandle.HolderOf`. The owner
can change these choices.

## Method

Mechanical: the two codes and their rows in `DiagnosticCodes`, `/schema/diagnostics` and `docs/diagnostics.md`; the index of
            the ADRs and the history lines of ADR-0157, 0193, 0235 and 0236; the count of the tests; E273.
Judgement:  the pass in the order of the log with a wait for each parent; the check of a later face on a first joint that is not
            planar; the axes of the free motions of a body with several parents; the words of the tree.
Weakest:    the window shows the counts only after the read of `GetFreeMotions`; no test of the window runs the host line of
            `NativeThreeDEngine.cs` (V246, row P0.221). The tests use boxes, not a model of the owner.
Self-review: I read the whole diff before the commit. Two faults found and corrected: `Subtree` threw for a root that is
             not live, and `SetJointValue` counted loose joints as parents; each now takes the parents of the pass. The pass
             keeps the order of the walk for a tree, and each new path has an injection that a named test catches.

## Progress

- 2026-12-13: opened. The owner said "Start P11d2" and took Q1 B, Q2 A, Q3 B and Q4 A, and "Own task" for V246.
- 2026-12-13: run 49138543344 of `a354260d` passed each of its 7 jobs in attempt 1. Done at v0.534.
