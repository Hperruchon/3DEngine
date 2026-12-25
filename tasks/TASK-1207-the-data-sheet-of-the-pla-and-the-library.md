---
id: 1207
title: The app has the data sheet of the PLA, and a body uses only the values of its filling
status: Done
phase: B5.4
opened: 2026-12-25
depends-on: [1205, 1610]
governed-by: [0004, 0008, 0016, 0018, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0231, 0235, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0289, 0290, 0291, 0295, 0298, 0299, 0604]
writes:
  create:
    - tasks/TASK-1207-the-data-sheet-of-the-pla-and-the-library.md
    - Design.Core/Data/PrintValues.cs
    - Design.Core/Queries/GetLibraryQuery.cs
    - Design.Core/Queries/GetLibraryQueryHandler.cs
    - Design.Tests/Data/SheetLibraryTests.cs
    - Design.Values/Library/SheetLibrary.cs
    - Design.Values/Library/material/other.json
    - Design.Values/Library/material/pla-basic.json
    - Design.Values/Library/surface-pair/pla+pla.json
  modify:
    - tasks/TASK-1207-the-data-sheet-of-the-pla-and-the-library.md
    - Design.Contracts/Data/DataSheetRecord.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/GetMakingQuery.cs
    - Design.Core/Queries/GetMakingQueryHandler.cs
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - Design.Tests/Making/MakingTests.cs
    - Design.Values/Design.Values.csproj
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0604-the-data-sheets-and-the-material-of-a-body.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/faits-a-confirmer.md
    - docs/design/sheets/resistance.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1207 — The app has the data sheet of the PLA, and a body uses only the values of its filling

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B5.4 of `docs/design/order.md`. The check of a catch (B5.6) and of a bar (S4.1) need the numbers of the PLA with their two sides. ADR-0604 left
the library to this row.

## Goal

The app gives the data sheet of the PLA with the source of each number, and says which of its values a body can use.

## Scope (in)

- The sheets `material/pla-basic`, `material/other` (empty) and `surface-pair/pla+pla`, their reader and the query `GetLibrary`.
- The fields `Condition` and `Missing` of `GetMaking`.
- One exception in the gate of the determinism, for one method in one file.

## Scope (out)

- Each check that uses the numbers, with its French sentences: B5.6 and B5.7. Other materials: B7.1. Other pairs of surfaces: S7.5.

## Acceptance criteria

- [x] With no material, `GetMaking` says so, and no other value takes the place of a missing one.
- [x] A test calculates each low side again, and it refuses the planted errors of DAT-105.
- [x] A filling of 15 % has no value, and one of 25 % has the low stiffness 893 MPa (DAT-111).
- [x] The limit of the strain takes its strength and its stiffness from one test.
- [x] Another agent compares each number with the design sheets, and each planted fault fails a test.

## Outcome

The agent can copy the sheet of the PLA into a project, and it sees which values are for each body. v0.673.

## Method

The numbers come from the design sheets only, and no web page was read. No case changed.

Weakest: the low side 893 MPa comes from five bars of one printer, and the friction from the summary of one study.

Self-review: another agent read the diff and compared each number with its line in the plan. It found 5 medium and 7 low findings, with no critical or
high one. The medium ones: a sheet with no value for a filling looked complete, a comment permitted a value outside its condition, the limit of a filling
that is not known was not written, two means had the state `published`, and the tests did not read the unit, the typical number and the state. Each one
is corrected. The key `bounce` stays with no value, because the list of B2.0 has it. Twenty-four planted faults of twenty-four make a test fail. The
first run of the faults reported each one as missed: the script read only one of the two outputs of the test program. No second look, because no finding was critical or high.

## Progress

- 2026-12-25: opened on the branch `b5-4-pla`, from main at v0.669. The sheets, the library, the query, the gate and the tests.
- 2026-12-25: the findings of the review are corrected, and the faults are planted. The ledger and the pages of the owner. Done at v0.673.
