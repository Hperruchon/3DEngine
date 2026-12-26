---
id: 1634
title: A project keeps its electric parts and their data sheets
status: Done
phase: S5.5
opened: 2026-12-26
depends-on: [1626, 1632]
governed-by: [0004, 0007, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0288, 0289, 0291, 0297, 0298, 0299, 0301, 0302, 0304, 0307, 0401, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0615, 0616, 0800, 0805, 0807, 0808, 0810, 0812]
writes:
  create:
    - Design.Contracts/Components/ComponentRecord.cs
    - Design.Core/Commands/AddComponentCommand.cs
    - Design.Core/Commands/AddComponentCommandHandler.cs
    - Design.Core/Commands/ComponentResults.cs
    - Design.Core/Commands/RemoveComponentCommand.cs
    - Design.Core/Commands/RemoveComponentCommandHandler.cs
    - Design.Core/Commands/RenameComponentCommand.cs
    - Design.Core/Commands/RenameComponentCommandHandler.cs
    - Design.Core/Commands/SetComponentBodyCommand.cs
    - Design.Core/Commands/SetComponentBodyCommandHandler.cs
    - Design.Core/Commands/SetComponentSettingCommand.cs
    - Design.Core/Commands/SetComponentSettingCommandHandler.cs
    - Design.Core/Commands/SetComponentSheetCommand.cs
    - Design.Core/Commands/SetComponentSheetCommandHandler.cs
    - Design.Core/Data/ComponentParts.cs
    - Design.Core/Data/SheetParts.cs
    - Design.Core/HistoryKinds/ComponentKind.cs
    - Design.Core/Queries/GetComponentsQuery.cs
    - Design.Core/Queries/GetComponentsQueryHandler.cs
    - Design.Tests/Components/ComponentRecordTests.cs
    - Design.Tests/Components/ComponentSheetTests.cs
    - docs/adr/0812-the-electric-part-and-its-sheet.md
    - tasks/TASK-1634-the-electric-part-and-its-sheet.md
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Mechanics/MotorRecord.cs
    - Design.Core/Commands/AddMotorCommand.cs
    - Design.Core/Commands/AddMotorCommandHandler.cs
    - Design.Core/Commands/MechanicsResults.cs
    - Design.Core/Commands/SetDataValueCommandHandler.cs
    - Design.Core/Commands/SetMotorCommand.cs
    - Design.Core/Commands/SetMotorCommandHandler.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Data/DataSheetText.cs
    - Design.Core/Data/DataValues.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/MotorKind.cs
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/GetMotorsQueryHandler.cs
    - Design.Core/Queries/MechanicsWords.cs
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0604-the-data-sheets-and-the-material-of-a-body.md
    - docs/adr/0807-the-motor-the-spring-the-transmission-and-the-waiting-joint.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/electronique.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Electric/**
    - Design.Mechanics/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
    - testdata/**
---

# TASK-1634 — A project keeps its electric parts and their data sheets

## Context

The row S5.5 of `docs/design/order.md`. The calculations of the electric parts exist, but a project cannot keep a part. ADR-0812 gives the decision.

## Goal

A project keeps its electric parts, and no number has two places.

## Scope (in)

- `ComponentRecord`, six commands and the query `GetComponents`.
- The other kinds of the family `component`, their keys, and the connectors, the pins, the links and the table of a fuse.
- The optional part of a motor, with one sheet for the two.

## Scope (out)

- The wires, the joins and the word of a circuit: S5.6. The shape of a part: S5.11 and S5.12. The parts of a board: S9.5. The settings of a sensor: S6.2.

## Acceptance criteria

- [x] A sheet with an unknown member is refused, with the name of the member.
- [x] Each kept old project opens with the same design and keeps its bytes.
- [x] A project opens again after its body with a part is removed, copied, mirrored, joined, made independent, turned, cut or united, and after an undo.
- [x] Another agent accepts ADR-0812.

## Progress

- 2026-12-26 — The record, the sheet, the commands, the query and the tests are written.
- 2026-12-26 — The review accepts ADR-0812 with two medium and two low findings. Three are corrected in the code. Item 5 gives the last one to S5.6.

## Outcome

Status: Done · the commit that closes this task · v0.739

## Method

- Mechanical: the commands, the query and the documents. The gates hold them.
- Judgement: the part stays when its body leaves, and a copy has no part.
- Weakest: the lists of keys come from the plan, and no real sheet of a battery or a card tried them yet (S5.7).

Self-review: the row calculates no word and no number, so there is no planted fault.
