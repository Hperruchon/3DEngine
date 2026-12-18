---
id: 0579
title: A linear, a grid and a radial pattern of a body give instances of the body in one step
status: Done
phase: K21
opened: 2026-12-18
depends-on: [0578]
governed-by: [0004, 0012, 0016, 0021, 0028, 0031, 0033, 0037, 0054, 0058, 0059, 0060, 0076, 0083, 0089, 0112, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0185, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0227, 0231, 0235, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0254, 0255, 0256, 0259, 0262, 0263]
writes:
  create:
    - tasks/TASK-0579-a-pattern-of-a-body.md
    - docs/adr/0263-a-pattern-of-a-body.md
    - Engine.Core/Commands/AddPatternCommand.cs
    - Engine.Core/Commands/AddPatternCommandHandler.cs
    - Engine.Core/Commands/PatternSteps.cs
    - Engine.Tests/Commands/PatternTests.cs
  modify:
    - tasks/TASK-0579-a-pattern-of-a-body.md
    - tasks/TASK-0578-an-instance-of-a-body.md
    - docs/adr/0263-a-pattern-of-a-body.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - Engine.Core/Features/FeatureList.cs
    - Engine.Core/Features/KernelProjection.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0579 — A linear, a grid and a radial pattern of a body give instances of the body in one step

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K21 comes after P20 in the order of the assembly track. P20a (TASK-0578) gives the instance, so each copy of a pattern is an
instance. The loop of the owner of 2026-12-18 lets the session take the recommended option of each choice.

## Goal

A row, a grid or a circle of one part is one command, and an edit of the part changes each copy.

## Scope (in)

1. The command `AddPattern` (ADR-0263 item 1).
2. The values and their refusals (item 2).
3. The places of the copies (item 3).

## Scope (out)

- A pattern record in the Document, and a later edit of its count.
- A copy with a shape of its own (row P20b).

## Acceptance criteria

- [x] A linear pattern gives instances at each step, with the identifiers of `PatternSteps`, that follow an edit of the source;
      Undo removes them (`PatternTests.A_Linear_Pattern_Gives_Instances_At_Each_Step_That_Follow_The_Source`).
- [x] A grid pattern gives each place but the source, i first, with the turn of the source; the graph gives the same placement
      (`A_Grid_Pattern_Gives_Each_Place_But_The_Source_With_The_First_Direction_First`).
- [x] A radial copy is the copy before it turned about the centre (`A_Radial_Pattern_Turns_Each_Copy_About_The_Centre`).
- [x] The refusals and the most copies (`A_Pattern_With_No_Copy_Or_A_Missing_Value_Is_Refused`).
- [x] An open of the file gives the same records (`An_Open_Gives_The_Same_Copies`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.563

## Method

Mechanical: the command in the form of AddInstance, and one function of the places for the handler and the feature graph.
Judgement:  one quaternion of a step in place of a list, and the count of places with the source (ADR-0263).
Weakest:    the window was not run with a pattern.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P20a. The command, the places, five tests, ADR-0263 and ledger entry v0.563. Ten injections
  made a named test fail; a case variable in the walk of the solid overflowed the stack, and the case now declares none. Records the green run
  of TASK-0578. Closed at v0.563.
- 2026-12-18: run 50372026450 of the branch (`b13ae840`) passed on each job. TASK-0580 records it.
