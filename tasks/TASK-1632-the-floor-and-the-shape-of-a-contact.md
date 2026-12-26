---
id: 1632
title: A project keeps its floor and the shape of each contact
status: Done
phase: S7.5
opened: 2026-12-26
depends-on: [1627, 1631]
governed-by: [0004, 0006, 0007, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0277, 0281, 0286, 0288, 0289, 0290, 0291, 0292, 0295, 0296, 0297, 0298, 0299, 0301, 0302, 0304, 0307, 0401, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0615, 0616, 0617, 0800, 0805, 0807, 0808, 0809, 0810]
writes:
  create:
    - Design.Contracts/Mechanics/ContactShapeRecord.cs
    - Design.Contracts/Mechanics/FloorRecord.cs
    - Design.Core/Commands/ContactShapeResults.cs
    - Design.Core/Commands/FloorResults.cs
    - Design.Core/Commands/RemoveContactShapeCommand.cs
    - Design.Core/Commands/RemoveContactShapeCommandHandler.cs
    - Design.Core/Commands/RemoveFloorCommand.cs
    - Design.Core/Commands/RemoveFloorCommandHandler.cs
    - Design.Core/Commands/SetContactShapeCommand.cs
    - Design.Core/Commands/SetContactShapeCommandHandler.cs
    - Design.Core/Commands/SetFloorCommand.cs
    - Design.Core/Commands/SetFloorCommandHandler.cs
    - Design.Core/HistoryKinds/ContactShapeFollow.cs
    - Design.Core/HistoryKinds/ContactShapeKind.cs
    - Design.Core/HistoryKinds/FloorKind.cs
    - Design.Core/Mechanics/SurfaceFriction.cs
    - Design.Core/Queries/GetContactShapesQuery.cs
    - Design.Core/Queries/GetContactShapesQueryHandler.cs
    - Design.Core/Queries/GetFloorQuery.cs
    - Design.Core/Queries/GetFloorQueryHandler.cs
    - Design.Tests/Mechanics/FloorRecordTests.cs
    - Design.Values/Library/surface-pair/petg+petg.json
    - Design.Values/Library/surface-pair/petg+steel.json
    - Design.Values/Library/surface-pair/pla+steel.json
    - docs/adr/0810-the-floor-and-the-shape-of-a-contact.md
    - tasks/TASK-1632-the-floor-and-the-shape-of-a-contact.md
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Mechanics/MotionRecord.cs
    - Design.Core/CommandBus.cs
    - Design.Core/Commands/MakingResults.cs
    - Design.Core/Commands/MotionResults.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/HistoryKinds/StepFollow.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MachineReader.cs
    - Design.Core/Mechanics/MachineReading.cs
    - Design.Core/Mechanics/MotionInputs.cs
    - Design.Tests/Data/SheetLibraryTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - Design.Values/Library/SheetLibrary.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0808-the-motion-and-its-orders.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Mechanics/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
    - testdata/**
---

# TASK-1632 — A project keeps its floor and the shape of each contact

## Context

The row S7.5 of `docs/design/order.md`. The calculation of a machine on a floor exists, but a project cannot keep the floor, the shape of a foot or the
surface of a foot. ADR-0810 gives the decision.

## Goal

A project keeps its floor and its feet, and a friction that nobody knows is never a known one.

## Scope (in)

- `FloorRecord` and `ContactShapeRecord`, four commands, and the queries `GetFloor` and `GetContactShapes`.
- The friction of a body on the floor, from the data sheet of the exact pair, and three new sheets of the library.
- The floor and the contacts in `MachineReading` and in the key of a kept result.
- An empty list of held bodies in a motion when the project has a floor.

## Scope (out)

- The word of a machine on the floor and the slope that it accepts: later rows S7. The floor in the window: a later row B.
- A list of the names of the surfaces, and a surface with oil.

## Acceptance criteria

- [x] The records come back after an undo, a save and an open. Each kept old project opens with the same design and keeps its bytes.
- [x] Case DAT-113: painted steel is "not verified", and the value of steel is not used for it.
- [x] A changed floor, surface, foot or pair makes a kept result out of date.
- [x] Another agent accepts ADR-0810.

## Progress

- 2026-12-26 — The records, the commands, the queries, the reader and the tests are written.
- 2026-12-26 — The review found four faults. The critical one lost a project: `MakeIndependent` of a copy with no contact shape. The four are corrected.

## Outcome

Status: Done · the commit that closes this task · v0.735

## Method

- Mechanical: the commands, the queries and the documents. The gates hold them.
- Judgement: what each step does to the numbers of a foot, and two ranges of friction in place of one.
- Weakest: the names of the surfaces are free texts, so a wrong word gives "not verified" with no other help.

Self-review: the row adds no new word calculation, so there is no planted fault. The friction is a read of the sheets. A test compares each side of it with the case.
