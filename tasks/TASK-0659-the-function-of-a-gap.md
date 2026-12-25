---
id: 0659
title: The function of a gap is saved, and its range comes from one table
status: Done
phase: B1.1
opened: 2026-12-25
depends-on: [0655, 0656, 0657, 0658]
governed-by: [0004, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0031, 0033, 0037, 0045, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0288, 0289, 0290, 0291, 0292, 0295, 0297, 0298]
writes:
  create:
    - tasks/TASK-0659-the-function-of-a-gap.md
    - docs/adr/0298-the-function-of-a-gap.md
    - Design.Contracts/Fits/FitRecord.cs
    - Design.Values/FitTable.cs
    - Design.Core/HistoryKinds/FitKind.cs
    - Design.Core/Commands/AddFitCommand.cs
    - Design.Core/Commands/AddFitCommandHandler.cs
    - Design.Core/Commands/SetFitCommand.cs
    - Design.Core/Commands/SetFitCommandHandler.cs
    - Design.Core/Commands/RemoveFitCommand.cs
    - Design.Core/Commands/RemoveFitCommandHandler.cs
    - Design.Core/Commands/FitResults.cs
    - Design.Core/Queries/GetFitsQuery.cs
    - Design.Core/Queries/GetFitsQueryHandler.cs
    - Design.Tests/Fits/FitTableTests.cs
    - Design.Tests/Fits/FitCommandTests.cs
  modify:
    - tasks/TASK-0659-the-function-of-a-gap.md
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Fits/Cases/**
    - testdata/**
---

# TASK-0659 — The function of a gap is saved, and its range comes from one table

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.1 of `docs/design/order.md`. The app compares each gap with one number, because it does not know what the gap is for.

## Goal

The Document holds the function of the gap between two faces, and one table gives the range of each function.

## Scope (in)

- ADR-0298: the record `FitRecord`, the commands `AddFit`, `SetFit` and `RemoveFit`, and the query `GetFits`.
- `FitTable` with the cells of the standard, and the word of a gap with two limits.

## Scope (out)

- The gap of a real pair and its verdict: `CheckFits`, row B1.2.
- The window: row B1.6.

## Acceptance criteria

- [x] A function survives undo, redo, save and open.
- [x] FIT-101, 102, 103, 105 and 107 give their answers, and their planted errors fail a test.
- [x] Each old project opens with the same design.
- [x] A size above the table answers "not verified".

## Outcome

Status: Done · v0.658. See the ledger entry v0.658.

## Method

Mechanical: the cells of the table, and the commands in the form of the commands of a screw.
Judgement: a face must be on one live body when the command names it. The word of a gap is for the limits of a drawing or of a catalogue only.
`unused-known-cases.txt` loses no line: only tests use the values until `CheckFits`, so eight lines "used by row B1.2" are new.
Weakest: the search of the body of a face. `A_Body_With_A_Fault_Stops_The_Search` and the test of a copy hold it. A chain of copies has no test.

Self-review: another agent read the diff one time. It found no critical and no high finding, 2 medium and 4 low ones, and it accepts ADR-0298. Each finding is
corrected: a body with a fault stops the search, the text of `press` is clear, a pair of faces has one function, `SetFit` keeps lost faces, the edge has a
test, and the ADR holds each rule. No second review, because no finding was critical or high.

## Progress

- 2026-12-25: opened on the branch `b1-1-functions`, from main at v0.656. The record, the commands, the query, the table and ADR-0298.
- 2026-12-25: the review of another agent is corrected. It accepts ADR-0298.
- 2026-12-25: the ledger, the roadmap and the pages of the owner.
- 2026-12-25: the quick check passed on the last content. Done at v0.658.
