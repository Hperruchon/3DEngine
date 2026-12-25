---
id: 1211
title: The hollow command accepts a drawn contour and rounds
status: Done
phase: B4.2
opened: 2026-12-25
depends-on: [0668, 1210]
governed-by: [0004, 0007, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0060, 0072, 0083, 0089, 0112, 0114, 0143, 0153, 0155, 0158, 0166, 0179, 0180, 0181, 0188, 0191, 0193, 0195, 0197, 0198, 0200, 0201, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0247, 0252, 0254, 0255, 0259, 0262, 0263, 0265, 0275, 0286, 0288, 0289, 0290, 0291, 0298, 0301, 0304, 0401, 0602, 0604, 0605, 0606, 0607, 0608, 0800]
writes:
  create:
    - tasks/TASK-1211-a-hollow-contour-with-its-rounds.md
    - docs/adr/0608-a-hollow-contour-with-its-rounds.md
    - Design.Core/ShapeSteps/HollowContour.cs
    - Design.Core/ShapeSteps/HollowPart.cs
    - Design.Tests/Hollow/HollowContourTests.cs
  modify:
    - tasks/TASK-1211-a-hollow-contour-with-its-rounds.md
    - docs/adr/0608-a-hollow-contour-with-its-rounds.md
    - Design.Core/ShapeSteps/HollowContour.cs
    - Design.Core/ShapeSteps/HollowPart.cs
    - Design.Tests/Hollow/HollowContourTests.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/Commands/HollowBodyCommandHandler.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Queries/CutMass.cs
    - Design.Core/ShapeSteps/EdgeCut.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/HollowStep.cs
    - Design.Core/ShapeSteps/MoveStep.cs
    - Design.Core/ShapeSteps/RoundStep.cs
    - Design.Tests/Hollow/HollowBodyTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0607-a-hollow-box-and-a-hollow-cylinder.md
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
    - Design.Contracts/**
    - Design.Mechanics/**
    - testdata/**
---

# TASK-1211 — The hollow command accepts a drawn contour and rounds

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B4.2 of `docs/design/order.md`. `HollowBody` refused each body that is not a whole box or a whole cylinder.

## Goal

The command makes an extruded contour hollow, with its arcs, and a box or an extrude with its rounds. The inside radius is the outside radius less the wall.
The command says when a corner is sharp.

## Scope (in)

- The contour at the distance of the wall, the rounds on the two sides, the warning of a sharp corner, the true volume and the true curves.
- An impossible new size keeps the last good shape, and no check says "good".

## Scope (out)

- The window, and the change and the removal of a hollow: B4.4. A chamfer, a hole and a copy of an extrude.

## Acceptance criteria

- [x] The cases of row B4.2 in `hollow.json`, `refusals.json` and `walls.json` give their answers. No case changed.
- [x] A second calculation, with distances and no contour, judges random contours.
- [x] One planted fault for each rule makes a test fail.
- [x] Another agent reviews the diff and calculates two cases again.

## Progress

- 2026-12-25: opened on the branch `b4-2-contour`, from main at v0.690. The contour, the rounds, the tests and ADR-0608.
- 2026-12-25: the documents, on main at v0.692. The review comes next.
- 2026-12-25: the review calculated HOL-H15 and HOL-H16 again and found four low faults. All are corrected. Done.
- 2026-12-25: rebased on main at v0.694. This row is v0.695.

## Method

Self-review: I read the whole diff against the row, the cases and ADR-0608. No planted fault stayed in the code. The cases with a ball at each corner take
two to three seconds, because the rounds of row B3.3 alone take one second. Each other test takes less than one second.
