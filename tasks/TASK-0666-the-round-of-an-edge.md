---
id: 0666
title: A command makes a round on the edges of a body
status: Done
phase: B3.2
opened: 2026-12-25
depends-on: [0662]
governed-by: [0004, 0007, 0012, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0048, 0058, 0060, 0072, 0075, 0077, 0083, 0089, 0112, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0231, 0235, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0270, 0271, 0272, 0273, 0275, 0286, 0288, 0289, 0290, 0291, 0298, 0299, 0301, 0302, 0304, 0602, 0604, 0800]
writes:
  create:
    - tasks/TASK-0666-the-round-of-an-edge.md
    - docs/adr/0304-the-round-of-an-edge.md
    - Design.Core/Commands/EdgeCutHandler.cs
    - Design.Core/Commands/RoundEdgesCommand.cs
    - Design.Core/Commands/RoundEdgesCommandHandler.cs
    - Design.Core/ShapeSteps/CutSection.cs
    - Design.Core/ShapeSteps/EdgeCut.cs
    - Design.Core/ShapeSteps/EdgeStep.cs
    - Design.Core/ShapeSteps/RoundStep.cs
    - Design.Tests/Rounds/EdgeCases.cs
    - Design.Tests/Rounds/RoundTests.cs
  modify:
    - tasks/TASK-0662-the-chamfer-of-an-edge.md
    - tasks/TASK-0666-the-round-of-an-edge.md
    - docs/adr/0304-the-round-of-an-edge.md
    - Design.Core/Commands/ChamferEdgesCommandHandler.cs
    - Design.Core/Commands/EdgeCutHandler.cs
    - Design.Core/Commands/RoundEdgesCommand.cs
    - Design.Core/Commands/RoundEdgesCommandHandler.cs
    - Design.Core/Export/StepRings.cs
    - Design.Core/Fasteners/ScrewPlace.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CutMass.cs
    - Design.Core/Queries/GetFacesQueryHandler.cs
    - Design.Core/Queries/HiddenParts.cs
    - Design.Core/Queries/MeasureTarget.cs
    - Design.Core/ShapeSteps/ChamferStep.cs
    - Design.Core/ShapeSteps/CutSection.cs
    - Design.Core/ShapeSteps/EdgeCut.cs
    - Design.Core/ShapeSteps/EdgeStep.cs
    - Design.Core/ShapeSteps/FlatCut.cs
    - Design.Core/ShapeSteps/RoundStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Core/ShapeSteps/SquareEdge.cs
    - Design.Tests/Export/StepCylinderTests.cs
    - Design.Tests/Export/StepSampleFilesTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Rounds/ChamferTests.cs
    - Design.Tests/Rounds/EdgeCases.cs
    - Design.Tests/Rounds/RoundTests.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - docs/CURRENT-STATE.md
    - docs/adr/0180-the-measure-queries-of-plane-faces.md
    - docs/adr/0270-exact-cylinders-in-the-step-file.md
    - docs/adr/0271-arcs-of-a-sketch-in-the-step-file.md
    - docs/adr/0272-open-bands-in-the-step-file.md
    - docs/adr/0301-the-flat-chamfer-of-an-edge.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Rounds/Cases/**
    - Design.Contracts/**
    - Design.Mechanics/**
    - testdata/**
---

# TASK-0666 — A command makes a round on the edges of a body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B3.2 of `docs/design/order.md`. A box to print needs round edges, and no command makes one. B3.1 gave the name of an edge and the law of a cut
(ADR-0301), and the round uses them again.

## Goal

One command rounds straight square edges of a body with one radius, and refuses each other edge with its reason.

## Scope (in)

- `RoundEdges` with its record, its step and its texts in two languages, and ADR-0304.
- The cases of B3.2 in `round.json` and `refusals.json`, and RND-41, RND-52 and RND-54, which refuse a corner with an earlier round.
- A true cylinder in the STEP file, the true volume, and the checks that read a radius.

## Scope (out)

- Two or three rounds at one corner: B3.3. The window, `SetRound` and `RemoveFeature`: B3.4.

## Acceptance criteria

- [x] 3 mm on an edge of 30 mm removes 57.942 mm³ true, and 58.283 mm³ with facets.
- [x] The STEP file holds one true cylinder, on a turned body too.
- [x] A new size of the box, undo, redo, and a save with an open give the values of RND-13.
- [x] Each refusal of the cases gives its code, and the Document does not change.
- [x] No check gives a word "good" from the face of a round.
- [x] Each old project opens with the same design, and the determinism hash does not change.

## Outcome

`RoundEdges` rounds straight square edges, and each other edge is refused with its reason. The author of the project sees four choices in
`docs/fr/choix-faits-sans-toi.md`.

## Method

The cases were written before the code, and no case changed. Each part of the law and each reader of a radius had a planted fault, and each one makes a test fail. Two
passed first: one showed a line of code that nobody needed, and it is removed. The other one got its test.

Weakest: the STEP file where two cylinders meet. One of them stays planes there. The room around a cut is the second one: its proof is by cases and by random bodies.

Self-review: another agent read the diff and calculated RND-11 and RND-64 again by itself, with the same values. It found two high and three low findings. Its
second look found one critical, one medium and one low finding in the correction. The third look was by a new agent, because a restart of the PC stopped the first one. It found
one medium and two low findings: the room did not count the true circle of a groove in the end face or in a wall. It also opened 1,208 files with chamfers that the
code of v0.672 wrote, and each one gave the same body. Each finding is corrected or is in R-0110. The agent accepts ADR-0304 with this correction and its test.

## Progress

- 2026-12-25: opened on the branch `b3-2-round`, from main at v0.672. The command, its step, ADR-0304 and the cases.
- 2026-12-25: each planted fault makes a test fail. The random judge has its bodies near the edge, because the first form almost never met a hollow. The
  documents, and a picture of a box with four rounds.
- 2026-12-25: the review by another agent found two high and three low findings. The STEP export stopped at two cylinders that meet on a line, and good edges
  of a turned body were refused. Each one is corrected with its test.
- 2026-12-25: the second look found one critical and one medium finding in the correction. A stricter law of the chamfer stopped the open of a file since
  v0.672, so only the round counts the true circle of a hole. The distance is larger now where a circle meets a face at a small angle.
- 2026-12-25: a restart of the PC stopped the work. The working copy held a planted fault that nobody had restored, and a test showed it. It is restored.
- 2026-12-25: the third look found that a shallow groove in the end face or in a wall was not counted. It is corrected with its tests. The task is closed.
