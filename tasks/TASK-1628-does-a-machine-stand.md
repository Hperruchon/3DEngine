---
id: 1628
title: Does a machine stand, and the friction that it needs
status: Done
phase: S7.4
opened: 2026-12-25
depends-on: [1625]
governed-by: [0275, 0289, 0290, 0291, 0292, 0402, 0801]
writes:
  create:
    - tasks/TASK-1628-does-a-machine-stand.md
    - Design.Mechanics/Ground/FrictionRuns.cs
    - Design.Mechanics/Ground/LoadDivision.cs
    - Design.Mechanics/Ground/MachineStand.cs
    - Design.Tests/Mechanics/Ground/MachineStandJudgeTests.cs
    - Design.Tests/Mechanics/Ground/MachineStandTests.cs
  modify:
    - Design.Mechanics/Ground/GroundMachine.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1628 — Does a machine stand, and the friction that it needs

## Context

The row S7.4 of `docs/design/order.md`. S7.1 to S7.3 move machines on a floor. A machine that only stands needs an answer without a motion.

## Goal

The word is "good" only when the machine stands for each possible division of its load between its feet.

## Scope (in)

- One machine with joints that motors hold, on one flat floor, with constant pushes: the margin before it tips, the friction that it needs, the effort of each
  motor, the foot that does not touch and the tilt that it gives, the belly that touches.
- The number that the card "My floor grips enough" writes. One run when nothing slides, and each friction when something slides.
- A constant push in `GroundStep`.

## Scope (out)

- Two floors, a floor that moves, and a joint with no motor: "not verified". The low and the high friction of the materials: S7.6. The commands: S7.12.

## Acceptance criteria

- [x] GND-03, 04, 12, 25, 46, 47 and 51 (3a) have each answer.
- [x] A second way draws divisions of the load for random machines. It finds no fault in a machine with the word "good".
- [x] Five planted faults each make a test fail.
- [x] Another agent reviewed the range.

## Progress

- 2026-12-25: the code, the cases and the judge exist. The judge tried 80 000 random machines before the first commit: 19 756 are "good", and none has a fault. It finds a
  bad division in about half of the machines with the word "depends".
- 2026-12-25: planted faults, each one seen: the mean division for a turn, no push between the feet, the moment of the height left out, a foot that touches at
  1 mm, the best friction for the sure one. The first and the last were not seen at first. The judge now draws more turns and more machines on one friction.
- 2026-12-25: the review found three high, two medium and three low findings, and all are corrected. High: a flat face that something turns on itself, an unknown
  highest friction with a motor, and a twist with almost no load each gave a false "good". Medium: a belly far away touches when the machine rocks, and the
  order of the points changed the effort of a motor. Low: the tilt with a twist, a highest friction that is infinite, the number of the card with a small gap.
  The judge then tried 40 000 machines more: 7 489 are "good" and none has a fault, and no word changes with the order of the points.
- 2026-12-25: the second look closed seven findings and found one high and two low ones. High: a foot that touches along an edge can carry at the middle of the
  edge, so a twist also gave a false "good" there. Two corners of one part now count as a face. Low: the distance of the belly is from the middle of the load, and
  a twist of almost nothing does not remove "good". The coordinator ordered no third look. The judge now puts the load on the edges: 40 000 machines, 6 260
  "good", no fault. In 20 000 machines with a twist on edges, the rule before the correction gives 18 false "good" words, and the new rule gives none.

## Outcome
Status: Done · the commit that closes this task · v0.724

## Method
Mechanical: the cases, the lists, the ledger.
Judgement:  each foot needs enough friction alone. A machine with one slippery foot is then "depends", also when the other feet can hold it.
Weakest:    the parts are rigid. A frame that bends puts the load in another place, but always in a division that this row counts.
Self-review: the diff was read before the review.
