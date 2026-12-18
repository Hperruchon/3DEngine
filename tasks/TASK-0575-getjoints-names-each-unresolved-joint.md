---
id: 0575
title: GetJoints names each joint whose parent or child is not a live body as unresolved, and keeps the state of its record
status: Done
phase: P0.223
opened: 2026-12-18
depends-on: [0559]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0193, 0235, 0239, 0240, 0242, 0246, 0247, 0259]
writes:
  create:
    - tasks/TASK-0575-getjoints-names-each-unresolved-joint.md
    - docs/adr/0259-getjoints-names-each-unresolved-joint.md
  modify:
    - tasks/TASK-0575-getjoints-names-each-unresolved-joint.md
    - tasks/TASK-0574-the-pdf-and-the-dxf-file-draw-the-dimension-lines.md
    - docs/adr/0259-getjoints-names-each-unresolved-joint.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - docs/register.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Queries/GetJointsQuery.cs
    - Engine.Core/Queries/GetJointsQueryHandler.cs
    - Engine.Tests/Commands/RemoveBodyTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0575 — GetJoints names each joint whose parent or child is not a live body as unresolved, and keeps the state of its record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Register entry R-0101: after `RemoveBody`, `GetJoints` gives a joint at the removed body as "tight". The exit asks a task to
decide the state with an ADR. The loop of the owner of 2026-12-18 takes an open entry with a task exit when no row is free.

## Goal

An agent that reads `GetJoints` sees which joints wait for a body.

## Scope (in)

1. The field `unresolved` of the result of `GetJoints` (ADR-0259 item 1), and its line in the guide of the agent.

## Scope (out)

- A new state in the record of a joint (`Engine.Contracts`).
- The window, which reads `GetBodyDependants` for its rows "Unresolved".

## Acceptance criteria

- [x] After a removal, `unresolved` names the joint at the removed parent and the joint at the removed child, not the other
      joint; each record keeps "tight"; an Undo empties the list
      (`RemoveBodyTests.GetJoints_Names_A_Joint_At_A_Removed_Body_As_Unresolved`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.559

## Method

Mechanical: one list from the live bodies, as `JointTree` reads them.
Judgement:  a list beside the records in place of a new state (ADR-0259).
Weakest:    no agent ran with the new field.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P0.222. The field, one test, ADR-0259 (amends ADR-0193 item 7), the line of the guide and ledger entry
  v0.559. Three injections, each restored, made the test fail: no check of the parent, no check of the child, and no list.
  Closes R-0101. Records the green run of TASK-0574. Closed at v0.559.
- 2026-12-18: run 50352292011 of the branch (`76f39909`) passed on each job. TASK-0576 records it.
