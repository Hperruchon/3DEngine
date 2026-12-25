---
id: 1216
title: A body has a process and a direction down, and the data sheets of the processes and of five more materials come with the app
status: Done
phase: B7.1
opened: 2026-12-25
depends-on: [1207, 1215, 1622]
governed-by: [0004, 0007, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0288, 0289, 0290, 0291, 0295, 0297, 0298, 0299, 0301, 0302, 0304, 0307, 0401, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0800, 0805]
writes:
  create:
    - Design.Contracts/Making/BodyDirection.cs
    - Design.Core/Commands/SetBodyProcessCommand.cs
    - Design.Core/Commands/SetBodyProcessCommandHandler.cs
    - Design.Core/Data/SizeError.cs
    - Design.Tests/Data/ProcessSheetTests.cs
    - Design.Tests/Making/BodyProcessTests.cs
    - docs/adr/0610-the-process-of-a-body.md
    - tasks/TASK-1216-the-process-of-a-body.md
    - Design.Values/Library/material/6082-t6.json
    - Design.Values/Library/material/c24.json
    - Design.Values/Library/material/petg-basic.json
    - Design.Values/Library/material/petg-hf.json
    - Design.Values/Library/material/s235jr.json
    - Design.Values/Library/process/**
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Data/DataSheetRecord.cs
    - Design.Contracts/Making/MakingRecord.cs
    - Design.Core/Commands/MakingResults.cs
    - Design.Core/Commands/RemoveDataSheetCommandHandler.cs
    - Design.Core/Commands/SetBodyMaterialCommandHandler.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Data/DataSheetText.cs
    - Design.Core/Data/DataValues.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/MakingFollow.cs
    - Design.Core/HistoryKinds/MakingKind.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/GetMakingQuery.cs
    - Design.Core/Queries/GetMakingQueryHandler.cs
    - Design.Tests/Data/DataSheetTests.cs
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Making/BodyMassTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Values/Design.Values.csproj
    - Design.Values/Library/SheetLibrary.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0604-the-data-sheets-and-the-material-of-a-body.md
    - docs/adr/0805-the-mass-and-the-inertia-of-a-body.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Making/Cases/**
    - Design.Tests/Data/Cases/**
    - testdata/**
---

# TASK-1216 — A body has a process and a direction down, and the data sheets of the processes and of five more materials come with the app

## Context

The row B7.1 of `docs/design/order.md`. A body has a material, a filling and a mass (B2.1, S3.1). The checks of a gap (B7.2) need how each part is made, and
how wrong its sizes can be. The library of the app has one plastic only.

## Goal

A person or an agent says how a body is made and which side is down. The app gives the data sheets, and each number has its source.

## Scope (in)

- The fields `ProcessId` and `Down` of `MakingRecord`, and the command `SetBodyProcess`.
- What each step and an instance do to the two values.
- The family `process` of a data sheet, with its list `errors`.
- Six data sheets of a process and five of a material.
- The decision ADR-0610.

## Scope (out)

- The gap with the making and `CheckMaking`: B7.2.
- The copy with a mirror of M7-27: B7.6.
- The keys of the laser, the router and the other ways, and the list `files`: B15.1.
- A place in the window: the window comes first.

## Acceptance criteria

- [x] M7-27, first part: the process stays after a hole, a union and a change of a size, and a union of two processes has none.
- [x] DAT-112: the two PETG have their own limits.
- [x] Undo, redo, save, open and replay keep the two values as typed.
- [x] Each old project keeps its bytes and its design.
- [x] A second calculation with quaternions agrees with the direction after moves and turns.
- [x] Each number of a data sheet is read by two agents in its source.
- [x] Each planted error that changes an answer makes a test fail.

## Progress

- 2026-12-25: the command, the rules of the steps, the family, the data sheets, the tests, the decision and the ledger entry exist. The review found two low findings, and both are corrected. The row is on main v0.708 as v0.709, and the last checks pass. The task is done.

## Outcome

`SetBodyProcess`, the family `process` and eleven data sheets exist. ADR-0610 is accepted by another agent. The ledger entry of B7.1 gives the proofs and what stays.

## Method
Mechanical: the command, its code and texts, the counts, the lists.
Judgement:  the direction is fixed to the matter of the part, and a union never chooses. A sheet has no number that its maker does not give, except a choice that says so.
Weakest:    the grades of the shop and of a desktop print are our choices. Only a measure of the printer or of the shop replaces them.
Self-review: the diff was read again. A test for the end of a chain changed nothing, so it left. The planted faults showed three missing tests, and they were added.
