---
id: 1730
title: A cage of points gives a smooth surface with a mesh at one fixed level
status: Done
phase: B9.2
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0292, 0614, 0824, 0872]
writes:
  create:
    - tasks/TASK-1730-smooth-surface.md
    - docs/adr/0872-the-limit-where-one-sharp-edge-ends.md
    - Design.Core/FreeForm/**
    - Design.Tests/FreeForm/FreeSkinTests.cs
  modify:
    - docs/**
    - tasks/TASK-1730-smooth-surface.md
    - Design.Tests/Making/MakingCase.cs
    - Design.Tests/Governance/unused-known-cases.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/FreeForm/Cases/**
---

# TASK-1730 — A cage of points gives a smooth surface with a mesh at one fixed level
## Goal
The first code of the free form: Catmull-Clark subdivision with creases, the limit places, and the level rule R1.
Out of scope: a command, a window, the exact zones and the normals for the drawing.
## Acceptance criteria
- [x] The cases C1 to C6 pass with the expected numbers of B9.0.
- [x] For 3 to 24 edges at a point, the estimate is not less than the distance to a finer mesh.
- [x] A set of faces that is not a closed cage is refused. So is a point more than 1e9 mm from the origin.
- [x] A cage with faces of 3 to 5 corners, mixed creases and one lone sharp edge has the places of a separate program.
## Method
- `Cage` refuses bad input. `CageNet` is one level. `FreeSkin.ByRuleR1` chooses the level and gives the mesh and its estimate.
- Each sum has a fixed order. The code uses only `+ - * /` and `sqrt`. A sum adds differences, so a flat side keeps its bits.
- The factors are the table of the sheet, without a change. The sheet counts only the edges at a point (ADR-0872).
- Measured on nine forms for each count, 3 to 64 edges: the distance to a finer mesh was at most 1.27 times the deviation.
- The sum of all later deviations can be above the table of the sheet on a very tall form (2.40 for 8 edges). The estimate is not a proof.
- Limits: a cage that points inward or crosses itself is not refused. `Error` never gives the word "good".
- Level 6 in place of 7 gives the volumes of C5 inside their tolerance, so the test stays below one second.
- Review by another agent: 1 medium and 3 low findings, all corrected. The medium one was the limit place where one sharp edge ends.
- No planted fault, because no result here can say "good".
Self-review: each file was read again. No saved form, no command and no gap changes. The corrections after the review had no second review.
## Outcome
Status: Done · the commit that closes this task · v0.870
