---
id: 0635
title: Each number of the outputs of a command and of the result of a query declares its unit
status: Done
phase: P0.267
opened: 2026-12-20
depends-on: [0634]
governed-by: [0004, 0008, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0035, 0037, 0045, 0049, 0060, 0112, 0149, 0154, 0155, 0158, 0159, 0165, 0169, 0171, 0179, 0180, 0191, 0203, 0226, 0250, 0252, 0253, 0274, 0275, 0276, 0287]
writes:
  create:
    - tasks/TASK-0635-units-of-outputs-and-results.md
    - docs/adr/0287-units-of-outputs-and-results.md
  modify:
    - tasks/TASK-0635-units-of-outputs-and-results.md
    - tasks/TASK-0634-a-frozen-body-reads-the-sketch-at-its-step.md
    - Design.Contracts/Schema/FieldSchema.cs
    - Design.Core/Commands/CalibrateImageCommandHandler.cs
    - Design.Core/Queries/GetBoundingBoxQueryHandler.cs
    - Design.Core/Queries/GetTessellationQueryHandler.cs
    - Design.Core/Queries/GetBodyInfoQueryHandler.cs
    - Design.Core/Queries/GetSketchQueryHandler.cs
    - Design.Core/Queries/GetSheetQueryHandler.cs
    - Design.Core/Queries/GetMassPropertiesQueryHandler.cs
    - Design.Core/Queries/GetDistanceQueryHandler.cs
    - Design.Core/Queries/GetAngleQueryHandler.cs
    - Design.Core/Queries/CheckPrintMeasuresQueryHandler.cs
    - Design.Tests/Http/SchemaEndpointGateTests.cs
    - docs/adr/0060-unit-kind-in-the-command-schema.md
    - docs/adr/README.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0635 — Each number of the outputs of a command and of the result of a query declares its unit

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R-0053: the outputs of a command and the result of a query declared no unit (ADR-0060 item 7). On 2026-11-09 the owner chose
the exit "an ADR gives the units of results and outputs", with the change of `Design.Contracts` that it needs (TASK-0317). The
roadmap order has no row, and the owner said "next" on 2026-12-20.

## Goal

Each flat number of an output or a result declares a unit of the vocabulary, and a gate holds the rule.

## Scope

In: the unit `volume`, 19 fields of 10 handlers, the gate, ADR-0287.

Out: the numbers inside an object or an array, which need the nested schema of ADR-0013.

## Acceptance criteria

- [x] The gate fails when `GetDistance.distance` has no unit, and passes with the 19 units.
- [x] The schema endpoints give the unit of `CalibrateImage.scale`, `GetBoundingBox.minX` and `GetMassProperties.volume`.
- [x] The vocabulary test names `volume`.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.619.

## Method

A probe listed each field of `Outputs` and `Result` of the registered handlers: 186 fields, of which 19 numbers and integers had
no unit and 8 had one already (`CheckTravel`, `CheckPoses`, `CheckEnvelope`).

Self-review: `GetSheet.width` and `height` are in millimetres of the paper and declare "length", as the parameters of a view on a
sheet do. That is a second meaning of "length"; ADR-0287 names it.

## Progress

- 2026-12-20: opened from R-0053, written, proved by injection, and closed at v0.619.
- 2026-12-20: run 50683178170 of the branch (`a3dcf954`) passed at attempt 1; merged to `main` at `a16d3a27`, and run 50683888671 there passed (TASK-0636).
