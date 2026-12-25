---
id: 1203
title: One place for each step that makes a shape
status: Done
phase: P0.288
opened: 2026-12-25
depends-on: [0657]
governed-by: [0004, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0035, 0037, 0039, 0051, 0052, 0054, 0055, 0058, 0059, 0060, 0076, 0083, 0089, 0112, 0143, 0180, 0181, 0185, 0188, 0190, 0191, 0193, 0198, 0203, 0227, 0228, 0235, 0236, 0237, 0245, 0246, 0247, 0262, 0263, 0265, 0279, 0286, 0289, 0290, 0291, 0297, 0298, 0602]
writes:
  create:
    - tasks/TASK-1203-one-place-for-each-step-that-makes-a-shape.md
    - docs/adr/0602-one-place-for-each-step-that-makes-a-shape.md
    - Design.Core/ShapeSteps/*.cs
    - Design.Tests/Features/ShapeStepTests.cs
  modify:
    - Design.Tests/Governance/ShapeStepGateTests.cs
    - tasks/TASK-1203-one-place-for-each-step-that-makes-a-shape.md
    - docs/adr/0602-one-place-for-each-step-that-makes-a-shape.md
    - Design.Core/ShapeSteps/*.cs
    - Design.Tests/Features/ShapeStepTests.cs
    - Design.Core/Commands/FitResults.cs
    - Design.Core/Commands/InstanceFollow.cs
    - Design.Core/Commands/JointFollow.cs
    - Design.Core/Commands/PrimitiveSize.cs
    - Design.Core/Commands/SetBoxSizeCommandHandler.cs
    - Design.Core/Commands/SetCylinderSizeCommandHandler.cs
    - Design.Core/Features/Dependants.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Features/KernelProjection.cs
    - Design.Core/Features/Regeneration.cs
    - Design.Core/HistoryKinds/StepFollow.cs
    - Design.Core/Queries/CutMass.cs
    - Design.Core/Queries/GetFeaturesQueryHandler.cs
    - Design.Core/Queries/MeasureCurve.cs
    - Design.Core/Queries/ProposeSheetDimensionsQueryHandler.cs
    - Design.Core/Sketch/DatumResolver.cs
    - Design.Core/Sketch/FeatureGraph.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0083-the-mesh-body-and-the-stl-import.md
    - docs/adr/0089-the-cone-the-sphere-and-the-torus-are-closed-meshes.md
    - docs/adr/0112-a-command-turns-a-body.md
    - docs/adr/0143-the-circles-of-a-view.md
    - docs/adr/0180-the-measure-queries-of-plane-faces.md
    - docs/adr/0181-the-union-and-the-intersection-of-two-bodies.md
    - docs/adr/0191-the-placement-of-a-body.md
    - docs/adr/0198-the-hole-command.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0262-an-instance-of-a-body.md
    - docs/adr/0263-a-pattern-of-a-body.md
    - docs/adr/0265-an-instance-becomes-independent.md
    - docs/adr/0286-a-frozen-body-reads-the-sketch-at-its-step.md
    - docs/adr/README.md
    - Design.Tests/Features/KernelWalkTests.cs
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/test-floor.txt
    - eng/quick-check/readers.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/Persistence/**
    - testdata/**
---

# TASK-1203 — One place for each step that makes a shape

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.288 of `docs/design/order.md`. Fifteen files of the engine asked for the type of a step, each with its own list of types. The chamfer (row B3.1)
adds a step, and a forgotten list gives a wrong rebuild, a wrong plane or a wrong volume.

## Goal

A new step that makes a shape needs its command, its handler, one class and one line in a list.

## Scope (in)

- ADR-0602: the class of a step, the list of the steps and the gate.
- The walks of the engine ask the step for its answer.

## Scope (out)

- A new step, a new size and each change of an answer.
- The window, which reads the name of a kind in the answer of a query.

## Acceptance criteria

- [x] A test fails when a file outside the place asks for the type of a step.
- [x] A planted new step with one missing part does not compile, or fails a test that names the part.
- [x] Each old project gives the same drawing and the same hash.

## Outcome

Status: Done · v0.661. See the ledger entry v0.661.

## Method

Mechanical: each arm of the old lists of types is now the member of one class.
Judgement: the parts are abstract with no default answer, and the walks stay in their files (ADR-0602, items 1 and 4). The test is in `Features/` and
not a gate file, because it runs engine code and `eng/repo-gates` compiles only file gates. The first commit had it as `ShapeStepGateTests`, with a row in `docs/templates.md`; both are gone. The question for the kind of a mesh file stays (R-0500).
Weakest: `StepMove`, which keeps the exact map and the map in doubles apart. The determinism file and the old projects hold it.
The row names the finding B2 of the review of 2026-12-24. No file of the repository with this name was found, so the row alone was the authority.

Self-review: another agent compared each old arm with its new member and found no difference in an answer. It found 0 critical, 0 high, 4 medium and
5 low findings. The size line, the nullable cast, the new makers of bodies and the statements of the ADR are corrected, and the kind of a mesh file has
R-0500. Two low findings about cost stay in the ledger entry. No second look was necessary.

## Progress

- 2026-12-25: opened on the branch `p0288-shape-steps`, from main at v0.660. The sixteen steps are in their place, with the gate.
- 2026-12-25: the review of another agent is corrected, the six planted faults are caught, and the determinism file is equal to v0.660. Done at v0.661.
