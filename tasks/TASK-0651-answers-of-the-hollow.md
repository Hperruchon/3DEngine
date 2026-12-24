---
id: 0651
title: The expected answers of milestone 4, hollow a part
status: Active
phase: B4.0
opened: 2026-12-25
depends-on: [0647]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-0651-answers-of-the-hollow.md
    - Engine.Tests/Hollow/Cases/hollow.json
    - Engine.Tests/Hollow/Cases/walls.json
    - Engine.Tests/Hollow/Cases/refusals.json
  modify:
    - tasks/TASK-0651-answers-of-the-hollow.md
    - Engine.Tests/Hollow/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
---

# TASK-0651 — The expected answers of milestone 4, hollow a part

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`docs/design/order.md`, row B4.0. The sheet is `docs/design/annex.md`, section 8. An agent writes the answers before another agent
writes the code of B4.1 to B4.4. That second agent cannot change them: the folder is in `forbid` of its task.

## Goal

Each number that the rows B4.1 to B4.4 must meet is in `Engine.Tests/Hollow/Cases/`, with its calculation.

## Scope

In: the volumes and the sizes of hollow bodies, the walls, the refusals, and the readings of the sheet that the answers use.

Out: the code, the tests that read the files, the words of the window.

## Acceptance criteria

- [x] Each answer has its formula and its numbers, and a person can do it again by hand.
- [x] A second agent calculated the first set of numbers again from the sheet and did not see them. It finds 32,992 mm³ and 1.586 mm.
- [x] Each place where the sheet is not clear has its reading in the files.

## Outcome

Text for the ledger:

The expected answers of milestone 4 are in `Engine.Tests/Hollow/Cases/`: 65 cases in three files. `hollow.json` has 19 hollow bodies
and 10 changes. `walls.json` has 6 answers on flat walls and 8 outside rounds after the hollow. `refusals.json` has 22 refusals.
Each case has its row, its calculation and one planted error. The bodies and the changes also have their place in space. A second agent
calculated the first set of numbers again from the sheet: it found 32,992 mm³ and 1.586 mm, and no number was different. The volumes
that came after the review have one calculation with its formula, as the owner decided. No test reads the files now: the rows B4.1
to B4.4 write these tests.

The value of 1.586 mm is for true circles. A body with 64 facets for each turn gives 1.584 mm. The files give the two values, and the
tolerance of a wall is 0.01 mm.

The sheet is not clear in some places. The files hold 15 readings, R1 to R15. These need the eyes of the owner:

1. A hollow with no open face is refused (R11).
2. A round along the edge of the open face is accepted when its radius is less than the wall. With a radius equal to the wall or larger, the
   hollow is refused, and the message says "take the edges of the open side out of the round" (R12). When the inside is kept, each
   round along this edge is refused.
3. A curved side cannot be the open face (R12). A body with a chamfer, with a hole or with a first hollow is refused (R13).
4. A sharp corner that points into the part stays sharp in the space (R2).
5. A wall that closes a narrow part and cuts the space in two is refused (R15).
6. A flat wall is at least as wide as it is thick (R6). So the rim of a box is not a wall of 32 mm.
7. The app makes the inside round when it puts the round before the hollow in the list of steps (R9).
8. The sheet says "thicker there" also when the radius is equal to the wall. The thickness is then exactly the wall (R4).
9. The sheet does not say if a round that breaks through the wall is refused or shown as a fault (case HOL-W13). It also does not say how
   thick a wall is where a round meets the rim (case HOL-W14).

## Method

The answers come from the sheet and from geometry. No program of the app ran. The first agent and the second agent used different
formulas. The second agent also measured the area of polygons and searched the distances point by point.
A script compared 45 numbers of the files with their formulas.

Self-review: another agent reviewed the cases, and each of its findings is corrected. It read the correction one time and found nothing to
change.

## Progress

- 2026-12-25: opened on the branch `b4-0-answers`.
- 2026-12-25: the answers are written and calculated two times. The session that opened the row reviews, writes the ledger and merges.
- 2026-12-25: a review found faults. The files now have the bounds of each body, the row and one planted error of each case, 11 new cases, and
  corrected answers for the round on the rim, the codes HOL-C05 and HOL-C06, the inside round and the facets of HOL-H16.
- 2026-12-25: merged with B2.0 and B3.0 in one branch. The names of the cases have the prefix `HOL-`. Done at v0.639.
