---
id: 0660
title: The app says if the gap of a function is good between flat faces, and what is a wall
status: Active
phase: B1.2
opened: 2026-12-25
depends-on: [0658, 0659]
governed-by: [0004]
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
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - docs/adr/0287-units-of-outputs-and-results.md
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

- [ ] The ten lids agree to 0.01 mm, and each case of this row gives its word.
- [ ] Each planted error of the cases fails a test.
- [ ] The good lid, the good box and a pin of 3 mm have a complete answer.

## Progress

- 2026-12-25: opened on the branch `b1-2-check`, from main at v0.658. The new name, the rule of a wall, and the contacts in the limit of the gap.
