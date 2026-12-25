---
id: 0663
title: An agent can read the thinnest and the thickest flat wall of a part
status: Done
phase: B4.3
opened: 2026-12-25
depends-on: [0651, 0660]
governed-by: [0001, 0004, 0008, 0012, 0016, 0018, 0028, 0033, 0036, 0037, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0231, 0235, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0253, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0282, 0287, 0288, 0289, 0290, 0291, 0298, 0299, 0302, 0604]
writes:
  create:
    - tasks/TASK-0663-the-thinnest-and-the-thickest-wall.md
    - docs/adr/0302-the-thinnest-and-the-thickest-flat-wall.md
    - Design.Contracts/Geometry/WallRange.cs
    - Design.Core/Queries/GetWallRangeQuery.cs
    - Design.Core/Queries/GetWallRangeQueryHandler.cs
    - Design.Core/Queries/FlatWalls.cs
    - Design.Tests/Hollow/WallRangeTests.cs
  modify:
    - tasks/TASK-0663-the-thinnest-and-the-thickest-wall.md
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Tests/Queries/SplitQueryTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - docs/adr/0299-the-check-of-a-gap-and-what-is-a-wall.md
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
    - Design.Tests/Hollow/Cases/**
    - testdata/**
---

# TASK-0663 — An agent can read the thinnest and the thickest flat wall of a part

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B4.3 of `docs/design/order.md`. `CheckWallsAndGaps` gives the thinnest wall only, so a box with one wall of 2.3 mm between walls of 2 mm looks correct.

## Goal

One query gives the thinnest and the thickest flat wall of a body, with their places.

## Scope (in)

- `GetWallRange`, its record, and ADR-0302.

## Scope (out)

- The hollow step: B4.1 and B4.2. The window and the warning at a round: B4.4.

## Acceptance criteria

- [x] HOL-W01 to HOL-W05 and HOL-W12 give their answers. The box with one wall of 2.3 mm is found on +x.
- [x] Each planted error of these cases fails a test.
- [x] An answer that a work limit cuts says that it is not complete.

## Outcome

`GetWallRange` gives the two walls with their places and their faces. The thickest wall works, so the smaller result of the row was not necessary.

## Method

The cases were written before the code, and no case changed. The record is in `Design.Contracts`, as the row says.

Weakest: the faces that come from several steps. The rounding of a turn leaves small steps between them, and each fault of the review was near this
place. `NoSeam` in `FlatWalls.cs` holds the rule. One planted fault, the sign of a place from the outline alone, made no test fail.

Self-review: another agent read the diff and calculated HOL-W02 and HOL-W03 from their sizes; the numbers agree. It found 2 high, 3 medium and 3 low findings.
Its second look at the correction found 1 high, 1 medium and 2 low ones. Each high and medium finding is corrected with a test that failed before.
It accepts ADR-0302 on the condition of the last corrections, which are made. No third look. Two low findings on the time stay, and the ledger entry names them.

## Progress

- 2026-12-25: opened on the branch `b4-3-walls`, from main at v0.666. The query, ADR-0302 and the tests of the cases.
- 2026-12-25: the review found four ways to a wrong complete answer: a copied tool, a turned seam, a leaning face and a hollow at a seam. They are
  corrected, each with a test.
- 2026-12-25: the second look found a lost corner of a face with three corners, and a turned copy of a tool that counted as round. They are corrected.
- 2026-12-25: the ledger, the roadmap and the pages of the owner. Done at v0.671.
