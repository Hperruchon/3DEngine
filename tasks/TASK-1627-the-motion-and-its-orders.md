---
id: 1627
title: A project keeps its motions and their orders
status: Done
phase: S3.3
opened: 2026-12-25
depends-on: [1624, 1626]
governed-by: [0004, 0007, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0182, 0188, 0190, 0191, 0192, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0206, 0210, 0211, 0215, 0220, 0223, 0225, 0226, 0227, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0253, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0288, 0289, 0290, 0291, 0297, 0298, 0299, 0301, 0302, 0303, 0304, 0307, 0401, 0403, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0614, 0800, 0805, 0807, 0808]
writes:
  create:
    - Design.Contracts/Mechanics/MotionRecord.cs
    - Design.Core/Commands/AddMotionCommand.cs
    - Design.Core/Commands/AddMotionCommandHandler.cs
    - Design.Core/Commands/MotionResults.cs
    - Design.Core/Commands/RemoveMotionCommand.cs
    - Design.Core/Commands/RemoveMotionCommandHandler.cs
    - Design.Core/Commands/SetMotionCommand.cs
    - Design.Core/Commands/SetMotionCommandHandler.cs
    - Design.Core/Data/OrderText.cs
    - Design.Core/HistoryKinds/MotionKind.cs
    - Design.Core/Queries/GetMotionsQuery.cs
    - Design.Core/Queries/GetMotionsQueryHandler.cs
    - Design.Tests/Mechanics/MotionRecordTests.cs
    - docs/adr/0808-the-motion-and-its-orders.md
    - tasks/TASK-1627-the-motion-and-its-orders.md
  modify:
    - CLAUDE.md
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Core/Commands/AddIntendedContactCommandHandler.cs
    - Design.Core/Data/DataSheetText.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CheckInterferenceQueryHandler.cs
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Mechanics/MotorTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - Design.Tests/Queries/MeshCrossingsTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0807-the-motor-the-spring-the-transmission-and-the-waiting-joint.md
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

# TASK-1627 — A project keeps its motions and their orders

## Context

The row S3.3 of `docs/design/order.md`. The calculation of a motor follows an order (S2.6), but a project cannot keep the orders. Rule 2 of the
determinism rules forbids an angle in the log, and a cosine and a sine lose the full turns.

## Goal

A project keeps the motions that a person wants, with each number as it was typed.

## Scope (in)

- `MotionRecord`, three commands and the query `GetMotions` (ADR-0808 items 1, 3 and 4).
- The form of the orders and its reader (item 2), and the exception to rule 2 (item 5).
- The finding E305 of the last review: a joint that waits hides a crossing of two meshes.

## Scope (out)

- The numbers of a motion: S3.4. Its word: S3.6. The typed line: S3.8. The order that waits for a component: S6.2. The floor: S7.5.
- V261 (low): its correction waits until the window shows a motor.

## Acceptance criteria

- [x] 13 decimal texts come back exact after a save and an open, and 370 degrees stays 370.
- [x] Case MOT-47 from the stored orders.
- [x] Each kept old project opens with the same design and keeps its bytes.
- [x] Two meshes that cross are a fault when their joint waits.
- [ ] Another agent accepts ADR-0808.

## Progress

- 2026-12-25 — The record, the reader of the orders, the texts and the tests are written.

## Outcome

Status: Done · the commit that closes this task · v0.722

## Method

- Mechanical: the commands, the query and the documents. The gates hold them.
- Judgement: the form of the orders, and a motion that stays whole when its joint leaves.
- Weakest: no calculation reads the orders yet, so S3.4 can find a form that is not sufficient.

Self-review: the row adds no calculation, so there is no planted fault. The reader has a refusal test for each rule.
