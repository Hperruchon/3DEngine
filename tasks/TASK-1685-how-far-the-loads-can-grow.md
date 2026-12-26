---
id: 1685
title: How far the loads can grow before a part goes out to the side
status: Done
phase: S8.12
opened: 2026-12-26
depends-on: [1671]
governed-by: [0404, 0406, 0614, 0824, 0835, 0844]
writes:
  create:
    - tasks/TASK-1685-how-far-the-loads-can-grow.md
    - docs/adr/0844-how-far-the-loads-can-grow.md
    - Design.Mechanics/Solid/Buckling.cs
    - Design.Tests/Mechanics/Solids/BucklingTests.cs
  modify:
    - tasks/TASK-1685-how-far-the-loads-can-grow.md
    - docs/**
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/BucklingTests.cs
    - Client.App/Texts/**
    - Design.Tests/Governance/unused-known-cases.txt
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1685 — How far the loads can grow before a part goes out to the side

## Goal

A held part with pressed thin walls gets the number of times that its loads can grow (level 8 of `resistance`). Before this row it was "pas vérifié".

## Scope

A held part in one direction of its loads, with small movements. Left out: a free part, and each command and text of the app (S8.10).

## Acceptance

1. Case 22 at 2 %: the column held at one end, and the one with two hinges.
2. A pressed thin wall has a number, and CalculiX agrees at 2 %.
3. A grid that is too coarse for the waves of a wall, a large movement or an unknown hold never gives a number that is too large.

## Progress

- 2026-12-26: `BucklingStudy` in `Design.Mechanics/Solid/Buckling.cs` is written, with ADR-0844.
- 2026-12-26: the review found no false "good". It found a number that was too large (a ring under a pressure: 3.91, and the true number is 3.05), two parts that lost their number, and an aslant wall that was not measured. All four are corrected: the ring has 2.94. The ring takes 40 s, so it is not in the tests; the factor 3 / 4 is.

## Outcome

Status: Done · the commit that closes this task · v0.825

## Method

Mechanical: case 22, CalculiX on four parts, two planted faults (the bound of the bricks and of the movement away; a search that stops early).
Judgement: the 3 / 4 for a push that turns, the half for a real form, the wave of four bricks and the quarter of a wall.
Weakest: a very thin round wall, with a radius above 170 times its thickness.
Self-review: the search can miss the first way out, so a second factorization at 0.999 of the answer proves it. With a search of 3 steps the test shows that this proof stops the wrong number.
