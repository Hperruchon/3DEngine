---
id: 1666
title: The layers of a print in the calculation of a whole part
status: Done
phase: S8.7
opened: 2026-12-26
depends-on: [0816, 0819]
governed-by: [0402, 0404, 0406, 0824, 0831]
writes:
  create:
    - Design.Mechanics/Solid/Layers.cs
    - Design.Mechanics/Solid/FreePart.cs
    - Design.Tests/Mechanics/Solids/LayersTests.cs
    - docs/adr/0831-a-print-with-its-layers.md
    - tasks/TASK-1666-layers-of-a-print.md
  modify:
    - Design.Mechanics/Solid/Element27.cs
    - Design.Mechanics/Solid/GridStudy.cs
    - Design.Mechanics/Solid/HeldSolid.cs
    - Design.Mechanics/Solid/Loads.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

## Goal
The calculation of a whole part knows how the layers of a print lie. The rows S8.7 and S8.8 are one piece of work: the code of the free part (S8.8) is in the first commit
of this task, because both change the same lines.

## Scope (in)
- The stiffness of a print in a known direction, and the softest even material for an unknown one.
- The part of the strength that a stress uses, with a known and with an unknown direction (ADR-0831).

## Scope (out)
- The numbers of the library, the word and the card: S8.10.

## Acceptance criteria
- [x] The case 35 holds: along the layers, across them, and the ratio of the two.
- [x] An unknown direction gives at least the answer of each direction.
- [x] An unknown or unconfirmed strength gives no number.

## Progress
- 2026-12-26: the code and its tests.

## Outcome
Status: Done · the commit that closes this task · v0.795

## Method
Mechanical: the case 35, the formula of an oblique pull, 30 print directions for the movement and 1500 for each of 20 stresses.
Self-review: two planted faults for the two rows, each caught. Another agent calculated SOL-35, an oblique print and 300 stresses again, and found no fault.
