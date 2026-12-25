---
id: 0660
title: The app says if the gap of a function is good between flat faces, and what is a wall
status: Done
phase: B1.2
opened: 2026-12-25
depends-on: [0658, 0659]
governed-by: [0004, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0037, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0182, 0188, 0191, 0192, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0206, 0210, 0211, 0215, 0220, 0223, 0225, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0253, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0287, 0288, 0289, 0290, 0291, 0292, 0295, 0298, 0299]
writes:
  create:
    - tasks/TASK-0660-the-gaps-between-flat-faces.md
    - docs/adr/0299-the-check-of-a-gap-and-what-is-a-wall.md
    - Design.Core/Queries/CheckFitsQuery.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/FlatGap.cs
    - Design.Core/Queries/NearestPlaces.cs
    - Design.Core/Queries/CheckWallsAndGapsQuery.cs
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Tests/Fits/CheckFitsTests.cs
    - Design.Tests/Fits/WallCaseTests.cs
    - Design.Tests/Queries/CheckWallsAndGapsTests.cs
    - Design.Tests/Queries/WallAndGapLimitsTests.cs
  modify:
    - tasks/TASK-0660-the-gaps-between-flat-faces.md
    - Design.Core/Queries/CheckPrintMeasuresQuery.cs
    - Design.Core/Queries/CheckPrintMeasuresQueryHandler.cs
    - Design.Core/Queries/CheckInterferenceQueryHandler.cs
    - Design.Core/Queries/NearestPoints.cs
    - Design.Core/Commands/FitResults.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Values/Verdict.cs
    - Design.Tests/Fits/FitCommandTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Queries/CheckPrintMeasuresTests.cs
    - Design.Tests/Queries/CheckPrintLimitsTests.cs
    - Design.Tests/Queries/PlantedFaults/CalculationLimitTests.cs
    - Design.Tests/Queries/PlantedFaults/KnownFalsePassTests.cs
    - Design.Tests/Queries/PlantedFaults/KnownFalseRefusalTests.cs
    - Design.Tests/Queries/PlantedFaults/PlantedObjects.cs
    - Design.Tests/Queries/SplitQueryTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0250-the-print-measures-of-the-geometry.md
    - docs/adr/0252-the-limits-of-the-print-measures.md
    - docs/adr/0253-the-rule-of-a-gap-in-the-pair-check.md
    - docs/adr/0254-assumptions-and-intended-contacts.md
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - docs/adr/0287-units-of-outputs-and-results.md
    - docs/adr/0298-the-function-of-a-gap.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/objects.md
    - docs/design/registry.md
    - docs/design/sheets/forme-libre.md
    - docs/design/sheets/nervures-fabrication.md
    - docs/design/sheets/plus-de-formes.md
    - docs/design/sheets/resistance.md
    - docs/design/sheets/step-couleur-liaisons.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Fits/Cases/**
    - Design.Contracts/**
    - testdata/**
---

# TASK-0660 — The app says if the gap of a function is good between flat faces, and what is a wall

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.2 of `docs/design/order.md`. A project can hold the function of a gap, and no query says if the gap is good. The check of the walls
takes the crest of a bump for a thin wall, and its gap limit passes when two bodies touch.

## Goal

One query gives the gap and the word of each function between flat faces, and the check of the walls finds the real walls only.

## Scope (in)

- `CheckFits`, for flat faces, with two faces or four.
- The rule of 120 degrees and of the nearest place, and the contacts in the limit of the gap.
- The name `CheckWallsAndGaps` in place of `CheckPrintMeasures`.

## Scope (out)

- Round faces: B1.3. The distance of two bodies with no function: B1.4. The window: B1.6.

## Acceptance criteria

- [x] The ten lids agree to 0.01 mm, and each case of this row gives its word.
- [x] Each planted error of the cases fails a test.
- [x] The good lid, the good box and a pin of 3 mm have a complete answer.

## Outcome

`CheckFits` gives a line for each function, and "good" needs each test of ADR-0299 item 6. The check of the walls finds the walls of the cases, and the
good box, the good lid and the pin have a complete answer. The author of the project sees four choices in `docs/fr/choix-faits-sans-toi.md`.

## Method

The cases were written before the code, and no case changed. Fourteen planted faults of fourteen made a test fail, and each case refuses the answer of its
planted error.

Weakest: the rule of a wall below 120 degrees. It tests the nearest place and one place inside each edge there. The proof is by cases, and not for each shape.

Self-review: another agent read the diff and calculated four lids from the geometry; the numbers agree. It found 2 critical, 2 high, 2 medium and 1 low
findings. A second look at the correction found one more critical finding, a wall lost behind an upright end at an angle, and one low one. Each one is
corrected with a test. It accepts ADR-0299 on the condition of its last correction, which is made: its tests pass at 30, 60 and -60 degrees, and the good lid, box
and pin stay complete. No third look, as it said.

## Progress

- 2026-12-25: opened on the branch `b1-2-check`, from main at v0.658. The new name, the rule of a wall, and the contacts in the limit of the gap.
- 2026-12-25: `CheckFits`, ADR-0299 and the cases of this row.
- 2026-12-25: the review found two ways to a false good word and a lost wall. They are corrected, each with a test.
- 2026-12-25: the second look is corrected. The ledger, the roadmap and the pages of the owner. Done at v0.663.
