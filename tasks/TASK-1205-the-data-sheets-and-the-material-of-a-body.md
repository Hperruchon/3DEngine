---
id: 1205
title: A project keeps its data sheets, and each body its material and its filling
status: Done
phase: B2.1
opened: 2026-12-25
depends-on: [0649, 0656, 0657, 0659]
governed-by: [0004, 0006, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0277, 0281, 0286, 0287, 0288, 0289, 0290, 0291, 0292, 0295, 0296, 0297, 0298, 0299, 0604]
writes:
  create:
    - tasks/TASK-1205-the-data-sheets-and-the-material-of-a-body.md
    - Design.Contracts/Data/DataSheetRecord.cs
    - Design.Contracts/Data/DataValue.cs
    - Design.Contracts/Making/MakingRecord.cs
    - Design.Core/Commands/AddDataSheetCommand.cs
    - Design.Core/Commands/AddDataSheetCommandHandler.cs
    - Design.Core/Commands/DataSheetResults.cs
    - Design.Core/Commands/MakingResults.cs
    - Design.Core/Commands/RemoveDataSheetCommand.cs
    - Design.Core/Commands/RemoveDataSheetCommandHandler.cs
    - Design.Core/Commands/RemoveDataValueCommand.cs
    - Design.Core/Commands/RemoveDataValueCommandHandler.cs
    - Design.Core/Commands/SetBodyMaterialCommand.cs
    - Design.Core/Commands/SetBodyMaterialCommandHandler.cs
    - Design.Core/Commands/SetDataValueCommand.cs
    - Design.Core/Commands/SetDataValueCommandHandler.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Data/DataSheetText.cs
    - Design.Core/Data/DataValues.cs
    - Design.Core/HistoryKinds/DataSheetKind.cs
    - Design.Core/HistoryKinds/MakingFollow.cs
    - Design.Core/HistoryKinds/MakingKind.cs
    - Design.Core/Queries/GetDataSheetsQuery.cs
    - Design.Core/Queries/GetDataSheetsQueryHandler.cs
    - Design.Core/Queries/GetMakingQuery.cs
    - Design.Core/Queries/GetMakingQueryHandler.cs
    - Design.Tests/Data/DataSheetTests.cs
    - Design.Tests/Making/MakingTests.cs
    - docs/adr/0604-the-data-sheets-and-the-material-of-a-body.md
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - tasks/TASK-1205-the-data-sheets-and-the-material-of-a-body.md
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Schema/FieldSchema.cs
    - Design.Core/CommandBus.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/RecordKind.cs
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/HistoryKinds/StepFollow.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/History/RecordKindsTests.cs
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Http/SchemaEndpointGateTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - Design.Values/DecimalText.cs
    - Design.Values/ValueState.cs
    - docs/adr/0060-unit-kind-in-the-command-schema.md
    - docs/adr/0287-units-of-outputs-and-results.md
    - docs/adr/0297-one-description-for-each-kind-of-record.md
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
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Data/Cases/**
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - testdata/**
---

# TASK-1205 — A project keeps its data sheets, and each body its material and its filling

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B2.1 of `docs/design/order.md`. The calculations need numbers of a material, with their low side, high side, unit, state and source. A project
cannot hold them, and no body has a material.

## Goal

A project holds data sheets, and each body can have a material and a filling that come back as typed.

## Scope (in)

- `DataValue`, `DataSheetRecord` and `MakingRecord`, with their five commands and two queries.
- The closed list of the keys of a material, and 17 kinds of unit.
- What a union, a cut, a removal and an independent copy do to the material of a body.

## Scope (out)

- The library of the app, `GetLibrary` and the first sheet: B5.4. The process: B7.1. The window: a later row.

## Acceptance criteria

- [x] A missing value stays missing, and a newer sheet changes no old project.
- [x] Each unit comes back exactly, and a filling of 15 % and one of 25 % come back as typed (DAT-111).
- [x] Each case of B2.0 for this row gives its answer.
- [x] Another agent accepts ADR-0604, and each planted fault fails a test.

## Outcome

An agent copies a data sheet into the project and gives a body its material and its filling. A union of two materials loses the material, and the
author of the project sees this choice and three others in `docs/fr/choix-faits-sans-toi.md`.

## Method

The cases were written before the code, and no case changed.

Weakest: the numbers that a key refuses, for example 0 for a density. They come from the meaning of the key, and no case gives them.

Self-review: another agent read the diff. It found 4 medium and 5 low findings and one suspicion, with no critical or high one. ADR-0604 is more
exact about a value with no condition, a copy of an instance and later rules, `docs/limits.md` names the gap of the preview, and the code limits the typed
values to 100. Each correction of the code has a test. Fourteen planted faults of fourteen make a test fail. Two of them did not at first, so their tests are
stronger now. No second look, because no finding was critical or high.

## Progress

- 2026-12-25: opened on the branch `b2-1-values`, from main at v0.663. The records, the commands, the queries, ADR-0604 and the tests.
- 2026-12-25: the review is corrected. The ledger and the pages of the owner. Done at v0.666.
