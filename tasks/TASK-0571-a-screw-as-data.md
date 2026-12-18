---
id: 0571
title: A screw is data of the Document on the axis of a hole and the plane of its seat, with a table of ISO metric sizes and heads
status: Done
phase: P19
opened: 2026-12-18
depends-on: [0570]
governed-by: [0004, 0006, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0245, 0246, 0249, 0250, 0252, 0254, 0255]
writes:
  create:
    - tasks/TASK-0571-a-screw-as-data.md
    - Engine.Contracts/Fasteners/ScrewRecord.cs
    - Engine.Core/Commands/AddScrewCommand.cs
    - Engine.Core/Commands/AddScrewCommandHandler.cs
    - Engine.Core/Commands/RemoveScrewCommand.cs
    - Engine.Core/Commands/RemoveScrewCommandHandler.cs
    - Engine.Core/Fasteners/ScrewPlace.cs
    - Engine.Core/Fasteners/ScrewTable.cs
    - Engine.Core/Queries/GetScrewsQuery.cs
    - Engine.Core/Queries/GetScrewsQueryHandler.cs
    - Engine.Tests/Commands/ScrewTests.cs
    - docs/adr/0255-a-screw-as-data.md
  modify:
    - tasks/TASK-0571-a-screw-as-data.md
    - docs/adr/0255-a-screw-as-data.md
    - docs/CURRENT-STATE.md
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Engine.Contracts/Document.cs
    - Engine.Contracts/Handlers/ICommandHandler.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/StepHistory.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/roadmap.md
    - eng/test-floor.txt
    - tasks/TASK-0570-assumptions-and-intended-contacts.md
  forbid:
    - Engine.Kernel/**
---

# TASK-0571 — A screw is data of the Document on the axis of a hole and the plane of its seat, with a table of ISO metric sizes and heads

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P19. The owner answered Q3 to Q5 on 2026-12-18 with "All a" (ADR-0254, Context). ADR-0255 records the decision.

## Goal

The Document holds each screw as data, and a query gives its table values and its place now.

## Scope (in)

1. The record, the commands, the events and the codes (ADR-0255 items 1 and 2).
2. The table of sizes and heads (item 3).
3. The place from the axis of the hole and the plane of the seat (item 4), and the query (item 5).
4. Row R51 for the drawing (item 6).

## Scope (out)

- The drawing in the window (row R51).
- The check of a screw (row K18).
- The preferred lengths of each standard.

## Acceptance criteria

- [x] A screw sits on the axis of its hole and follows the body, and Undo, Redo and a file keep it
      (`ScrewTests.A_Screw_Sits_On_The_Axis_Of_Its_Hole_And_Follows_The_Body`).
- [x] Each wrong screw is refused (`ScrewTests.Each_Wrong_Screw_Is_Refused`).
- [x] The seat is at a right angle to the axis (`ScrewTests.The_Seat_Is_At_A_Right_Angle_To_The_Axis`).
- [x] Each new command reads back its own entry (`DocumentFileTests.Each_Handler_Of_The_Catalog_Reads_Back_Its_Own_Command`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.555

## Method

Mechanical: the record, the lists of the bus and the history, the events and the query in the form of the contacts (ADR-0254).
Judgement:  the axis from the curve of the design of the face, and the place computed at each read (ADR-0255 item 4).
Weakest:    the values of the table come from public data sheets, not from the purchased standards.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P13b (v0.554). The first test showed that `GetConnectors` gives no axis for the wall of a hole, so
  the place reads `KernelProjection.Curves`. The record, the table, three tests, ADR-0255, row R51 and ledger entry v0.555.
  Seven injections, each restored, made a named test of `ScrewTests` fail: no check of the right angle, the shank along the
  outward normal, the origin at the base of the axis, no check of the head for the size, no check of the length of a
  countersunk screw, the body handle in place of the identity, and a wrong pitch of M5. Records the green run of TASK-0570.
  Closed at v0.555.
- 2026-12-18: run 50328342341 of the branch (v0.555) passed on each job. TASK-0572 records it in ledger entry v0.556.
