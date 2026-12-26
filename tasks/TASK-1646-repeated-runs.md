---
id: 1646
title: The repeated runs of a throw
status: Done
phase: S7.10
opened: 2026-12-26
depends-on: [1642]
governed-by: [0275, 0289, 0291, 0292, 0402, 0801, 0811]
writes:
  create:
    - Design.Mechanics/Ground/RepeatedRuns.cs
    - Design.Mechanics/ParallelRuns.cs
    - Design.Tests/Mechanics/Ground/RepeatedRunsTests.cs
    - docs/adr/0811-parallel-runs-give-the-same-bytes.md
    - tasks/TASK-1646-repeated-runs.md
  modify:
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - Design.Tests/Mechanics/Ground/GroundShockTests.cs
    - Design.Tests/Mechanics/Ground/SolidScenes.cs
    - Design.Tests/Mechanics/RealShapeTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/templates.md
    - eng/long-cases/Program.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
A small change of the start can change the word of a motion. The section 6.8 of the sheet asks then for 60 runs. One processor is too slow for them.

## Goal
60 runs give one word and the range of the risk. The number of threads and the size of a slice change no byte.

## Scope (in)
- The cases GND-23 (K23), GND-24 (K24) and GND-48 (K48). 10 throws are in the tests, and 300 in `eng/long-cases`.
- The rule of the parallel runs (ADR-0811) and its gate.
- Three slow tests of the rows before, below one second, in their own commit.

## Scope (out)
- The three changes of the start (friction, place, angle), the slices of a long run in the app, and the card: S7.12.
- The line of the rule in `CLAUDE.md`. The owner or the session that he speaks with adds it.

## Acceptance criteria
- [x] The three cases pass.
- [x] The bytes are the same with 1, 3 and 8 threads, and with slices of 1, 4 and 40 steps.
- [x] The word is never "good", and each run with no answer is counted and named.
- [x] The gate refuses a parallel loop that no other rule sees.
- [x] Another agent reviewed the range.

## Progress
- 2026-12-26: the code exists. The 300 throws of GND-23 all come to rest. The sides have 56, 41, 55, 54, 57 and 37 cubes: chi-square 7.5, below 15.09. The largest
  gain of energy is 1.2e-15 J.
- 2026-12-26: a parallel sum in `GroundRun` passed each old gate. The new rule of `DeterminismCallGateTests` refuses it. The rule also found the parallel work of
  `Solid/Front.cs`, which was there before. Its sums have one order and its tests compare the bits, so it is on the list with its reason.
- 2026-12-26: three planted faults, each caught: a run with no answer that does not make the risk larger, 60 good runs that give "good", and results in the order of their ends.
- 2026-12-26: the three slow tests take 0.8, 0.5 and 0.7 s (the last one 1.1 s when it is the first test of a program). The bar starts with a smaller tilt, the ball does not turn, and the second bar is 20 mm long with 8 places
  to check. The tests fail with the same planted faults as before: slow bounces that count, and a way that takes the two turns together.
- 2026-12-26: the reviewer found no critical and no high fault. It calculated GND-24 and GND-48 again with its own program and other throws: the same numbers and the
  same bytes. Its findings are corrected: the gate now also sees a generic task, a delay and four more tools, a value that nobody knows gives the range 0 to 1, and a
  run that somebody stops comes out as a stop.

## Outcome
Status: Done · the commit that closes this task · v0.763

## Method
Mechanical: the documents, the long cases and the three faster tests.
Judgement:  a run with no number can be good or refused, so it makes the range of the risk wider on its two sides.
Weakest:    no agent read the corrections after the review. The gate reads the names of the parallel tools of .NET. A new tool with another name passes until somebody adds it.
Self-review: the diff was read before the review.
