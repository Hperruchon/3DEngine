---
id: 0581
title: MakeIndependent gives an instance the shape of its source at the step, which the owned kernel builds from the steps before it
status: Done
phase: P20b
opened: 2026-12-18
depends-on: [0578]
governed-by: [0004, 0012, 0013, 0016, 0019, 0021, 0028, 0031, 0033, 0035, 0037, 0039, 0054, 0058, 0059, 0060, 0076, 0083, 0089, 0112, 0114, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0185, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265]
writes:
  create:
    - tasks/TASK-0581-an-instance-becomes-independent.md
    - docs/adr/0265-an-instance-becomes-independent.md
    - Engine.Core/Commands/MakeIndependentCommand.cs
    - Engine.Core/Commands/MakeIndependentCommandHandler.cs
    - Engine.Tests/Commands/MakeIndependentTests.cs
  modify:
    - tasks/TASK-0581-an-instance-becomes-independent.md
    - tasks/TASK-0580-the-access-of-a-tool.md
    - docs/adr/0265-an-instance-becomes-independent.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/register.md
    - docs/diagnostics.md
    - docs/CURRENT-STATE.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - Engine.Core/Commands/InstanceFollow.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Features/FeatureList.cs
    - Engine.Core/Features/KernelProjection.cs
    - Engine.Core/Sketch/FeatureGraph.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0581 — MakeIndependent gives an instance the shape of its source at the step, which the owned kernel builds from the steps before it

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P20b comes after P20a (TASK-0578). The owner chose `MakeIndependent` on 2026-12-18 (Q2 A). ADR-0262 item 5 asks the ADR
of this row to decide how the owned kernel builds a frozen shape again. The loop of the owner of 2026-12-18 lets the session
take the recommended option of each choice.

## Goal

One copy of a part can change alone, and the other copies keep following the part.

## Scope (in)

1. The command `MakeIndependent` and the code `E-INSTANCE-EXPECTED` (ADR-0265 item 1).
2. The graph before a step, which builds the frozen shape (item 2).

## Scope (out)

- The sketch points and the datum frames before the step (register entry R-0103).

## Acceptance criteria

- [x] The new body keeps the size of the box at the step and the placement of the instance; a Translate takes it; Undo gives
      the instance back (`MakeIndependentTests.The_New_Body_Keeps_The_Shape_Of_The_Source_At_The_Step`).
- [x] A later distance and a Translate of the source do not change the new body of a copy of a pattern, and an open gives the
      same records and solid (`A_Later_Distance_Does_Not_Change_The_New_Body_And_An_Open_Gives_The_Same_Body`).
- [x] The refusals (`A_Body_That_Is_Not_A_Live_Instance_With_A_Source_Is_Refused`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.565

## Method

Mechanical: the command in the form of Translate, a consumer and a creator.
Judgement:  the graph before the step in place of a solid in the Document (ADR-0265).
Weakest:    the sketch points and the datum frames are those of now (R-0103).
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after K20. The command, the graph before a step, three tests, eleven injections, ADR-0265, R-0103 and
  ledger entry v0.565. Records the green run of TASK-0580. Closed at v0.565.
- 2026-12-18: run 50383339364 of the branch (`92dcfde3`) passed on each job. Entry v0.566 records it.
