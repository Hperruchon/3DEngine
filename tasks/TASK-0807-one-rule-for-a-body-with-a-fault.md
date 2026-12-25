---
id: 0807
title: A step, a check and an export have one rule for a body with a fault
status: Active
phase: P0.501
opened: 2026-12-25
depends-on: [0806]
governed-by: [0004, 0006, 0015, 0016, 0018, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0048, 0060, 0153, 0179, 0188, 0190, 0191, 0193, 0194, 0197, 0204, 0226, 0227, 0228, 0231, 0232, 0235, 0250, 0252, 0253, 0254, 0255, 0256, 0262, 0264, 0275, 0276, 0277, 0279, 0281, 0286, 0287, 0288, 0290, 0296, 0297, 0299, 0401, 0604]
writes:
  create:
    - tasks/TASK-0807-one-rule-for-a-body-with-a-fault.md
    - Design.Core/Queries/UnreadBodies.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/adr/0401-one-rule-for-a-body-with-a-fault.md
  modify:
    - tasks/TASK-0807-one-rule-for-a-body-with-a-fault.md
    - Design.Core/CommandBus.cs
    - Design.Core/HistoryKinds/StepFollow.cs
    - Design.Core/Export/StlExport.cs
    - Design.Core/Queries/CheckScrewsQuery.cs
    - Design.Core/Queries/CheckScrewsQueryHandler.cs
    - Design.Core/Queries/CheckToolAccessQuery.cs
    - Design.Core/Queries/CheckToolAccessQueryHandler.cs
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Tests/Queries/PlantedFaults/KnownFalsePassTests.cs
    - Design.Tests/Queries/WallAndGapLimitsTests.cs
    - docs/adr/0037-rebuild-of-an-extrude.md
    - docs/adr/0048-stl-export.md
    - docs/adr/0197-the-role-of-a-body-and-the-print-export.md
    - docs/adr/0252-the-limits-of-the-print-measures.md
    - docs/adr/0253-the-rule-of-a-gap-in-the-pair-check.md
    - docs/adr/0256-the-check-of-a-screw.md
    - docs/adr/0264-the-access-of-a-tool.md
    - docs/adr/README.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/**/Cases/**
    - testdata/**
---

# TASK-0807 — A step, a check and an export have one rule for a body with a fault

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The codebase review of 2026-12-25 found three high faults in the engine (E277, E278, E279). Each one can give a false "good" today, so this repair goes
before the other rows of the lane.

## Goal

A body whose last rebuild failed never looks correct. No check says "pass" when it did not look, and no export writes an old shape.

## Scope (in)

- E277: a step keeps the fault of the body that it consumes.
- E278: a search of walls that stopped is "undecided".
- E279: the check of a screw and the check of its tool name each body that they cannot read.
- E280: no STL file takes a body with a fault.
- E282, E283 and E286 in `CheckWallsAndGaps`: a length on its limit, an excluded body, and nothing to check.

## Scope (out)

- E282 in `CheckInterference` and E283 in `CheckFits`: the open row B1.4 changes these files.
- E281 and E284: each one waits for a task that changes its file.
- A true check of a screw against an STL model: the row B1.5.

## Acceptance criteria

- [x] Each new rule has a test, and each test fails with the old code.
- [x] Each query whose name starts with "Check" has a line in the test of the body with a fault.
- [x] Each old project opens with the same design.
- [ ] Another agent reviewed the change.

## Progress

- 2026-12-25: the rules, the tests and ADR-0401 are written.
