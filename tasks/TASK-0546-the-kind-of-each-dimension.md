---
id: 0546
title: The kind of each dimension - outside size, thickness, opening and spacing
status: Done
phase: R40
opened: 2026-12-12
depends-on: [0545]
governed-by: [0007, 0009, 0019, 0022, 0023, 0025, 0027, 0029, 0030, 0032, 0034, 0056, 0072, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0125, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234]
writes:
  create:
    - tasks/TASK-0546-the-kind-of-each-dimension.md
    - docs/adr/0234-the-kind-of-each-dimension.md
    - 3DEngine.Core/Measuring/Gaps.cs
    - 3DEngine.Tests/GapsTests.cs
    - 3DEngine.ImageTests/DimensionKindTests.cs
  modify:
    - tasks/TASK-0546-the-kind-of-each-dimension.md
    - docs/adr/0234-the-kind-of-each-dimension.md
    - docs/adr/0056-dimension-overlay.md
    - docs/adr/0125-each-dimension-says-what-it-measures.md
    - docs/adr/README.md
    - 3DEngine.Core/Measuring/Dimensions.cs
    - 3DEngine.Core/Measuring/Gaps.cs
    - 3DEngine.App/DimensionOverlay.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Overlay.cs
    - 3DEngine.Tests/DimensionsTests.cs
    - 3DEngine.Tests/GapsTests.cs
    - 3DEngine.ImageTests/DimensionKindTests.cs
    - 3DEngine.ImageTests/DimensionLabelsTests.cs
    - 3DEngine.ImageTests/DimensionOverlayTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0546 — The kind of each dimension - outside size, thickness, opening and spacing

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R40 of `docs/roadmap.md` (the review of the owner on the PC, item 8; ADR-0213; G12 item 4 A of 2026-12-06). On 2026-12-11 the
owner made R40 the third task of R38 with R40 (Q1 A of ADR-0232) and took the recommended option of its three questions.

## Goal

Each dimension of the window says what it measures, and the selected body shows its openings and its spacings.

## Scope (in)

1. The kind word of each label, and the thickness line of a selected board (ADR-0234 item 1).
2. The openings of the selected body (item 2).
3. The spacings of a selected board (item 3).
4. The rule for a turned body and for a hidden body (item 4).
5. ADR-0234, which amends ADR-0056 and ADR-0125.

## Scope (out)

- A tool that measures two tapped faces (Q1 B).
- The faces of `GetFaces` for a turned body.
- A kind in the Document (G12 item 4 A).

## Acceptance criteria

- [x] Each label gives its kind first and no axis letter; a plate of the whole has no word "Overall".
- [x] The line of the thin axis of a selected board says "Thickness".
- [x] A shelf of a bookcase shows an opening and a spacing to the shelf below and to the shelf above; a side shows the inside
      width.
- [x] A touching body, a body with no overlap, a hidden body and a turned body give no gap.
- [x] An injection for each rule makes a named test fail (18 of 18).
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 48966962832).

## Decisions

The owner took Q1 A, Q2 A and Q3 A on 2026-12-11 (ADR-0234, "Context"). The session chose the boxes in place of the faces, the
removal of the word "Overall", the tolerance of 1e-6, and the place of each line. The owner can change these choices.

## Method

Mechanical: the index of the ADRs, the history lines of the amended ADRs, the test floor, and the old labels in three test
            files.
Judgement:  the rule of a gap, the rule for a turned body, and the removal of the word "Overall".
Weakest:    no image test looks at the lines of the gaps in a picture of the window: the tests check the lines in pixels and
            the texts of the plates.
Self-review: I read the whole diff before the commit. The gaps read only the boxes that the window holds for each frame,
             so a frame does not wait. A body that touches gives no opening, so a side shows its inside width past the
             shelves. The longer plates of "Overall · Outside" went under the window of the live sketches in an existing
             test, which led to the removal of the word "Overall"; the owner can restore it.

## Progress

- 2026-12-12: opened. The owner took Q1 A, Q2 A and Q3 A on 2026-12-11.
- 2026-12-12: run 48966962832 of `5d301bb2` passed each of its 7 jobs in attempt 1. Done at v0.530.
