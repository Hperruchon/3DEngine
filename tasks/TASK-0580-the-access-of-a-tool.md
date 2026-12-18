---
id: 0580
title: A query checks that a cylinder of a tool on the axis of a screw is free of each body
status: Done
phase: K20
opened: 2026-12-18
depends-on: [0572]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0231, 0235, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0254, 0255, 0256, 0259, 0262, 0263, 0264]
writes:
  create:
    - tasks/TASK-0580-the-access-of-a-tool.md
    - docs/adr/0264-the-access-of-a-tool.md
    - Engine.Core/Queries/CheckToolAccessQuery.cs
    - Engine.Core/Queries/CheckToolAccessQueryHandler.cs
    - Engine.Tests/Queries/CheckToolAccessTests.cs
  modify:
    - tasks/TASK-0580-the-access-of-a-tool.md
    - tasks/TASK-0579-a-pattern-of-a-body.md
    - docs/adr/0264-the-access-of-a-tool.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/Queries/CheckPosesQueryHandler.cs
    - Engine.Tests/Hosting/DocumentWriteGateTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0580 — A query checks that a cylinder of a tool on the axis of a screw is free of each body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K20 comes after K18 (TASK-0572), which gives the place of a screw. The loop of the owner of 2026-12-18 lets the session take
the recommended option of each choice.

## Goal

The agent can check that a key or a screwdriver reaches each screw of an assembly.

## Scope (in)

1. The query `CheckToolAccess` (ADR-0264 item 1).
2. The obstacles in the cylinder of the tool (item 2).
3. The state of one pose (item 3).

## Scope (out)

- A tool of more than one cylinder.
- A path of the tool that is not on the axis of the screw.

## Acceptance criteria

- [x] A body on the axis above the head blocks the tool at its distance, and a shorter tool passes
      (`CheckToolAccessTests.A_Body_On_The_Axis_Above_The_Head_Blocks_The_Tool`).
- [x] A body beside the axis blocks only a tool that reaches it; a touch does not block
      (`A_Body_Beside_The_Axis_Blocks_Only_A_Tool_That_Reaches_It`).
- [x] The tool of a countersunk head starts at the seat (`The_Tool_Of_A_Countersunk_Head_Starts_At_The_Seat`).
- [x] The refusals and a screw with no place (`A_Wrong_Screw_Or_Size_Is_Refused_And_A_Screw_With_No_Place_Is_Undecided`).
- [x] A pose moves the bodies and the axis of the screw, and two poses are refused
      (`A_Pose_Moves_The_Bodies_And_The_Axis_Of_The_Screw`).
- [x] The query leaves the Document as it was (`DocumentWriteGateTests`, whose scene gets a plate with a screw).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.564

## Method

Mechanical: the place of the screw from `ScrewPlace`, as `CheckScrews` reads it.
Judgement:  the nearest point of each clipped piece in place of samples, and the tool from the top of the head (ADR-0264).
Weakest:    the window does not show the result.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after K21. The query, five tests, thirteen injections, ADR-0264 and ledger entry v0.564. Records the green run
  of TASK-0579. Closed at v0.564.
- 2026-12-18: the entry names the lost macOS runner of attempt 1 of the run of `main` after the merge of K21.
- 2026-12-18: run 50378385362 of the branch (`97166779`) passed on each job at attempt 2. TASK-0581 records it.
