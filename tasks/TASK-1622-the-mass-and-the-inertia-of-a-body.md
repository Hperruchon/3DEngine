---
id: 1622
title: A person can type the mass of a body, and the query GetInertia gives its mass, its centre and its inertia
status: Done
phase: S3.1
opened: 2026-12-25
depends-on: [1205, 1618]
governed-by: [0004, 0007, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0288, 0290, 0292, 0297, 0298, 0299, 0301, 0302, 0304, 0307, 0401, 0604, 0605, 0606, 0607, 0608, 0800, 0805]
writes:
  create:
    - tasks/TASK-1622-the-mass-and-the-inertia-of-a-body.md
    - Design.Core/Commands/SetBodyMassCommand.cs
    - Design.Core/Commands/SetBodyMassCommandHandler.cs
    - Design.Core/Queries/GetInertiaQuery.cs
    - Design.Core/Queries/GetInertiaQueryHandler.cs
    - Design.Tests/Making/BodyMassTests.cs
    - docs/adr/0805-the-mass-and-the-inertia-of-a-body.md
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Making/MakingRecord.cs
    - Design.Core/Commands/MakingResults.cs
    - Design.Core/Commands/SetBodyMaterialCommandHandler.cs
    - Design.Core/Data/DataValues.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/MakingFollow.cs
    - Design.Core/HistoryKinds/MakingKind.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/GetMakingQuery.cs
    - Design.Core/Queries/GetMakingQueryHandler.cs
    - Design.Core/Queries/ShapeMoments.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Mechanics/InertiaTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Queries/SplitQueryTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0604-the-data-sheets-and-the-material-of-a-body.md
    - docs/adr/README.md
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Mechanics/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
    - testdata/**
---

# TASK-1622 — A person can type the mass of a body, and the query GetInertia gives its mass, its centre and its inertia

## Context

The row S3.1 of `docs/design/order.md`. The material and the filling of a body exist (B2.1), and so do the exact sums of a shape (S2.2). No command gives a
mass, and no query gives an inertia. The checks of a motion need both.

## Goal

A person or an agent types the mass that a scale gave. One query says the mass, the centre and the inertia of a body, and what is not known.

## Scope (in)

- The fields `Mass` and `MassGeometry` of `MakingRecord`, and the command `SetBodyMass`.
- What a step, a change of the material and an instance do to a typed mass.
- The query `GetInertia`, with the low side and the high side.
- The decision ADR-0805.

## Scope (out)

- A place in the window for the two: the window comes first.
- The mass of the parts that one buys, and the sum of the bodies that move as one: S3.2 and S3.6.
- A lower mass from the walls and the pattern of a print: nobody measured one.

## Acceptance criteria

- [x] MOT-15 comes from a material and from a typed mass, before and after a turn.
- [x] Undo, redo, save, open and replay keep the mass as typed.
- [x] Each old project keeps its bytes and its design.
- [x] A mass that is not sure says why, and a missing value is never 0 in silence.
- [x] A second calculation with exact decimal numbers agrees with the two sides.
- [x] Each planted error that changes an answer makes a test fail.

## Progress

- 2026-12-25: the task is open. The command, the query, their rules, the tests and the decision exist. 34 planted errors each make a test fail; two of them needed a new test. Left: the review, the lists, the checks.
- 2026-12-25: another agent reviewed the row and accepts ADR-0805. Its five findings are corrected, each with a test or a text. The lists are done.

## Outcome
Status: Done · the commit that closes this task · v0.700
The command `SetBodyMass`, the query `GetInertia`, the two fields of `MakingRecord` and ADR-0805 exist. 32 tests are new.

## Method
Mechanical: the command, its codes and texts, the counts, the lists.
Judgement:  the geometry key says if the shape is still the weighed one, and not the volume. A changed mass stays with the state "supposed".
Weakest:    a filling does not move the centre, and the answer only says that it can.
Self-review: I read the diff before the merge. The gate of the steps refused one use of the type of a step, and the code now asks the step for its move.
             39 planted errors each make a test fail. Another agent found that a move of a body with a fault made its mass sure again.
