---
id: 1684
title: CalculiX judges our strength of a solid part
status: Done
phase: S8.13
opened: 2026-12-26
depends-on: [1671]
governed-by: [0289, 0600, 0614, 0824]
writes:
  create:
    - tasks/TASK-1684-calculix-judges-our-strength.md
    - Design.Tests/Mechanics/OutsideSolidTests.cs
    - eng/calculix-judge/**
    - eng/judges/cases/solid/**
  modify:
    - tasks/TASK-1684-calculix-judges-our-strength.md
    - docs/**
    - eng/judges/cases/get-and-check.js
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Mechanics/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1684 — CalculiX judges our strength of a solid part

## Goal

A person runs CalculiX 2.24 on the PC. Its numbers are in the repository, and the tests compare. CalculiX does not run in a test.

## Scope

The parts of the cases 17, 20, 26, 27, 31, 32, 36 and 41, two fine grooves of 8 and 10 degrees, and one round inside corner. Left out: buckling (S8.12 has its own look), and layers.

## Acceptance

1. JUD-9 to JUD-12, and the cases 20, 26, 27, 32, 36 and 41: the judge holds our expected answers, with two elements.
2. The judge is sure: its last step and the difference of its two elements are inside the margin.
3. Our highest stress of the grooves and of the round corner holds the one of the judge, or says that it is not accurate.

## Progress

- 2026-12-26: 21 answers of the cases agree. No fault of S8.6 was found, and no code of the engine changed.
- 2026-12-26: on the three new parts our number is too small (12.8 against 14.9, 13.5 against 17.1, 1.470 against 1.481), and each one says "not accurate". With bricks of 10 mm the corner has 1.59 at most, which holds the judge, and it is still "not accurate".

## Outcome

Status: Done · the commit that closes this task · v0.824

## Method

Mechanical: 24 comparisons with committed numbers, three grids and two elements each.
Judgement: the grooves are smaller than a brick, because the last correction of S8.6 is for them.
Weakest: on the three new parts we give no accurate number, so they show only that we refuse. Our accurate numbers meet the judge through the case files.
Self-review: the program refuses a CalculiX that is not the one of the pin, a run with an error or no result (JUD-10, JUD-11), and a forbidden input (JUD-12).
