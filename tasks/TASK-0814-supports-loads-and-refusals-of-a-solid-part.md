---
id: 0814
title: A person says where a solid part is held and pushed, and a bad question gets its reason
status: Active
phase: S8.2
opened: 2026-12-25
depends-on: [0813]
governed-by: [0007, 0019, 0025, 0029, 0072, 0275, 0288, 0289, 0290, 0291, 0292, 0614, 0800, 0801]
writes:
  create:
    - tasks/TASK-0814-supports-loads-and-refusals-of-a-solid-part.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - Client.App/Texts/SolidTexts.cs
    - Client.App.Tests/SolidTextsTests.cs
  modify:
    - tasks/TASK-0814-supports-loads-and-refusals-of-a-solid-part.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - Client.App/Texts/SolidTexts.cs
    - Client.App.Tests/SolidTextsTests.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0814 — A person says where a solid part is held and pushed, and a bad question gets its reason

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S8.2 of `docs/design/order.md`, package S51 of `docs/design/sheets/resistance.md`, section B4. The answers are the files `SOL-33` and `SOL-34` of
row S8.0.

## Goal

`Design.Mechanics/Solid/Loads.cs` takes the supports and the loads on faces of a part. It gives the movement of the part and the force of each support, or one
reason and no number.

## Scope

In: the supports "fixe" (also for "collé au sol"), "posé" and "axe" as springs of 10000 E/h for each area. A force and a moment that are spread on a face,
and a list of pressures. The sums of forces and moments. The refusal of a force on one point, and no stress beside a face that is held in the three
directions. One text for each reason, in French and in English.

Out: the cosine pressure of a pin and a real round hole (S8.4, the grid has flat faces only), three grids (S8.3), the reading of a stress (S8.6), the
instants of a motion and a part with no support (S8.8), the card (S8.11).

## Acceptance criteria

- [ ] The case 34 passes, with its text. In the case 33, the edge of a held face and a force on one point give no number.
- [ ] The sums of the forces and the moments of the supports and of the typed loads agree within 1e-6.
- [ ] "Posé" pushes only. On three points, its forces are the ones of the balance. When no place holds the part, there is a reason.
- [ ] Planted faults each make a test fail.

## Progress

- 2026-12-25: opened.
- 2026-12-25: the supports are springs now, also in the tests of row S8.1, and its hash is new. The supports that only push have a search with 20 steps at most.
- 2026-12-25: a line search in the search of the points that push missed 7 of 400 random questions, and full steps answered all of them. The line search left.
- 2026-12-25: the branch `s8-2-supports` has a commit with no progress line, and the write-set check refuses it. This branch starts before it.
- 2026-12-25: another agent reviewed the code. Three high findings: an axis pulled, a rounded edge passed as an axis with a false number, and separate points passed as a
  face. Two medium ones and one low one: 20 steps were not enough for a bar that peels from a table, no zone beside a pad, and a reason that nothing gave. All are corrected.
- 2026-12-25: `main` is taken in. A second review read the corrections. It found one high fault: a plate held on its rim was refused. It is corrected, with the limit of the steps (200)
  and the zone beside a pad.
- 2026-12-25: `main` is taken in again. `docs/roadmap.md` left there, thus it left the write set. The conflicts were in `docs/INDEX.md` and `eng/test-floor.txt`.
