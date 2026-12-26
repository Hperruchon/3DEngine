---
id: 1677
title: The usual landings and each step of the walk get a number
status: Done
phase: P0.530
opened: 2026-12-26
depends-on: [1665, 1672]
governed-by: [0289, 0402, 0600, 0605, 0815, 0824]
writes:
  create:
    - tasks/TASK-1677-the-usual-landings-get-a-number.md
  modify:
    - Design.Mechanics/Ground/**
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - Design.Tests/Mechanics/Ground/**
    - docs/**
    - eng/judges/cases/ground/**
    - eng/long-cases/Program.cs
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

# TASK-1677 — The usual landings and each step of the walk get a number

## Goal

The motion on the floor stopped with no number in usual cases. The walk of a robot needs them.

## Scope

| Case | Word before | Cause | Now |
|---|---|---|---|
| Corner, friction 0.5 (R-0707) | `NotSettled` | the law held with the row of the middle | number |
| Flat landing with friction | `Shock` | the proof asked for one split of the loads | number |
| Walk (R-0708) | `NotSolved` | feet and motors fix more speeds than the robot has | number, 0.1 to 10 ms |
| High box, friction 0 | `Energy` | a contact 10 micrometres open stayed closed in its fall | number |
| High box, friction 0.05 and 0.3 | `Energy` | the order of the shocks moves the numbers | `Shock`, which is true |
| High box 0.8, flat foot that turns | `Energy`, `Shock` | the split of four loads (R-0709) | `NotSettled` |
| Edge of a cube, four contacts (GND-41) | `NotSolved` | contacts within 1e-6 m/s of each other | number |
| Two stops in turn (R-0702) | `TooFast` | at most 8 cuts in a step, with no floor | no change |

## Acceptance

1. Each case with a number agrees with MuJoCo or the closed formula inside section 8.
2. The walk has the same distance with each step from 0.1 to 10 ms.
3. No shock with a second answer gets the proof of one answer.

## Progress

- 2026-12-26: five corrections in `Design.Mechanics/Ground`. The walk with point feet goes 84.1600 mm in 1.1 s at each step.

## Outcome

Status: Done · the commit that closes this task · v0.813

## Method

Mechanical: three new cases against MuJoCo, the closed formula of a sliding landing, and a search for a second answer from other starts.
Planted: no friction in the proof (the search finds shock 15), and no difference between the middle and the end (5 tests fail).
Self-review: the first proof took its answer only for contacts that slip; a block on four corners that stick needed the shared friction.
Review: one finding, corrected with its test. A corner with a bounce and no push in the found answer had a false proof, because another split loads it.
