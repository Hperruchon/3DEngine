---
id: 0811
title: The word of a gap holds for the true round faces
status: Done
phase: P0.504
opened: 2026-12-25
depends-on: [0807]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0182, 0188, 0191, 0192, 0194, 0200, 0206, 0210, 0215, 0225, 0229, 0239, 0250, 0252, 0253, 0254, 0275, 0276, 0287, 0288, 0290, 0298, 0299, 0302, 0303, 0305, 0401, 0403]
writes:
  create:
    - tasks/TASK-0811-the-word-of-a-gap-beside-a-round-face.md
    - Design.Core/Queries/GapLimit.cs
    - Design.Core/Queries/RoundFaces.cs
    - Design.Core/Queries/CutRoundEdge.cs
    - Design.Tests/Queries/RoundGapLimitTests.cs
    - docs/adr/0403-the-word-of-a-gap-beside-a-round-face.md
  modify:
    - tasks/TASK-0811-the-word-of-a-gap-beside-a-round-face.md
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/CheckInterferenceQuery.cs
    - Design.Core/Queries/CheckInterferenceQueryHandler.cs
    - Design.Core/Queries/CheckWallsAndGapsQuery.cs
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Core/Queries/DrawnPieces.cs
    - Design.Core/Queries/RoundGap.cs
    - Design.Tests/Fits/NoFunctionTests.cs
    - Design.Tests/Queries/PlantedFaults/BadObjectsTests.cs
    - docs/adr/0253-the-rule-of-a-gap-in-the-pair-check.md
    - docs/adr/0299-the-check-of-a-gap-and-what-is-a-wall.md
    - docs/adr/0303-the-parts-with-no-function.md
    - docs/adr/0401-one-rule-for-a-body-with-a-fault.md
    - docs/adr/README.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/**/Cases/**
    - testdata/**
---

# TASK-0811 — The word of a gap holds for the true round faces

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The second codebase review of 2026-12-25 found a false "pass" (E290, high). Two checks compared the limit with the gap of the 64 flat faces that
draw a round part. For a shaft of radius 100 that touches a plate, the check read a gap of 0.12 mm.

## Goal

The word of a gap limit holds for the true shapes, and two checks give the same word for the same pair.

## Scope (in)

- E290: one function, `GapLimit`, compares the gap of a pair with its limit. `CheckInterference` and `CheckWallsAndGaps` call it.
- E282: a gap on its limit passes in `CheckInterference`, as in the walls.
- E292: a test holds that a wall of 0.01 mm or less does not pass. The row B1.5 corrected the code.
- E283: an excluded body has no gap check, and a function that names it does not count in `CheckFits`.

## Scope (out)

- The number of the gap: it stays the gap of the drawing.
- The round faces of an STL model, which has none that the app knows.
- The wall limit beside a round face.

## Acceptance criteria

- [x] Each case of the review that said "pass" for a false reason does not say it now.
- [x] A pair of flat faces keeps its word beside a large round face.
- [x] One test gives the same pairs to the two checks and demands the same word.
- [x] A second calculation of the true gap agrees with each word on random parts.
- [x] Another agent reviewed the change.

## Progress

- 2026-12-25: the shared function, the two checks, the tests and ADR-0403 are written.
- 2026-12-25: a reviewer found a false "pass" at the sharp edge of a cut shaft, a false "fail" in an open hole, a needless "undecided" far from a hole
  and a limit that no text named. `CutRoundEdge` and the texts correct them, with eight more tests.
- 2026-12-25: merged origin/main at v0.688. The lists of the choices and the test floor had a conflict. The task keeps the lines of both sides, and the
  floor is the sum.
- 2026-12-25: the quick check found that the second part of the two checks kept the Document (ADR-0276 item 4). `GapLimit.Curves` now reads all
  bodies in the first part.
- 2026-12-25: the comment of `GapLimit.Curves` names the test of this rule and not the ADR, whose list does not hold the file.
- 2026-12-25: a second review found a false "pass" where a round comes out of a flat face at a small angle, and a false "fail" at a thin wall that the
  true hole removes. The inner edge now has its distance, and the thin wall is "undecided". Eight more tests. Planted faults: the two
  rules of the inner edge together, the rule of its corner, and the two rules of the thin wall are caught. The rule of the edge alone is not caught: in each
  case that we tried, a flat end touches the edge, and the rule of the corner gives the same distance.
- 2026-12-25: merged origin/main at v0.691 with row B1.5. ADR-0401 now names its two amendments, `docs/limits.md` keeps the new lines of B1.5 and drops
  the old line of E290, and the test floor is 3203 and 38.
- 2026-12-25: a test with three cases for E292. The row B1.5 made the word "undecided".
- 2026-12-25: a last review compared about 6,900 random cases. It accepts ADR-0403, with a more exact text for the round that goes on over a lower face.
  It found a false "fail" at a corner that the true hole removes, and `CutRoundEdge.Thin` now counts this corner.
- 2026-12-25: the judge ran again with the last code. Its one false "pass" is the named one. The row is closed at v0.692.

## Outcome
Status: Done · the commit that closes this task · v0.692

## Method
Mechanical: a test gives each pair to the two checks and demands the same word.
Judgement:  the depth goes with the face that is near and not with the whole body, so a good flat pair keeps its "pass".
Weakest:    the word is "undecided" for a true gap that is within the depth of the limit, when neither the axis nor the centre decides.
Self-review: a judge with its own geometry compared the words of random round parts before the first commit, and the judge of the reviewer did it with the last code.
