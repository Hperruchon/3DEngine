---
id: 0819
title: Any closed solid cuts the bricks, and three grids give its error
status: Done
phase: S8.5
opened: 2026-12-26
depends-on: [0818]
governed-by: [0007, 0019, 0025, 0029, 0072, 0275, 0288, 0289, 0290, 0291, 0292, 0402, 0404, 0405, 0406, 0614, 0800, 0801]
writes:
  create:
    - tasks/TASK-0819-general-solids.md
    - docs/adr/0406-any-closed-solid-in-bricks.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
  modify:
    - tasks/TASK-0819-general-solids.md
    - docs/adr/0404-the-error-of-three-grids.md
    - docs/adr/0405-a-brick-that-a-solid-cuts.md
    - docs/adr/0406-any-closed-solid-in-bricks.md
    - docs/adr/README.md
    - docs/design/sheets/resistance.md
    - docs/design/lane/packages-s.js
    - docs/design/order.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - Client.App/Texts/SolidTexts.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Client.App.Tests/SolidTextsTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - eng/long-cases/**
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0819 — Any closed solid cuts the bricks, and three grids give its error

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S8.5 of `docs/design/order.md`, sections B3, B6 and B7 of `docs/design/sheets/resistance.md`. The answers are the files `SOL-29` and `SOL-30` of row S8.0.

## Goal

`Design.Mechanics/Solid/` calculates each closed solid with flat faces, with any turn in the grid. The calculation chooses its first grid, and three grids give the error of a cut solid. A thin detail that the bricks do not see gives a reason and no number.

## Scope

In: the solid as triangles, the cut of its bricks, the error of three grids, the choice of the first grid, the thin details, and a limit for the size of the calculation.

Out: the highest stress (S8.6), the forecast and the cancel (S8.9), the first program that uses the code (S8.10).

## Acceptance criteria

- [x] 50 turned solids have their volume and their first moments to 1e-10.
- [x] The case 29 with the turn in three directions and the case 30 pass. The case 30 holds for the growth and for the mean stress of the inside face, and not for the stress at one point (S8.6). The cases of row S8.4 pass on the new solid.
- [x] A judge on random solids counts the errors of three grids that are too small.
- [x] The fin and the neck of ADR-0405 have the right movement or no number. The count of false refusals is known.
- [x] A calculation that is too large has a reason and does not start.
- [x] The stress at one point of a cut solid has a reason, and no result gives it as good.
- [x] Planted faults each make a test fail.

## Progress

- 2026-12-26: opened.
- 2026-12-26: any closed surface of triangles cuts the bricks, and SOL-29 and SOL-30 hold. The three grids of a cut solid stay to do.
- 2026-12-26: The calculation chooses its three grids for any closed solid, sees thin walls and necks, and has a limit of memory. Judge: no true step above the error.
- 2026-12-26: the judge of 200 random solids ended: 129 have an error, and no step to the next grid is above it. The reason for two pieces that touch at a face is clear.
- 2026-12-26: ADR-0406 and the pages of the limits are written. The review stays to come.
- 2026-12-26: the stress at one point of a cut solid has the reason `StressAtOnePoint`, the row S8.6 names it, and the tests are smaller. Planted faults so far: 4, each caught.
- 2026-12-26: a second agent reviewed a1ef7b02 and c596c640. Its high finding is corrected: rounded corners of an imported part make one flat side again (ADR-0406, item 7). Also M1, L1, L2, L3. The fifth planted fault, no join, makes the tube test fail.
- 2026-12-26: the list of the code that waits for row S8.10 has FlatSides. The reviewer has a second look at the high finding.
- 2026-12-26: merged main at v0.746: one conflict in the list of the choices, both sides stay. The row closes at v0.747. 40 new tests.
- 2026-12-26: the second look accepted the correction of the first high finding, and found two more: a cut with no end (older) and an exception on a triangle with no plane (new). Both are corrected, with their tests. A brick with more than 300 cuts, one in the other, has the reason `TooManyFaces`. 1092 bars with a cut corner: no crash, 15 with a reason.
- 2026-12-26: merged main at v0.748: conflicts in the list of the choices, the page of the stage and the test floor. Both sides stay. The row closes at v0.749. 44 new tests.
- 2026-12-26: the row is closed. No program uses the code before S8.10, and the stress at one point waits for S8.6.

## Outcome

Status: Done · the commit that closes this task · v0.749

## Method

Self-review: done on the whole diff. Another agent looked two times and found three high faults, one medium and five low. The three high faults are corrected, each with a test that failed
before. The limit of 300 cuts in one brick came after its second look: this task found it by its own check. Five planted faults, each caught.
