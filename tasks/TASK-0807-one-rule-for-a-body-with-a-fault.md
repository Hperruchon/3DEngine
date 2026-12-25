---
id: 0807
title: A step, a check and an export have one rule for a body with a fault
status: Done
phase: P0.501
opened: 2026-12-25
depends-on: [0806]
governed-by: [0004, 0006, 0007, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0048, 0054, 0055, 0058, 0059, 0060, 0072, 0075, 0076, 0077, 0083, 0089, 0112, 0114, 0143, 0153, 0155, 0158, 0166, 0179, 0180, 0181, 0185, 0187, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0245, 0246, 0250, 0252, 0253, 0254, 0255, 0256, 0262, 0263, 0264, 0265, 0275, 0276, 0277, 0279, 0281, 0286, 0287, 0288, 0290, 0296, 0297, 0298, 0299, 0301, 0302, 0401, 0602, 0604, 0605, 0800]
writes:
  create:
    - tasks/TASK-0807-one-rule-for-a-body-with-a-fault.md
    - Design.Core/BodyFaults.cs
    - Design.Core/Queries/UnreadBodies.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/adr/0401-one-rule-for-a-body-with-a-fault.md
  modify:
    - tasks/TASK-0807-one-rule-for-a-body-with-a-fault.md
    - Client.App.Tests/BodyActionsTests.cs
    - Client.App/BodyActions.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/CommandBus.cs
    - Design.Core/Commands/ChamferEdgesCommandHandler.cs
    - Design.Core/Commands/HoleCommandHandler.cs
    - Design.Core/Commands/MakeIndependentCommandHandler.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Drawing/DimensionLines.cs
    - Design.Core/Features/KernelProjection.cs
    - Design.Core/Features/Regeneration.cs
    - Design.Core/HistoryKinds/StepFollow.cs
    - Design.Core/Export/StlExport.cs
    - Design.Core/Preview/PreviewShape.cs
    - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Design.Core/Queries/CheckScrewsQuery.cs
    - Design.Core/Queries/CheckScrewsQueryHandler.cs
    - Design.Core/Queries/CheckToolAccessQuery.cs
    - Design.Core/Queries/CheckToolAccessQueryHandler.cs
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Core/Queries/GetFacesQueryHandler.cs
    - Design.Core/Queries/MeasureTarget.cs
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
    - docs/design/registry.md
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

- E277: a body that a step makes from a body with a fault says so, with the new code `W-GEOM-OPERAND-FAULTED`. No command refuses it for this fault.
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
- [x] Each old project opens with the same steps and the same shapes, also the two that the review made.
- [x] Another agent reviewed the change.

## Progress

- 2026-12-25: the rules, the tests and ADR-0401 are written.
- 2026-12-25: `main` is in the branch.
- 2026-12-25: the review is done, and the task is done.
- 2026-12-25: the entry R-0300 is in its section of the register, and the ledger names a run that stopped early.
- 2026-12-25: the first review found two old projects that did not open (critical): the new body had the fault itself, and a joint, a function, a hole
  and `MakeIndependent` refuse a body with that fault. The new body now has a fault with its own code, which no command refuses.

## Outcome
Status: Done · the commit that closes this task · v0.674

## Method
Mechanical: a test goes over each query whose name starts with "Check", so a new one needs its line.
Judgement:  the new fault has its own code, so no command changes its answer. The first form broke two old projects, and only the review saw it.
Weakest:    a check judges the exact solid. It can say "pass" for a body whose triangles are old, and the window then shows "failed" for the same body.
Self-review: an agent that did not write the code read the change two times. It found 2 critical, 1 medium and 7 low findings. All are corrected, and
one observation is in the register (R-0300).
