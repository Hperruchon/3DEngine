---
id: 1642
title: Two free parts that touch
status: Done
phase: S7.8
opened: 2026-12-26
depends-on: [1638]
governed-by: [0004, 0275, 0289, 0290, 0291, 0292, 0402, 0605, 0801, 0809]
writes:
  create:
    - tasks/TASK-1642-part-on-part.md
  modify:
    - Design.Mechanics/Ground/ContactSolver.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Mechanics/Ground/SolidShape.cs
    - Design.Mechanics/Ground/SolidStep.cs
    - Design.Mechanics/Ground/SolidTouch.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/Ground/SolidScenes.cs
    - Design.Tests/Mechanics/Ground/SolidStepJudgeTests.cs
    - Design.Tests/Mechanics/Ground/SolidStepTests.cs
    - Design.Tests/Mechanics/RealShapeTests.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/long-cases/LongCases.csproj
    - eng/long-cases/Program.cs
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

## Context
The row S7.7 moves a part on the real faces of another part. The prototype lost 2 of 150 thrown cubes, and one of its corrections was 0.74 mm.

## Goal
Two free parts that touch give a right number, or no number. When the shape is the reason, the names of the two parts are there.

## Scope (in)
- The cases GND-22 (K22), GND-41 (K41) and the free plate of GND-51 (K51).
- Random pairs of real parts against the exact solids. An edge on an edge has its own tests.
- GND-37 and GND-39 below one second for each test.

## Scope (out)
- Shocks (S7.9). The words on the screen (S7.12).

## Acceptance criteria
- [x] The cases pass. The long parts are in `eng/long-cases`.
- [x] No pair with a number has a part more than 1e-5 m in the other part.
- [x] A pair with no number gives the names of the two parts when the shape is the reason.
- [x] Another agent reviewed the range, two times.

## Progress
- 2026-12-26: the code exists. 1,000 of 1,000 starts of GND-22 stop. Of the 150 throws of GND-41, 114 rest and 36 go over the side. The largest correction is
  7.4e-6 m and the largest gain is 2.7e-6 J. In 26,000 random pairs and piles, the largest depth at the end of a step is 9.6e-6 m.
- 2026-12-26: some piles did 400 looks of 1e-16 s each and took minutes. Four looks in a row that take no time now stop the run with their reason.
- 2026-12-26: five planted faults. Four are caught: no shorter look, no look at parts inside, an edge that never touches an edge, and no check on the way of a
  piece. The fifth one removes the own check of the edges of two flat faces. It changes no number in 6,000 pairs: that check only asks for one more full look.
- 2026-12-26: the reviewer found one critical fault. Two equal cubes that start in each other, with their edges in one line, went through each other and kept a
  number. The look at an overlap now also looks a little more inside each part. It found one high fault: an edge that comes 2e-10 m from the end of another edge
  went in by 0.12 mm. Each look now asks for an overlap, not only the first and the last one. A test fails without each correction. In the program of the
  reviewer, 3,875 of 3,875 pairs that start in each other have no number, and of 10,850 other runs, no number has a depth above 8.9e-6 m. The two smaller findings
  are corrected in the sheet and in the list for the owner.
- 2026-12-26: the second look found one critical and one high fault in the same look at an overlap. Two equal parts at one place kept a number when a rounding put
  each edge outside the box of the other part. Two equal parts with edges sharper than about 70 degrees kept a number too. The look now has a small reach, and it
  goes to the right depth below the two faces of an edge. Three tests failed before the correction. With new random numbers, no number remains in 10,331 pairs that
  start in each other, and no depth is above 9.9e-6 m in 10,650 other runs. Foils thinner than 0.024 mm are a limit in the sheet.

## Outcome
Status: Done · the commit that closes this task · v0.758

## Method
Mechanical: the documents and the long cases.
Judgement:  a step that has no answer looks at a shorter time. It never takes a larger correction.
Weakest:    a depth below 1e-5 m between two looks is permitted. The random piles have three parts at most. No agent read the correction after the second look.
Self-review: the diff was read before the review.
