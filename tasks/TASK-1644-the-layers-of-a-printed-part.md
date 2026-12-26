---
id: 1644
title: CheckMaking counts the layers of a printed part
status: Done
phase: B7.3
opened: 2026-12-26
depends-on: [1639]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0239, 0240, 0242, 0247, 0259, 0275, 0288, 0289, 0291, 0403, 0604, 0613, 0615, 0814, 0816]
writes:
  create:
    - Design.Core/Queries/MadeCatches.cs
    - Design.Core/Queries/PlateFaces.cs
    - Design.Core/Queries/PrintedHeights.cs
    - Design.Making/LayerHeight.cs
    - Design.Making/LayeredGap.cs
    - Design.Making/StartFace.cs
    - Design.Tests/Making/LayersTests.cs
    - docs/adr/0816-the-layers-of-a-printed-part.md
    - tasks/TASK-1644-the-layers-of-a-printed-part.md
  modify:
    - Design.Core/Drawing/ViewEdges.cs
    - Design.Core/Queries/CatchAnswer.cs
    - Design.Core/Queries/CatchReading.cs
    - Design.Core/Queries/CheckCatchQuery.cs
    - Design.Core/Queries/CheckCatchQueryHandler.cs
    - Design.Core/Queries/CheckMakingQuery.cs
    - Design.Core/Queries/CheckMakingQueryHandler.cs
    - Design.Core/Queries/MadePart.cs
    - Design.Core/Queries/PartChecks.cs
    - Design.Core/Queries/RoundFaces.cs
    - Design.Core/ShapeSteps/BallCorner.cs
    - Design.Core/ShapeSteps/ExtrudeStep.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/LidArms.cs
    - Design.Core/ShapeSteps/SquareEdge.cs
    - Design.Making/SurfaceInAir.cs
    - Design.Tests/Lids/CheckCatchTests.cs
    - Design.Tests/Making/CheckMakingTests.cs
    - Design.Tests/Making/PlateAndWallTests.cs
    - Design.Tests/Making/SurfacesInAirTests.cs
    - Design.Tests/Objects/ObjectFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0613-the-gap-between-made-parts.md
    - docs/adr/0615-the-plate-and-the-wall-of-each-part.md
    - docs/adr/0814-the-question-of-the-catch-and-its-check.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Making/Cases/**
    - testdata/**
---

# TASK-1644 — CheckMaking counts the layers of a printed part

## Context

The row B7.3 of `docs/design/order.md`. A gap in height of a print has no word, and nobody says which face lies on the plate. ADR-0816 gives the decision.

## Goal

A person reads if the gap in height, the lip and the catch of box 1 work with the layers of the printer, and on which face the part lies.

## Scope (in)

- The printed heights, the face on the plate, the line of the lip in the air and the line of the catch in `CheckMaking`. The same height of the arm in `CheckCatch`.

## Scope (out)

- The window: B7.7. The drop of the first layer from a printed test piece: B8.4. Layers of different thicknesses, and a tilted gap: the sheet has no rule.

## Acceptance criteria

- [x] The numbers and the words of M7-8, M7-9, M7-23, M7-25, M7-28, DAT-116 and the box of M7-20.
- [x] The face on the plate is the best of all sides on random parts.
- [x] An unknown thickness, a guess, an unknown drop or a round face under the plate never gives "good".
- [x] Another agent accepts ADR-0816.

## Progress

- 2026-12-26 — The calculation, the queries, the tests and the documents are written.
- 2026-12-26 — The three findings of the reviewer are corrected.

## Outcome

Status: Done · the commit that closes this task · v0.762

## Method

- Mechanical: the fields of the answer and the documents.
- Judgement: which face is sure, and which value is missing, in ADR-0816 items 3 and 4.
- Weakest: a round face near the plate. The app says "not verified" there, and this can take a word away from a good part.

Self-review: five planted faults. The tests found four. The fifth, a round face under the plate that stops nothing, passed first. The new test then found a real fault: a round face
that is hidden behind its facets gave "good". It is corrected.
The reviewer found a second one: a round face with no facet left on the body (high). It also found a "good" catch with no known layer (medium), and thicknesses
that were "good" while the material was missing (low). The three are corrected, each with its test.
The second look found that the first correction was not complete: a tilted bar whose low end is cut away still gave "good" (high). It is corrected, with its test.
The first quick check failed on one gate: `ViewEdges.cs` cites ADR-0816, and the `affects` field did not name it. It does now.
No agent read this last correction, because a row has two looks at most.
