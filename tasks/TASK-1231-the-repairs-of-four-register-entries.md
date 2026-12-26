---
id: 1231
title: Repair four entries of the register
status: Active
phase: P0.512
opened: 2026-12-26
depends-on: [1227]
governed-by: [0004, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0035, 0037, 0039, 0049, 0054, 0055, 0059, 0060, 0076, 0083, 0089, 0112, 0142, 0143, 0144, 0145, 0147, 0164, 0165, 0169, 0181, 0188, 0190, 0191, 0198, 0245, 0246, 0256, 0262, 0263, 0264, 0265, 0275, 0286, 0288, 0289, 0291, 0305, 0401, 0602, 0606, 0609, 0616]
writes:
  create:
    - tasks/TASK-1231-the-repairs-of-four-register-entries.md
  modify:
    - Design.Core/Commands/AddInstanceCommandHandler.cs
    - Design.Core/Commands/AddPatternCommandHandler.cs
    - Design.Core/Commands/FaceReaders.cs
    - Design.Core/Commands/PrimitiveSize.cs
    - Design.Core/Commands/SetExtrudeDistanceCommandHandler.cs
    - Design.Core/Drawing/ViewEdges.cs
    - Design.Core/Features/Regeneration.cs
    - Design.Core/Queries/AxisCylinder.cs
    - Design.Core/Queries/CheckScrewsQueryHandler.cs
    - Design.Core/Sketch/SketchRebuild.cs
    - Design.Core/Sketch/SketchResults.cs
    - Design.Tests/Commands/MakeIndependentTests.cs
    - Design.Tests/Drawing/ViewCurvesTests.cs
    - Design.Tests/Drawing/ViewEllipsesTests.cs
    - Design.Tests/Drawing/ViewPlaceTests.cs
    - Design.Tests/Queries/CheckScrewsTests.cs
    - Design.Tests/Repeat/SetRepeatTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0256-the-check-of-a-screw.md
    - docs/adr/0305-no-good-word-without-a-proof.md
    - docs/adr/0606-the-ribs-of-a-row-on-a-flat-face.md
    - docs/design/lane/done.json
    - docs/diagnostics.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Client.App/Window/**
    - Design.Tests/Repeat/Cases/**
    - docs/design/order.md
---

## Context

The register holds 15 open entries, and its limit is 15. Four entries have a repair in the engine. Each one hides a fault from the person or from the agent.

## Goal

The entries R-0111, R-0115, R-0116 and R-0300 close, each with its test.

## Scope (in)

- R-0115: a change of a step is refused when a later step then loses a face that a joint, a screw, a fit or a requirement names.
- R-0111: `CheckScrews` reads the cone of a countersunk head.
- R-0116: a view keeps one curve for each body and each face name.
- R-0300 and the finding E281: a copy of a copy keeps its solid, and it is possible after a hole on the source.

## Scope (out)

- R-0500.
- The height that a countersunk head takes in a countersink that is too wide.

## Acceptance criteria

- [x] One place, `Regeneration`, names what reads a face that a later step loses. No command has its own check of a later step.
- [x] An open of an old project refuses nothing.
- [x] The planted fault 4-C of `docs/design/objects.md` has the word "fail". Each doubt gives "undecided".
- [x] The top view of a plate and its copy has two circles.
- [x] A copy of a copy has its exact solid when the copy between them leaves or becomes independent.

## Method

- The cone against a flat piece has a test with a second way: the least room of many points of the piece.
- R-0300 needed no new code. The change of B6.6 (`SharedShapeStep`) already walks to the first source, and a test now holds it.

Self-review: the diff was read before the review. A method of `SketchRebuild` that made the same call two times left.

## Progress

- 2026-12-26 · The four repairs, their tests, the lines of the decisions and the register.
- 2026-12-26 · The corrections of the review: the way below the tip, a wall on one side of the head, and a large round bar beside it.

## Outcome

Status: Active
