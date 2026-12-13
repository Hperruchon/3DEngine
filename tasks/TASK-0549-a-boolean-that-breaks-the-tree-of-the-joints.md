---
id: 0549
title: A boolean that would break the tree of the joints is refused
status: Done
phase: P0.220
opened: 2026-12-13
depends-on: [0548]
governed-by: [0004, 0012, 0013, 0016, 0019, 0021, 0028, 0031, 0033, 0037, 0059, 0060, 0083, 0114, 0153, 0155, 0158, 0166, 0179, 0181, 0188, 0191, 0193, 0195, 0197, 0198, 0200, 0201, 0209, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236]
writes:
  create:
    - tasks/TASK-0549-a-boolean-that-breaks-the-tree-of-the-joints.md
    - docs/adr/0236-a-boolean-that-breaks-the-tree-of-the-joints-is-refused.md
    - Engine.Tests/Commands/BooleanJointTests.cs
  modify:
    - tasks/TASK-0549-a-boolean-that-breaks-the-tree-of-the-joints.md
    - docs/adr/0236-a-boolean-that-breaks-the-tree-of-the-joints-is-refused.md
    - docs/adr/0227-a-joint-follows-an-edit.md
    - docs/adr/README.md
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Commands/JointFollow.cs
    - Engine.Core/Commands/BooleanStep.cs
    - Engine.Core/Commands/SubtractCommandHandler.cs
    - Engine.Core/Commands/AddJointCommandHandler.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Tests/Commands/BooleanJointTests.cs
    - docs/diagnostics.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0549 — A boolean that would break the tree of the joints is refused

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E271 (high) of the codebase review of 2026-12-13: the follow of the joints of K32 (ADR-0227 item 1) lets a `Union`, an
`Intersect` or a `Subtract` give the result two parent joints or close a loop of joints, which ADR-0193 item 6 forbids. A
high finding goes into a task before the next product phase (`docs/templates.md`, section 7), so this task comes before
P11d2. On 2026-12-13 the owner took Q1 A of the review: refuse such a boolean with a code, and name the joint to remove first.
On 2026-12-13 the owner said "Start P0.220".

## Goal

A boolean cannot give the Document a tree of joints that `AddJoint` would refuse. The refusal names the joint to remove.

## Scope (in)

1. The check of a boolean before the backend, and the new code `E-JOINT-FOLLOW-CONFLICT` (ADR-0236 items 1 and 2).
2. Finding E272: `AddJoint` refuses the identifier of a joint of a group with `E-JOINT-ID-IN-USE` (item 3).
3. ADR-0236, which amends ADR-0227 item 1, and row P0.220 of the roadmap.

## Scope (out)

- Several parents of a body (P11d2).
- A `Hole`, a `Translate` and a `Rotate`: each consumes one body and makes one body, so the follow keeps the tree.

## Acceptance criteria

- [x] A union, an intersection and a cut of two children of joints are refused with `E-JOINT-FOLLOW-CONFLICT`, the message
      names the joint to remove, and the Document does not change; after the removal the union applies with one parent.
- [x] A union of two members of a rigid group is refused, and the message names the group.
- [x] A cut that would close a loop is refused; after the removal of the joint the root stays in place.
- [x] A boolean that keeps one parent and no loop applies as before.
- [x] `AddJoint` with the identifier of a joint of a group is refused with `E-JOINT-ID-IN-USE`.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49118366478).

## Decisions

The owner took Q1 A of the codebase review of 2026-12-13 on 2026-12-13 (ADR-0236, "Context"). The session chose one code for
both breaks, the check before the backend, the second parent joint in the order of the log as the joint to remove, and the
name of the group in the message. The owner can change these choices.

## Method

Mechanical: the code and its rows in `DiagnosticCodes`, `/schema/diagnostics` and `docs/diagnostics.md`, the index of the ADRs,
            the history line of ADR-0227 and the count of the tests.
Judgement:  the place of the check (before the backend, on each backend), one code for both breaks, and the joint that the
            message names.
Weakest:    no test of the window shows the message; the tests use boxes, not a model of the owner.
Self-review: I read the whole diff before the commit. The check maps the ends as the follow does, through the same `End`, so
             the two cannot disagree for a joint whose ends are live. A joint kept on consumed bodies is skipped, as the
             follow skips it. Only a step that makes one body of two can break the tree, so only the three booleans call it.

## Progress

- 2026-12-13: opened. The owner took Q1 A of the codebase review of 2026-12-13.
- 2026-12-13: run 49118366478 of `cc86fb9a` passed each of its 7 jobs in attempt 1. Done at v0.533.
