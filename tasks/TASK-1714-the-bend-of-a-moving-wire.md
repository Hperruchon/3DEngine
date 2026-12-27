---
id: 1714
title: The bend of a moving wire finds the best shape
status: Done
phase: P0.541
opened: 2026-12-27
depends-on: [1712]
governed-by: [0289, 0614, 0824, 0863]
writes:
  create:
    - tasks/TASK-1714-the-bend-of-a-moving-wire.md
    - docs/adr/0863-the-middle-arc-of-a-wire-can-pass-half-a-turn.md
  modify:
    - docs/**
    - tasks/TASK-1712-ten-faulty-machines.md
    - tasks/TASK-1714-the-bend-of-a-moving-wire.md
    - Design.Electric/WireArcs.cs
    - Design.Electric/MovingWire.cs
    - Design.Tests/Electric/MovingWireTests.cs
    - Design.Tests/Wiring/WireMotionTests.cs
    - Design.Tests/Scenarios/Machines/faulty-machines.json
  forbid:
    - Design.Contracts/**
    - Client.App/**
---

# TASK-1714 — The bend of a moving wire finds the best shape

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

`CheckWireMotion` finds the largest radius of a wire between two clamps, so a good wire is "good" (R-0715).

## Scope (out)

- The fuse of a circuit with a motor (`docs/limits.md`).

## Acceptance criteria

- [x] The lengths 95, 100, 105, 110 and 120 mm give a radius within 1 % of the best one of an independent dense search.
- [x] About 500 random scenes: no result above the independent best, and no miss above 2 %. A small part is a test under one second.
- [x] good-moving-wire has the word "good", with no second word.
- [x] Three new wire scenes, with answers written before the run: one good, one too short, one bent too much.
- [x] R-0715 is closed.

## Method

Self-review: read the diff of both calculation files. A shape proves "good" only with its length, its turns and no crossing.
- Random scenes: 1500, with 68 misses in 500 before. Now one miss: a radius below the floor of the search, length / 1000. Seven results were above the dense search. A finer dense search agrees with the code on each one.
- Second way: a walk along 5781 found shapes reaches the second clamp, with an error of 4e-13 at most.
- Two old expected answers changed. "bend 40" goes from "it depends" to "good": the dense search gives at least 83.95 mm on the travel, and 80 is needed. "free", length 0: the angle and the radius of the finding changed, and the word did not.
- One new line of my own, "bend 50", had a wrong predicted number. The word was right. The dense search confirmed the number of the code.
- Review by another agent, one time, three findings. (1) A wire that crosses itself gave "good" (4 of 164 random good travels). Corrected: the
  proof also shows that the parts stay apart. Its two inputs are a test, on a short part of each travel. (2) The documents and the test had the wrong place of the second clamp.
  Corrected to (40, 0). (3) Open: the shown radius can be too small, 8.4 mm for 13.4 mm at one pose. That shape crosses itself, and the word is right.
- After the correction, 1600 random travels against the search of the reviewer: 580 good, none with only crossing shapes at 13 poses. The refused ones
  are the same 232. 46 travels with a clean shape at these poses go back to "it depends".
- Second review, of the correction only: no finding. 36,000 accepted poses gave 0 crossings, and 240 random travels gave no "good" with only
  crossing shapes. The largest real change was 0.76 of the bound that the proof uses.
- Two planted faults, no wide arc and a turn below zero, each failed three tests.

## Outcome
Status: Done · the commit that closes this task · v0.884
