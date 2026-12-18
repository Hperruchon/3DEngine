---
id: 0578
title: An instance of a body has the shape of its source at its own placement, and follows each change of that shape
status: Done
phase: P20
opened: 2026-12-18
depends-on: [0577]
governed-by: [0004, 0006, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0049, 0054, 0058, 0059, 0060, 0076, 0083, 0089, 0112, 0114, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0185, 0188, 0189, 0190, 0191, 0192, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262]
writes:
  create:
    - tasks/TASK-0578-an-instance-of-a-body.md
    - docs/adr/0262-an-instance-of-a-body.md
    - Engine.Core/Commands/AddInstanceCommand.cs
    - Engine.Core/Commands/AddInstanceCommandHandler.cs
    - Engine.Core/Commands/InstanceFollow.cs
    - Engine.Tests/Commands/InstanceTests.cs
  modify:
    - tasks/TASK-0578-an-instance-of-a-body.md
    - tasks/TASK-0577-a-ring-that-turns.md
    - docs/adr/0262-an-instance-of-a-body.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/diagnostics.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - Engine.Contracts/BodyRecord.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/Commands/PlaceBodyCommandHandler.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Features/FeatureList.cs
    - Engine.Core/Features/KernelProjection.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/Queries/GetBodyInfoQuery.cs
    - Engine.Core/Queries/GetBodiesQueryHandler.cs
    - Engine.Core/Queries/GetBodyInfoQueryHandler.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
  forbid:
    - Engine.Kernel/**
---

# TASK-0578 — An instance of a body has the shape of its source at its own placement, and follows each change of that shape

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P20, the second stage of the assembly track (ADR-0157 item 1). The owner answered Q0 to Q4 with "all a" on 2026-12-18: start
before R24, a field `Source` on the body record, `AddInstance` and `MakeIndependent`, instances that follow their source, and
instances that become unresolved when their source is gone. This task is P20a; P20b keeps `MakeIndependent` (ADR-0262 item 5).
The change of `Engine.Contracts` has its ADR in the same commit.

## Goal

A design uses one shape several times, and an edit of the shape changes each use.

## Scope (in)

1. The field `Source` and the kind `Instance` (ADR-0262 item 1).
2. The command `AddInstance` (item 2).
3. The follow of the source in the bus, and the refusal of a step that consumes an instance (item 3).
4. The fault of an instance whose source is gone (item 4).

## Scope (out)

- `MakeIndependent` (row P20b).
- A mark of the source of an instance in the window.

## Acceptance criteria

- [x] An instance has the box, the mass, the faces and the kernel solid of a second box at the same placement
      (`InstanceTests.An_Instance_Has_The_Shape_Of_Its_Source_At_Its_Own_Placement`).
- [x] A SetBoxSize and a Translate of the source change the instance in the same step; Undo and Redo give each record
      (`An_Instance_Follows_Each_Change_Of_The_Shape_Of_Its_Source`).
- [x] A Translate and a Subtract of an instance are refused with `E-INSTANCE-CONSUMED`; PlaceBody moves it; an instance of an
      instance names the first source (`An_Instance_Moves_By_PlaceBody_Only_And_Names_The_First_Source`).
- [x] A RemoveBody of the source leaves the instance with its last key and `W-INSTANCE-SOURCE-GONE`
      (`An_Instance_Whose_Source_Is_Gone_Keeps_Its_Last_Shape_With_A_Fault`).
- [x] An open of the file gives the same records and the same box (`An_Open_Gives_The_Same_Instances`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.562

## Method

Mechanical: the command in the form of PlaceBody, the follow in the form of the follow of the joints, and one case in each walk
of the owned kernel.
Judgement:  the refusal of a step that consumes an instance, and the split of `MakeIndependent` into P20b (ADR-0262 items 3, 5).
Weakest:    the window was not run with an instance; the host projects a body by its geometry key and its placement.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after R50. The field, the command, the follow, the refusal, two codes, five tests, ADR-0262 and ledger
  entry v0.562. The first case of the instance in the walk of the solid made its frame larger, and the 150 turns of the
  bookcase overflowed the stack; the case is now a method of its own, as the Hole. Records the green run of TASK-0577. Closed
  at v0.562.
- 2026-12-18: run 50366719146 of the branch (`425606ee`) passed on each job. TASK-0579 records it.
